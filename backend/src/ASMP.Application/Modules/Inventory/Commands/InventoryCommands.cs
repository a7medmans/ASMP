using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Inventory;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Inventory.Dtos;
using ASMP.Application.Modules.Inventory.Queries;
using ASMP.Domain.Common;
using ASMP.Domain.Inventory;
using ASMP.Domain.Products;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Inventory.Commands;

public sealed record PostPurchaseReceiptCommand(PurchaseReceiptRequest Request, long? BranchId, long UserId)
    : ICommand<Result<InventoryPostResult>>;

internal sealed class PostPurchaseReceiptCommandHandler(IInventoryPostingService posting, ICurrentUser user)
    : ICommandHandler<PostPurchaseReceiptCommand, Result<InventoryPostResult>>
{
    public async Task<Result<InventoryPostResult>> HandleAsync(PostPurchaseReceiptCommand command, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, command.BranchId);
        if (branch.IsFailure) return branch.Error;

        var refId = DateTime.UtcNow.Ticks;
        return await posting.PostAsync(new InventoryPostRequest(
            branch.Value, command.Request.ProductId, InventoryTransactionType.PurchaseReceipt,
            command.Request.Quantity, command.Request.UnitCost,
            "manual_purchase", refId, null, command.Request.Notes,
            $"purchase-{refId}-{command.Request.ProductId}"), command.UserId, ct);
    }
}

public sealed record PostSaleIssueCommand(SaleIssueRequest Request, long? BranchId, long UserId)
    : ICommand<Result<InventoryPostResult>>;

internal sealed class PostSaleIssueCommandHandler(IInventoryPostingService posting, ICurrentUser user)
    : ICommandHandler<PostSaleIssueCommand, Result<InventoryPostResult>>
{
    public async Task<Result<InventoryPostResult>> HandleAsync(PostSaleIssueCommand command, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, command.BranchId);
        if (branch.IsFailure) return branch.Error;

        var refId = DateTime.UtcNow.Ticks;
        return await posting.PostAsync(new InventoryPostRequest(
            branch.Value, command.Request.ProductId, InventoryTransactionType.SaleIssue,
            -command.Request.Quantity, 0,
            "manual_sale", refId, null, command.Request.Notes,
            $"sale-{refId}-{command.Request.ProductId}"), command.UserId, ct);
    }
}

public sealed record CreateStockAdjustmentCommand(CreateAdjustmentRequest Request, long? BranchId, long UserId)
    : ICommand<Result<AdjustmentDetailDto>>;

internal sealed class CreateStockAdjustmentCommandHandler(
    IUnitOfWork uow, IInventoryDataAccess data, ICurrentUser user)
    : ICommandHandler<CreateStockAdjustmentCommand, Result<AdjustmentDetailDto>>
{
    public async Task<Result<AdjustmentDetailDto>> HandleAsync(CreateStockAdjustmentCommand command, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, command.BranchId);
        if (branch.IsFailure) return branch.Error;
        if (command.Request.Lines.Count == 0)
            return Error.Validation("Adjustment.NoLines", "أضف سطراً واحداً على الأقل");

        var number = await data.NextAdjustmentNumberAsync(branch.Value, ct);
        var adj = StockAdjustment.Create(branch.Value, number, command.Request.Reason, command.Request.Notes, command.UserId);

        foreach (var line in command.Request.Lines)
        {
            var stock = await data.GetStockAsync(branch.Value, line.ProductId, ct);
            adj.Lines.Add(new StockAdjustmentLine
            {
                ProductId = line.ProductId,
                SystemQuantity = stock?.Quantity ?? 0,
                CountedQuantity = line.CountedQuantity,
                UnitCost = stock?.Wac ?? 0,
            });
        }

        await uow.Repository<StockAdjustment>().AddAsync(adj, ct);
        await uow.SaveChangesAsync(ct);

        return await new GetAdjustmentByIdQueryHandler(uow).HandleAsync(new GetAdjustmentByIdQuery(adj.Id), ct);
    }
}

public sealed record PostStockAdjustmentCommand(long AdjustmentId, long UserId)
    : ICommand<Result<AdjustmentDetailDto>>;

internal sealed class PostStockAdjustmentCommandHandler(IUnitOfWork uow, IInventoryPostingService posting)
    : ICommandHandler<PostStockAdjustmentCommand, Result<AdjustmentDetailDto>>
{
    public async Task<Result<AdjustmentDetailDto>> HandleAsync(PostStockAdjustmentCommand command, CancellationToken ct)
    {
        var adj = await uow.Repository<StockAdjustment>().Query()
            .Include(a => a.Lines)
            .FirstOrDefaultAsync(a => a.Id == command.AdjustmentId, ct);
        if (adj is null) return Error.NotFound("Adjustment.NotFound", "التسوية غير موجودة");
        if (adj.Status == AdjustmentStatus.Posted)
            return Error.Validation("Adjustment.AlreadyPosted", "التسوية مُرحّلة مسبقاً");

        foreach (var line in adj.Lines)
        {
            var delta = line.CountedQuantity - line.SystemQuantity;
            if (delta == 0) continue;

            var type = delta > 0 ? InventoryTransactionType.AdjustmentIn : InventoryTransactionType.AdjustmentOut;
            var post = await posting.PostAsync(new InventoryPostRequest(
                adj.BranchId, line.ProductId, type, delta, line.UnitCost,
                "stock_adjustment", adj.Id, line.Id, adj.Notes,
                $"adj-{adj.Id}-line-{line.Id}"), command.UserId, ct);
            if (post.IsFailure) return post.Error;
            line.LedgerId = post.Value!.LedgerId;
        }

        adj.Status = AdjustmentStatus.Posted;
        adj.PostedAt = DateTime.UtcNow;
        uow.Repository<StockAdjustment>().Update(adj);
        await uow.SaveChangesAsync(ct);

        return await new GetAdjustmentByIdQueryHandler(uow).HandleAsync(new GetAdjustmentByIdQuery(adj.Id), ct);
    }
}

public sealed record CancelStockAdjustmentCommand(long AdjustmentId, long UserId) : ICommand<Result>;

internal sealed class CancelStockAdjustmentCommandHandler(IUnitOfWork uow)
    : ICommandHandler<CancelStockAdjustmentCommand, Result>
{
    public async Task<Result> HandleAsync(CancelStockAdjustmentCommand command, CancellationToken ct)
    {
        var adj = await uow.Repository<StockAdjustment>().Query()
            .Include(a => a.Lines)
            .FirstOrDefaultAsync(a => a.Id == command.AdjustmentId, ct);
        if (adj is null) return Error.NotFound("Adjustment.NotFound", "التسوية غير موجودة");
        if (adj.Status != AdjustmentStatus.Draft)
            return Error.Validation("Adjustment.NotDraft", "يمكن إلغاء المسودات فقط قبل الترحيل");

        foreach (var line in adj.Lines.ToList())
            uow.Repository<StockAdjustmentLine>().Remove(line);
        uow.Repository<StockAdjustment>().Remove(adj);
        await uow.SaveChangesAsync(ct);
        return Result.Success();
    }
}
