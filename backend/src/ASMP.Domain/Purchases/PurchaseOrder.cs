using ASMP.Domain.Common;

namespace ASMP.Domain.Purchases;

public sealed class PurchaseOrder : Entity
{
    public long BranchId { get; set; }
    public long SupplierId { get; set; }
    public string OrderNumber { get; set; } = default!;
    public DateOnly OrderDate { get; set; }
    public DateOnly? ExpectedDeliveryDate { get; set; }
    public PurchaseOrderStatus Status { get; set; } = PurchaseOrderStatus.Draft;
    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public long CreatedBy { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public long? ApprovedBy { get; set; }

    public Supplier Supplier { get; set; } = default!;
    public ICollection<PurchaseOrderLine> Lines { get; set; } = [];
}

public sealed class PurchaseOrderLine : Entity
{
    public long OrderId { get; set; }
    public int LineNumber { get; set; }
    public long ProductId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal TaxRate { get; set; } = 15m;
    public decimal TaxAmount { get; set; }
    public decimal LineTotal { get; set; }

    public PurchaseOrder Order { get; set; } = default!;
}
