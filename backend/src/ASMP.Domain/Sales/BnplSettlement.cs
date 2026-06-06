using ASMP.Domain.Common;

namespace ASMP.Domain.Sales;

public sealed class BnplSettlement : Entity
{
    public long BranchId { get; set; }
    public string SettlementNumber { get; set; } = default!;
    public byte PaymentMethodId { get; set; }
    public long PaymentId { get; set; }
    public long SalesInvoiceId { get; set; }
    public long? CustomerId { get; set; }
    public string PlatformReference { get; set; } = default!;
    public decimal Amount { get; set; }
    public BnplSettlementStatus Status { get; set; } = BnplSettlementStatus.Pending;
    public DateOnly ExpectedSettlementDate { get; set; }
    public DateOnly? SettledDate { get; set; }
    public string? BankReference { get; set; }
    public long? CheckoutJournalEntryId { get; set; }
    public long? SettlementJournalEntryId { get; set; }
    public DateTime CreatedAt { get; set; }
    public long CreatedBy { get; set; }
    public DateTime? SettledAt { get; set; }
    public long? SettledBy { get; set; }

    public Payment Payment { get; set; } = default!;
    public PaymentMethod PaymentMethod { get; set; } = default!;
    public SalesInvoice SalesInvoice { get; set; } = default!;
}
