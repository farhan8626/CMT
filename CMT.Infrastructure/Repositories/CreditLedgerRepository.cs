// ============================================================
//  CMT.Infrastructure – Credit Ledger Repository (EF Core)
//  Manages Borrow & Lend records and partial payment logs
// ============================================================
using System.Data;
using CMT.Core.Entities;
using CMT.Core.Interfaces;
using CMT.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CMT.Infrastructure.Repositories;

public class CreditLedgerRepository : ICreditLedgerRepository
{
    private readonly CmtDbContext _db;
    public CreditLedgerRepository(CmtDbContext db) => _db = db;

    public async Task<CreditLedger?> GetByIdAsync(int id) =>
        await _db.CreditLedgers
            .Include(l => l.Invoice)
            .Include(l => l.CreatedByUser)
            .Include(l => l.Payments)
                .ThenInclude(p => p.RecordedByUser)
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == id);

    public async Task<CreditLedger?> GetByInvoiceIdAsync(int invoiceId) =>
        await _db.CreditLedgers
            .Include(l => l.Payments)
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.InvoiceId == invoiceId);

    public async Task<IEnumerable<CreditLedger>> GetAllAsync(
        string? entryType = null,
        string? status = null,
        int? customerId = null,
        string? search = null)
    {
        var query = _db.CreditLedgers
            .Include(l => l.Invoice)
            .Include(l => l.CreatedByUser)
            .Include(l => l.Payments)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(entryType))
            query = query.Where(l => l.EntryType == entryType);

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(l => l.Status == status);

        if (customerId.HasValue)
            query = query.Where(l => l.CustomerId == customerId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(l =>
                l.PartyName.Contains(term) ||
                (l.PartyPhone != null && l.PartyPhone.Contains(term)) ||
                l.LedgerNumber.Contains(term) ||
                l.Title.Contains(term) ||
                (l.Invoice != null && l.Invoice.InvoiceNumber.Contains(term)));
        }

        // Open / Partial first, then newest
        return await query
            .OrderBy(l => l.Status == "Settled" ? 1 : 0)
            .ThenByDescending(l => l.CreatedAt)
            .ToListAsync();
    }

    public async Task<string> GenerateLedgerNumberAsync()
    {
        var conn = _db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT NEXT VALUE FOR dbo.seq_CreditNumber";
        var seqVal = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        return $"CMT-CRD-{seqVal:D4}";
    }

    public async Task<CreditLedger> CreateAsync(CreditLedger ledger, CreditPayment? initialPayment = null)
    {
        if (initialPayment is not null)
            ledger.Payments.Add(initialPayment);

        _db.CreditLedgers.Add(ledger);
        await _db.SaveChangesAsync();
        return ledger;
    }

    public async Task RecordPaymentAsync(int ledgerId, CreditPayment payment)
    {
        var strategy = _db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await _db.Database.BeginTransactionAsync();

            var ledger = await _db.CreditLedgers
                .FirstOrDefaultAsync(l => l.Id == ledgerId)
                ?? throw new KeyNotFoundException($"Credit ledger {ledgerId} not found.");

            var remaining = Math.Round(ledger.TotalAmount - ledger.PaidAmount, 2);
            if (remaining <= 0)
                throw new InvalidOperationException("This credit record is already fully settled.");

            if (payment.Amount > remaining)
                throw new ArgumentException($"Payment (₹{payment.Amount:N2}) exceeds remaining balance (₹{remaining:N2}).");

            payment.CreditLedgerId = ledger.Id;
            _db.CreditPayments.Add(payment);

            ledger.PaidAmount = Math.Round(ledger.PaidAmount + payment.Amount, 2);
            ledger.Status = ledger.PaidAmount >= ledger.TotalAmount ? "Settled" : "Partial";
            ledger.UpdatedAt = DateTime.UtcNow;

            // Keep linked invoice synchronized
            if (ledger.InvoiceId.HasValue)
            {
                var invoice = await _db.Invoices.FirstOrDefaultAsync(i => i.Id == ledger.InvoiceId.Value);
                if (invoice is not null)
                {
                    invoice.PaidAmount = Math.Min(invoice.GrandTotal, ledger.PaidAmount);
                    invoice.PaymentStatus = invoice.PaidAmount >= invoice.GrandTotal
                        ? "Paid"
                        : (invoice.PaidAmount > 0 ? "Partial" : "Pending");
                    invoice.PaymentMethod = payment.PaymentMethod;
                }
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
        });
    }

    public async Task DeleteAsync(int id)
    {
        var ledger = await _db.CreditLedgers.FirstOrDefaultAsync(l => l.Id == id)
            ?? throw new KeyNotFoundException($"Credit ledger {id} not found.");

        if (ledger.InvoiceId.HasValue)
            throw new InvalidOperationException("Cannot delete a ledger entry linked to an invoice.");

        _db.CreditLedgers.Remove(ledger);
        await _db.SaveChangesAsync();
    }
}
