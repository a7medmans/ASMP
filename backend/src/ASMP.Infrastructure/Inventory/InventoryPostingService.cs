using ASMP.Application.Abstractions.Inventory;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Domain.Common;
using ASMP.Domain.Inventory;
using ASMP.Domain.Products;
using ASMP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Infrastructure.Inventory;

internal sealed class InventoryPostingService(IUnitOfWork uow, AsmpDbContext db) : IInventoryPostingService
{
    public async Task<Result<InventoryPostResult>> PostAsync(InventoryPostRequest request, long userId, CancellationToken ct = default)
    {
        if (request.QuantityDelta == 0)
            return Error.Validation("Inventory.ZeroDelta", "كمية الحركة لا يمكن أن تكون صفراً");

        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            var existing = await uow.Repository<InventoryLedgerEntry>().QueryNoTracking()
                .FirstOrDefaultAsync(l => l.IdempotencyKey == request.IdempotencyKey, ct);
            if (existing is not null)
                return new InventoryPostResult(existing.Id, existing.QuantityAfter, existing.WacAfter);
        }

        var product = await uow.Repository<Product>().GetByIdAsync(request.ProductId, ct);
        if (product is null)
            return Error.NotFound("Product.NotFound", "المنتج غير موجود");
        if (!product.IsStockTracked)
            return Error.Validation("Inventory.NotTracked", "هذا المنتج غير متتبع في المخزون");

        var stock = await db.Set<InventoryStock>()
            .FirstOrDefaultAsync(s => s.BranchId == request.BranchId && s.ProductId == request.ProductId, ct);

        var oldQty = stock?.QuantityOnHand ?? 0m;
        var oldWac = stock?.WeightedAvgCost ?? request.UnitCost;

        if (request.QuantityDelta < 0 && oldQty + request.QuantityDelta < 0)
            return Error.Validation("Inventory.InsufficientStock", $"الكمية غير كافية. المتاح: {oldQty:N2}");

        decimal newWac;
        decimal unitCost;

        if (request.QuantityDelta > 0)
        {
            unitCost = request.UnitCost;
            var newQty = oldQty + request.QuantityDelta;
            newWac = newQty == 0 ? 0 : ((oldQty * oldWac) + (request.QuantityDelta * unitCost)) / newQty;
        }
        else
        {
            unitCost = oldWac;
            newWac = oldWac;
        }

        var newQtyAfter = oldQty + request.QuantityDelta;
        var totalCost = Math.Abs(request.QuantityDelta) * unitCost;
        var now = DateTime.UtcNow;

        var ledger = new InventoryLedgerEntry
        {
            BranchId = request.BranchId,
            ProductId = request.ProductId,
            TransactionType = request.TransactionType,
            ReferenceType = request.ReferenceType,
            ReferenceId = request.ReferenceId,
            ReferenceLineId = request.ReferenceLineId,
            QuantityDelta = request.QuantityDelta,
            UnitCost = unitCost,
            TotalCost = totalCost,
            QuantityAfter = newQtyAfter,
            WacAfter = newWac,
            OccurredAt = now,
            Notes = request.Notes,
            CreatedAt = now,
            CreatedBy = userId,
            IdempotencyKey = request.IdempotencyKey,
        };

        await uow.Repository<InventoryLedgerEntry>().AddAsync(ledger, ct);

        if (stock is null)
        {
            stock = new InventoryStock
            {
                BranchId = request.BranchId,
                ProductId = request.ProductId,
                QuantityOnHand = newQtyAfter,
                WeightedAvgCost = newWac,
                ReservedQuantity = 0,
                LastMovementAt = now,
                UpdatedAt = now,
            };
            db.Set<InventoryStock>().Add(stock);
        }
        else
        {
            stock.QuantityOnHand = newQtyAfter;
            stock.WeightedAvgCost = newWac;
            stock.LastMovementAt = now;
            stock.UpdatedAt = now;
            db.Set<InventoryStock>().Update(stock);
        }

        await uow.SaveChangesAsync(ct);

        stock.LastLedgerId = ledger.Id;
        await uow.SaveChangesAsync(ct);

        return new InventoryPostResult(ledger.Id, newQtyAfter, newWac);
    }
}
