using ASMP.Domain.Common;

namespace ASMP.Domain.Sales;

public enum ReturnStatus : byte
{
    Draft = 1,
    Posted = 2,
}

public sealed class SalesReturn : Entity
{
    public long BranchId { get; set; }
    public string ReturnNumber { get; set; } = default!;
    public long OriginalInvoiceId { get; set; }
    public DateOnly ReturnDate { get; set; }
    public string? Reason { get; set; }
    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public ReturnStatus Status { get; set; } = ReturnStatus.Posted;
    public DateTime CreatedAt { get; set; }
    public long CreatedBy { get; set; }

    public SalesInvoice OriginalInvoice { get; set; } = default!;
    public ICollection<SalesReturnLine> Lines { get; set; } = [];
}

public sealed class SalesReturnLine : Entity
{
    public long ReturnId { get; set; }
    public long OriginalLineId { get; set; }
    public long? ProductId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal LineTotal { get; set; }
    public long? InventoryLedgerId { get; set; }

    public SalesReturn Return { get; set; } = default!;
    public SalesInvoiceLine OriginalLine { get; set; } = default!;
}
