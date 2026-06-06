using ASMP.Domain.Common;
using ASMP.Domain.Products;

namespace ASMP.Domain.Inventory;

/// <summary>Append-only inventory ledger entry (source of truth).</summary>
public sealed class InventoryLedgerEntry : Entity
{
    public long BranchId { get; set; }
    public long ProductId { get; set; }
    public InventoryTransactionType TransactionType { get; set; }
    public string ReferenceType { get; set; } = default!;
    public long ReferenceId { get; set; }
    public long? ReferenceLineId { get; set; }
    public decimal QuantityDelta { get; set; }
    public decimal UnitCost { get; set; }
    public decimal TotalCost { get; set; }
    public decimal QuantityAfter { get; set; }
    public decimal WacAfter { get; set; }
    public DateTime OccurredAt { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public long CreatedBy { get; set; }
    public string? IdempotencyKey { get; set; }

    public Product Product { get; set; } = default!;
}
