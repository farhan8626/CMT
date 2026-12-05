// ============================================================
//  CMT.Infrastructure – Credit Ledger Service
//  Business logic & validation for Borrow / Lend partial payments
// ============================================================
using CMT.Core.DTOs.Credit;
using CMT.Core.Entities;
using CMT.Core.Interfaces;

namespace CMT.Infrastructure.Services;

public class CreditLedgerService : ICreditLedgerService
{
    private static readonly string[] AllowedTypes   = ["Lend", "Borrow"];
    private static readonly string[] AllowedMethods = ["Cash", "UPI", "Card"];

    private readonly ICreditLedgerRepository _repo;
    private readonly ICustomerRepository     _customers;

    public CreditLedgerService(ICreditLedgerRepository repo, ICustomerRepository customers)
    {
        _repo      = repo;
        _customers = customers;
    }

    public async Task<CreditLedgerListResponse> GetAllAsync(
        string? entryType = null,
        string? status = null,
        int? customerId = null,
        string? search = null)
    {
        var allForSummary = (await _repo.GetAllAsync()).ToList();

        var totalLend = allForSummary
            .Where(l => l.EntryType == "Lend" && l.Status != "Settled")
            .Sum(l => Math.Max(0m, l.TotalAmount - l.PaidAmount));

        var totalBorrow = allForSummary
            .Where(l => l.EntryType == "Borrow" && l.Status != "Settled")
            .Sum(l => Math.Max(0m, l.TotalAmount - l.PaidAmount));

        var summary = new CreditSummaryDto(
            TotalLendOutstanding:   Math.Round(totalLend, 2),
            TotalBorrowOutstanding: Math.Round(totalBorrow, 2),
            NetBalance:             Math.Round(totalLend - totalBorrow, 2),
            OpenLendCount:          allForSummary.Count(l => l.EntryType == "Lend"   && l.Status != "Settled"),
            OpenBorrowCount:        allForSummary.Count(l => l.EntryType == "Borrow" && l.Status != "Settled")
        );

        var filtered = (string.IsNullOrWhiteSpace(entryType) &&
                        string.IsNullOrWhiteSpace(status) &&
                        !customerId.HasValue &&
                        string.IsNullOrWhiteSpace(search))
            ? allForSummary
            : (await _repo.GetAllAsync(entryType, status, customerId, search)).ToList();

        var items = filtered.Select(l => new CreditLedgerDto(
            l.Id,
            l.LedgerNumber,
            l.EntryType,
            l.PartyName,
            l.PartyPhone,
            l.CustomerId,
            l.InvoiceId,
            l.Invoice?.InvoiceNumber,
            l.Title,
            l.TotalAmount,
            l.PaidAmount,
            Math.Max(0m, Math.Round(l.TotalAmount - l.PaidAmount, 2)),
            l.Status,
            l.TransactionDate,
            l.DueDate,
            l.Notes,
            l.CreatedByUser?.FullName ?? "Staff",
            l.CreatedAt,
            l.Payments.Count
        )).ToList();

        return new CreditLedgerListResponse(summary, items);
    }

    public async Task<CreditLedgerDetailDto> GetByIdAsync(int id)
    {
        var l = await _repo.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Credit ledger {id} not found.");

        return MapDetail(l);
    }

    public async Task<CreditLedgerDetailDto> CreateAsync(int userId, CreateCreditLedgerRequest request)
    {
        if (!AllowedTypes.Contains(request.EntryType))
            throw new ArgumentException("EntryType must be 'Lend' or 'Borrow'.");

        if (request.InitialPaidAmount > request.TotalAmount)
            throw new ArgumentException("Initial paid amount cannot exceed total amount.");

        var partyName  = request.PartyName.Trim();
        var partyPhone = request.PartyPhone?.Trim();

        if (request.CustomerId.HasValue)
        {
            var cust = await _customers.GetByIdAsync(request.CustomerId.Value)
                ?? throw new KeyNotFoundException($"Customer {request.CustomerId.Value} not found.");
            partyName  = cust.FullName;
            partyPhone = cust.Phone;
        }

        var method = string.IsNullOrWhiteSpace(request.PaymentMethod) ? "Cash" : request.PaymentMethod.Trim();
        if (!AllowedMethods.Contains(method))
            throw new ArgumentException("PaymentMethod must be Cash, UPI, or Card.");

        var txDate = request.TransactionDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var paid   = Math.Round(request.InitialPaidAmount, 2);
        var total  = Math.Round(request.TotalAmount, 2);
        var status = paid >= total ? "Settled" : (paid > 0 ? "Partial" : "Open");

        var ledger = new CreditLedger
        {
            LedgerNumber    = await _repo.GenerateLedgerNumberAsync(),
            EntryType       = request.EntryType,
            PartyName       = partyName,
            PartyPhone      = partyPhone,
            CustomerId      = request.CustomerId,
            Title           = request.Title.Trim(),
            TotalAmount     = total,
            PaidAmount      = paid,
            Status          = status,
            TransactionDate = txDate,
            DueDate         = request.DueDate,
            Notes           = request.Notes?.Trim(),
            CreatedByUserId = userId,
            CreatedAt       = DateTime.UtcNow,
            UpdatedAt       = DateTime.UtcNow,
        };

        CreditPayment? initialPayment = paid > 0
            ? new CreditPayment
            {
                Amount           = paid,
                PaymentDate      = txDate,
                PaymentMethod    = method,
                Notes            = "Initial payment at entry creation",
                RecordedByUserId = userId,
                CreatedAt        = DateTime.UtcNow,
            }
            : null;

        await _repo.CreateAsync(ledger, initialPayment);
        var created = await _repo.GetByIdAsync(ledger.Id)
            ?? throw new InvalidOperationException("Failed to retrieve created ledger.");

        return MapDetail(created);
    }

    public async Task<CreditLedgerDetailDto> RecordPaymentAsync(
        int id,
        int userId,
        RecordCreditPaymentRequest request)
    {
        if (!AllowedMethods.Contains(request.PaymentMethod))
            throw new ArgumentException("PaymentMethod must be Cash, UPI, or Card.");

        var payment = new CreditPayment
        {
            Amount           = Math.Round(request.Amount, 2),
            PaymentDate      = request.PaymentDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            PaymentMethod    = request.PaymentMethod,
            Notes            = request.Notes?.Trim(),
            RecordedByUserId = userId,
            CreatedAt        = DateTime.UtcNow,
        };

        await _repo.RecordPaymentAsync(id, payment);
        var updated = await _repo.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Credit ledger {id} not found.");

        return MapDetail(updated);
    }

    public async Task DeleteAsync(int id) => await _repo.DeleteAsync(id);

    private static CreditLedgerDetailDto MapDetail(CreditLedger l) => new(
        l.Id,
        l.LedgerNumber,
        l.EntryType,
        l.PartyName,
        l.PartyPhone,
        l.CustomerId,
        l.InvoiceId,
        l.Invoice?.InvoiceNumber,
        l.Title,
        l.TotalAmount,
        l.PaidAmount,
        Math.Max(0m, Math.Round(l.TotalAmount - l.PaidAmount, 2)),
        l.Status,
        l.TransactionDate,
        l.DueDate,
        l.Notes,
        l.CreatedByUser?.FullName ?? "Staff",
        l.CreatedAt,
        l.Payments
            .OrderByDescending(p => p.PaymentDate)
            .ThenByDescending(p => p.CreatedAt)
            .Select(p => new CreditPaymentDto(
                p.Id,
                p.CreditLedgerId,
                p.Amount,
                p.PaymentDate,
                p.PaymentMethod,
                p.Notes,
                p.RecordedByUserId,
                p.RecordedByUser?.FullName ?? "Staff",
                p.CreatedAt
            ))
            .ToList()
    );
}
