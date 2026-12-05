// ============================================================
//  CMT.Core – Entity: CreditLedger & CreditPayment
//  Borrow (Payable) & Lend (Receivable / Udhar) tracking
// ============================================================
namespace CMT.Core.Entities;

public class CreditLedger
{
    public int       Id              { get; set; }
    public string    LedgerNumber    { get; set; } = null!; // CMT-CRD-XXXX
    public string    EntryType       { get; set; } = "Lend"; // Lend | Borrow
    public string    PartyName       { get; set; } = null!;
    public string?   PartyPhone      { get; set; }
    public int?      CustomerId      { get; set; }
    public int?      InvoiceId       { get; set; }
    public string    Title           { get; set; } = null!;
    public decimal   TotalAmount     { get; set; }
    public decimal   PaidAmount      { get; set; }
    public string    Status          { get; set; } = "Open"; // Open | Partial | Settled
    public DateOnly  TransactionDate { get; set; }
    public DateOnly? DueDate         { get; set; }
    public string?   Notes           { get; set; }
    public int       CreatedByUserId { get; set; }
    public DateTime  CreatedAt       { get; set; }
    public DateTime  UpdatedAt       { get; set; }

    public Customer? Customer { get; set; }
    public Invoice?  Invoice  { get; set; }
    public User      CreatedByUser { get; set; } = null!;
    public ICollection<CreditPayment> Payments { get; set; } = [];
}

public class CreditPayment
{
    public int      Id               { get; set; }
    public int      CreditLedgerId   { get; set; }
    public decimal  Amount           { get; set; }
    public DateOnly PaymentDate      { get; set; }
    public string   PaymentMethod    { get; set; } = "Cash"; // Cash | UPI | Card
    public string?  Notes            { get; set; }
    public int      RecordedByUserId { get; set; }
    public DateTime CreatedAt        { get; set; }

    public CreditLedger CreditLedger   { get; set; } = null!;
    public User         RecordedByUser { get; set; } = null!;
}
