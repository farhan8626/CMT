// ============================================================
//  CMT.Core – DTOs: Invoice  (Non-GST)
// ============================================================
using System.ComponentModel.DataAnnotations;

namespace CMT.Core.DTOs.Invoice;

// --- Line item used in create request (mirrors the TVP) ---
public record InvoiceItemRequest(
    [Required]                 string   ItemType,     // Product | Service
    int?                               ProductId,
    int?                               ServiceId,
    [Required, MaxLength(300)] string   ItemName,
    [Range(0.001, double.MaxValue)] decimal Quantity,
    [Range(0, double.MaxValue)] decimal  UnitPrice
);

// --- Create invoice request ---
public record CreateInvoiceRequest(
    [Required]                   int      CustomerId,
    int?                                  TicketId,
    [Required]                   DateOnly InvoiceDate,
    [Required]                   decimal  SubTotal,
    decimal                               Discount,
    [Required]                   decimal  GrandTotal,
    [Required]                   string   PaymentStatus,  // Paid | Pending | Partial
    string?                               PaymentMethod,  // Cash | UPI | Card
    [MaxLength(2000)]            string?  Notes,
    int                                   CreatedByUserId,
    [Required, MinLength(1)]     List<InvoiceItemRequest> Items,
    decimal?                              PaidAmount = null
);

// --- Update payment status only ---
public record UpdatePaymentRequest(
    [Required] string  PaymentStatus,
    string?            PaymentMethod
);

// --- Record partial / full installment payment on an invoice ---
public record RecordInvoicePaymentRequest(
    [Range(0.01, double.MaxValue)] decimal Amount,
    DateOnly?                              PaymentDate,
    [Required]                     string  PaymentMethod,
    [MaxLength(500)]               string? Notes
);

// --- Read DTOs ---
public record InvoiceItemDto(
    int      Id,
    string   ItemType,
    int?     ProductId,
    int?     ServiceId,
    string   ItemName,
    decimal  Quantity,
    decimal  UnitPrice,
    decimal  LineTotal
);

public record InvoiceDto(
    int      Id,
    string   InvoiceNumber,
    int      CustomerId,
    string   CustomerName,
    string   CustomerPhone,
    string?  CustomerEmail,
    string?  CustomerAddress,
    int?     TicketId,
    string?  TicketNumber,
    DateOnly InvoiceDate,
    decimal  SubTotal,
    decimal  Discount,
    decimal  GrandTotal,
    decimal  PaidAmount,
    decimal  BalanceDue,
    string   PaymentStatus,
    string?  PaymentMethod,
    string?  Notes,
    int      CreatedByUserId,
    string   CreatedByName,
    DateTime CreatedAt,
    int?     CreditLedgerId,
    List<InvoiceItemDto> Items
);

public record InvoiceSummaryDto(
    int      Id,
    string   InvoiceNumber,
    DateOnly InvoiceDate,
    string   CustomerName,
    decimal  GrandTotal,
    decimal  PaidAmount,
    decimal  BalanceDue,
    string   PaymentStatus,
    string?  PaymentMethod,
    int?     TicketId,
    string?  TicketNumber
);

public record CreateInvoiceResult(
    int    NewInvoiceId,
    string NewInvoiceNumber
);
