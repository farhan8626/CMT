// ============================================================
//  CMT.Core – DTOs: Borrow & Lend (Credit Ledger & Payments)
// ============================================================
using System.ComponentModel.DataAnnotations;

namespace CMT.Core.DTOs.Credit;

public record CreateCreditLedgerRequest(
    [Required]                     string    EntryType,       // Lend | Borrow
    [Required, MaxLength(150)]     string    PartyName,
    [MaxLength(20)]                string?   PartyPhone,
    int?                                     CustomerId,
    [Required, MaxLength(250)]     string    Title,
    [Range(0.01, double.MaxValue)] decimal   TotalAmount,
    [Range(0, double.MaxValue)]    decimal   InitialPaidAmount,
    string?                                  PaymentMethod,   // Cash | UPI | Card
    DateOnly?                                TransactionDate,
    DateOnly?                                DueDate,
    [MaxLength(1000)]              string?   Notes
);

public record RecordCreditPaymentRequest(
    [Range(0.01, double.MaxValue)] decimal   Amount,
    DateOnly?                                PaymentDate,
    [Required]                     string    PaymentMethod,   // Cash | UPI | Card
    [MaxLength(500)]               string?   Notes
);

public record CreditPaymentDto(
    int      Id,
    int      CreditLedgerId,
    decimal  Amount,
    DateOnly PaymentDate,
    string   PaymentMethod,
    string?  Notes,
    int      RecordedByUserId,
    string   RecordedByName,
    DateTime CreatedAt
);

public record CreditLedgerDto(
    int       Id,
    string    LedgerNumber,
    string    EntryType,
    string    PartyName,
    string?   PartyPhone,
    int?      CustomerId,
    int?      InvoiceId,
    string?   InvoiceNumber,
    string    Title,
    decimal   TotalAmount,
    decimal   PaidAmount,
    decimal   RemainingBalance,
    string    Status,
    DateOnly  TransactionDate,
    DateOnly? DueDate,
    string?   Notes,
    string    CreatedByName,
    DateTime  CreatedAt,
    int       PaymentCount
);

public record CreditLedgerDetailDto(
    int       Id,
    string    LedgerNumber,
    string    EntryType,
    string    PartyName,
    string?   PartyPhone,
    int?      CustomerId,
    int?      InvoiceId,
    string?   InvoiceNumber,
    string    Title,
    decimal   TotalAmount,
    decimal   PaidAmount,
    decimal   RemainingBalance,
    string    Status,
    DateOnly  TransactionDate,
    DateOnly? DueDate,
    string?   Notes,
    string    CreatedByName,
    DateTime  CreatedAt,
    List<CreditPaymentDto> Payments
);

public record CreditSummaryDto(
    decimal TotalLendOutstanding,
    decimal TotalBorrowOutstanding,
    decimal NetBalance,
    int     OpenLendCount,
    int     OpenBorrowCount
);

public record CreditLedgerListResponse(
    CreditSummaryDto      Summary,
    List<CreditLedgerDto> Items
);
