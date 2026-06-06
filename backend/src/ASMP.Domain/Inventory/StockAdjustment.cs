using ASMP.Domain.Common;

namespace ASMP.Domain.Inventory;

public sealed class StockAdjustment : Entity
{
    public long BranchId { get; set; }
    public string AdjustmentNumber { get; set; } = default!;
    public AdjustmentReason Reason { get; set; }
    public AdjustmentStatus Status { get; set; } = AdjustmentStatus.Draft;
    public string? Notes { get; set; }
    public DateTime? PostedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public long CreatedBy { get; set; }

    public ICollection<StockAdjustmentLine> Lines { get; set; } = [];

    public static StockAdjustment Create(long branchId, string number, AdjustmentReason reason, string? notes, long userId) =>
        new()
        {
            BranchId = branchId,
            AdjustmentNumber = number,
            Reason = reason,
            Notes = notes?.Trim(),
            Status = AdjustmentStatus.Draft,
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow,
        };
}

public sealed class StockAdjustmentLine : Entity
{
    public long AdjustmentId { get; set; }
    public long ProductId { get; set; }
    public decimal SystemQuantity { get; set; }
    public decimal CountedQuantity { get; set; }
    public decimal UnitCost { get; set; }
    public long? LedgerId { get; set; }

    public decimal QuantityDelta => CountedQuantity - SystemQuantity;

    public StockAdjustment Adjustment { get; set; } = default!;
}
