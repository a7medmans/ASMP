using ASMP.Domain.Common;
using ASMP.Domain.Inventory;

namespace ASMP.Application.Abstractions.Inventory;

public sealed record InventoryPostRequest(
    long BranchId,
    long ProductId,
    InventoryTransactionType TransactionType,
    decimal QuantityDelta,
    decimal UnitCost,
    string ReferenceType,
    long ReferenceId,
    long? ReferenceLineId = null,
    string? Notes = null,
    string? IdempotencyKey = null);

public sealed record InventoryPostResult(long LedgerId, decimal QuantityAfter, decimal WacAfter);

public interface IInventoryPostingService
{
    Task<Result<InventoryPostResult>> PostAsync(InventoryPostRequest request, long userId, CancellationToken ct = default);
}
