using ASMP.Domain.Products;

namespace ASMP.Domain.Inventory;

/// <summary>Branch-scoped stock projection (rebuildable from ledger).</summary>
public sealed class InventoryStock
{
    public long BranchId { get; set; }
    public long ProductId { get; set; }
    public decimal QuantityOnHand { get; set; }
    public decimal WeightedAvgCost { get; set; }
    public decimal ReservedQuantity { get; set; }
    public DateTime? LastMovementAt { get; set; }
    public long? LastLedgerId { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Product Product { get; set; } = default!;

    public decimal AvailableQuantity => QuantityOnHand - ReservedQuantity;
}
