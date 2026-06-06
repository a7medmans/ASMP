using ASMP.Domain.Common;

namespace ASMP.Domain.Purchases;

public sealed class PurchaseInvoice : Entity
{
    public long BranchId { get; set; }
    public long SupplierId { get; set; }
    public string InvoiceNumber { get; set; } = default!;
    public string? SupplierInvoiceNumber { get; set; }
    public DateOnly InvoiceDate { get; set; }
    public DateOnly? DueDate { get; set; }
    public PurchaseInvoiceStatus Status { get; set; } = PurchaseInvoiceStatus.Draft;
    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal PaidAmount { get; set; }
    public string? AttachmentUrl { get; set; }
    public string? Notes { get; set; }
    public DateTime? PostedAt { get; set; }
    public long? JournalEntryId { get; set; }
    public long? PurchaseOrderId { get; set; }
    public long? GoodsReceiptId { get; set; }
    public DateTime CreatedAt { get; set; }
    public long CreatedBy { get; set; }

    public Supplier Supplier { get; set; } = default!;
    public ICollection<PurchaseInvoiceLine> Lines { get; set; } = [];
}

public sealed class PurchaseInvoiceLine : Entity
{
    public long InvoiceId { get; set; }
    public int LineNumber { get; set; }
    public long ProductId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal TaxRate { get; set; } = 15m;
    public decimal TaxAmount { get; set; }
    public decimal LineTotal { get; set; }
    public long? PoLineId { get; set; }
    public long? GrnLineId { get; set; }
    public long? InventoryLedgerId { get; set; }

    public PurchaseInvoice Invoice { get; set; } = default!;
}
