using ASMP.Domain.Common;

namespace ASMP.Domain.Purchases;

public sealed class PurchaseReturn : Entity
{
    public long BranchId { get; set; }
    public string ReturnNumber { get; set; } = default!;
    public long OriginalInvoiceId { get; set; }
    public DateOnly ReturnDate { get; set; }
    public string? Reason { get; set; }
    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public DateTime CreatedAt { get; set; }
    public long CreatedBy { get; set; }
    public long? JournalEntryId { get; set; }

    public PurchaseInvoice OriginalInvoice { get; set; } = default!;
    public ICollection<PurchaseReturnLine> Lines { get; set; } = [];
}

public sealed class PurchaseReturnLine : Entity
{
    public long ReturnId { get; set; }
    public long OriginalLineId { get; set; }
    public long ProductId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal LineTotal { get; set; }
    public long? InventoryLedgerId { get; set; }

    public PurchaseReturn Return { get; set; } = default!;
    public PurchaseInvoiceLine OriginalLine { get; set; } = default!;
}
