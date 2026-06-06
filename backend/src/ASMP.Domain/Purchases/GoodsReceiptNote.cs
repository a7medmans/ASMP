using ASMP.Domain.Common;

namespace ASMP.Domain.Purchases;

public sealed class GoodsReceiptNote : Entity
{
    public long BranchId { get; set; }
    public long PurchaseOrderId { get; set; }
    public string GrnNumber { get; set; } = default!;
    public DateOnly ReceiptDate { get; set; }
    public GoodsReceiptStatus Status { get; set; } = GoodsReceiptStatus.Draft;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public long CreatedBy { get; set; }
    public DateTime? PostedAt { get; set; }

    public PurchaseOrder PurchaseOrder { get; set; } = default!;
    public ICollection<GoodsReceiptLine> Lines { get; set; } = [];
}

public sealed class GoodsReceiptLine : Entity
{
    public long GrnId { get; set; }
    public long PoLineId { get; set; }
    public long ProductId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public long? InventoryLedgerId { get; set; }

    public GoodsReceiptNote Grn { get; set; } = default!;
    public PurchaseOrderLine PoLine { get; set; } = default!;
}
