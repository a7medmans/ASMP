using ASMP.Application.Abstractions.Audit;
using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Inventory;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Purchases.Dtos;
using ASMP.Application.Modules.Purchases.Queries;
using ASMP.Application.Modules.Sales.Services;
using ASMP.Domain.Common;
using ASMP.Domain.Inventory;
using ASMP.Domain.Products;
using ASMP.Domain.Purchases;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Purchases.Commands;

public sealed record SavePurchaseOrderCommand(SavePurchaseOrderRequest Request, long? BranchId, long UserId, long? OrderId = null)
    : ICommand<Result<PurchaseOrderDetailDto>>;

internal sealed class SavePurchaseOrderCommandHandler(IUnitOfWork uow, IPurchasesDataAccess data, ICurrentUser user)
    : ICommandHandler<SavePurchaseOrderCommand, Result<PurchaseOrderDetailDto>>
{
    public async Task<Result<PurchaseOrderDetailDto>> HandleAsync(SavePurchaseOrderCommand command, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, command.BranchId);
        if (branch.IsFailure) return branch.Error;

        var req = command.Request;
        if (req.Lines.Count == 0)
            return Error.Validation("PO.NoLines", "أضف منتجاً واحداً على الأقل");

        var supplier = await uow.Repository<Supplier>().GetByIdAsync(req.SupplierId, ct);
        if (supplier is null) return Error.NotFound("Supplier.NotFound", "المورد غير موجود");

        PurchaseOrder? order = null;
        if (command.OrderId.HasValue)
        {
            order = await uow.Repository<PurchaseOrder>().Query()
                .Include(o => o.Lines)
                .FirstOrDefaultAsync(o => o.Id == command.OrderId.Value && o.Status == PurchaseOrderStatus.Draft, ct);
            if (order is null) return Error.NotFound("PO.NotFound", "أمر الشراء غير موجود أو غير قابل للتعديل");
            foreach (var line in order.Lines.ToList())
                uow.Repository<PurchaseOrderLine>().Remove(line);
            order.Lines.Clear();
        }
        else
        {
            order = new PurchaseOrder
            {
                BranchId = branch.Value,
                OrderNumber = await data.NextPurchaseOrderNumberAsync(branch.Value, ct),
                Status = PurchaseOrderStatus.Draft,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = command.UserId,
            };
        }

        order.SupplierId = req.SupplierId;
        order.OrderDate = req.OrderDate;
        order.ExpectedDeliveryDate = req.ExpectedDeliveryDate;
        order.Notes = req.Notes?.Trim();

        var productIds = req.Lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await uow.Repository<Product>().QueryNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        decimal subtotal = 0, taxTotal = 0;
        var lineNum = 1;
        foreach (var reqLine in req.Lines)
        {
            if (!products.ContainsKey(reqLine.ProductId))
                return Error.NotFound("Product.NotFound", $"المنتج {reqLine.ProductId} غير موجود");

            var taxRate = reqLine.TaxRate ?? products[reqLine.ProductId].TaxRate;
            var calc = PosCalculator.CalcLine(reqLine.Quantity, reqLine.UnitCost, 0, taxRate);
            subtotal += calc.Subtotal;
            taxTotal += calc.TaxAmount;

            order.Lines.Add(new PurchaseOrderLine
            {
                LineNumber = lineNum++,
                ProductId = reqLine.ProductId,
                Quantity = reqLine.Quantity,
                UnitCost = reqLine.UnitCost,
                TaxRate = taxRate,
                TaxAmount = calc.TaxAmount,
                LineTotal = calc.LineTotal,
            });
        }

        order.Subtotal = subtotal;
        order.TaxAmount = taxTotal;
        order.GrandTotal = subtotal + taxTotal;

        if (command.OrderId.HasValue)
            uow.Repository<PurchaseOrder>().Update(order);
        else
            await uow.Repository<PurchaseOrder>().AddAsync(order, ct);

        await uow.SaveChangesAsync(ct);
        return await new GetPurchaseOrderQueryHandler(uow, data).HandleAsync(new GetPurchaseOrderQuery(order.Id), ct);
    }
}

public sealed record ApprovePurchaseOrderCommand(long OrderId, long UserId) : ICommand<Result<PurchaseOrderDetailDto>>;

internal sealed class ApprovePurchaseOrderCommandHandler(IUnitOfWork uow, IPurchasesDataAccess data, IAuditService audit)
    : ICommandHandler<ApprovePurchaseOrderCommand, Result<PurchaseOrderDetailDto>>
{
    public async Task<Result<PurchaseOrderDetailDto>> HandleAsync(ApprovePurchaseOrderCommand command, CancellationToken ct)
    {
        var order = await uow.Repository<PurchaseOrder>().Query()
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == command.OrderId, ct);
        if (order is null) return Error.NotFound("PO.NotFound", "أمر الشراء غير موجود");
        if (order.Status != PurchaseOrderStatus.Draft)
            return Error.Validation("PO.NotDraft", "يمكن اعتماد المسودات فقط");
        if (order.Lines.Count == 0)
            return Error.Validation("PO.NoLines", "أمر الشراء بدون بنود");

        order.Status = PurchaseOrderStatus.Approved;
        order.ApprovedAt = DateTime.UtcNow;
        order.ApprovedBy = command.UserId;
        uow.Repository<PurchaseOrder>().Update(order);
        await uow.SaveChangesAsync(ct);

        await audit.RecordAsync(order.BranchId, command.UserId, "purchases", "purchase_orders",
            order.Id, "Approved", null, new { order.OrderNumber }, ct: ct);

        return await new GetPurchaseOrderQueryHandler(uow, data).HandleAsync(new GetPurchaseOrderQuery(order.Id), ct);
    }
}

public sealed record CancelPurchaseOrderCommand(long OrderId, long UserId) : ICommand<Result>;

internal sealed class CancelPurchaseOrderCommandHandler(IUnitOfWork uow, IAuditService audit)
    : ICommandHandler<CancelPurchaseOrderCommand, Result>
{
    public async Task<Result> HandleAsync(CancelPurchaseOrderCommand command, CancellationToken ct)
    {
        var order = await uow.Repository<PurchaseOrder>().GetByIdAsync(command.OrderId, ct);
        if (order is null) return Error.NotFound("PO.NotFound", "أمر الشراء غير موجود");
        if (order.Status is PurchaseOrderStatus.Cancelled or PurchaseOrderStatus.FullyReceived)
            return Error.Validation("PO.InvalidStatus", "لا يمكن إلغاء هذا الأمر");

        var hasGrn = await uow.Repository<GoodsReceiptNote>().QueryNoTracking()
            .AnyAsync(g => g.PurchaseOrderId == order.Id && g.Status == GoodsReceiptStatus.Posted, ct);
        if (hasGrn)
            return Error.Validation("PO.HasReceipts", "لا يمكن إلغاء أمر له استلامات مُرحّلة");

        order.Status = PurchaseOrderStatus.Cancelled;
        uow.Repository<PurchaseOrder>().Update(order);
        await uow.SaveChangesAsync(ct);

        await audit.RecordAsync(order.BranchId, command.UserId, "purchases", "purchase_orders",
            order.Id, "Cancelled", null, null, ct: ct);
        return Result.Success();
    }
}

public sealed record CreateGoodsReceiptCommand(CreateGoodsReceiptRequest Request, long UserId)
    : ICommand<Result<GoodsReceiptDetailDto>>;

internal sealed class CreateGoodsReceiptCommandHandler(IUnitOfWork uow, IPurchasesDataAccess data)
    : ICommandHandler<CreateGoodsReceiptCommand, Result<GoodsReceiptDetailDto>>
{
    public async Task<Result<GoodsReceiptDetailDto>> HandleAsync(CreateGoodsReceiptCommand command, CancellationToken ct)
    {
        var req = command.Request;
        if (req.Lines.Count == 0)
            return Error.Validation("GRN.NoLines", "أضف سطراً واحداً على الأقل");

        var order = await uow.Repository<PurchaseOrder>().Query()
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == req.PurchaseOrderId, ct);
        if (order is null) return Error.NotFound("PO.NotFound", "أمر الشراء غير موجود");
        if (order.Status is PurchaseOrderStatus.Draft or PurchaseOrderStatus.Cancelled)
            return Error.Validation("PO.NotApproved", "يجب اعتماد أمر الشراء أولاً");

        var received = await data.GetReceivedQuantitiesByPoLineAsync(order.Id, ct);
        var grnLines = new List<GoodsReceiptLine>();

        foreach (var reqLine in req.Lines)
        {
            var poLine = order.Lines.FirstOrDefault(l => l.Id == reqLine.PoLineId);
            if (poLine is null)
                return Error.Validation("GRN.InvalidLine", $"السطر {reqLine.PoLineId} غير موجود في الأمر");
            if (reqLine.Quantity <= 0)
                return Error.Validation("GRN.InvalidQty", "الكمية يجب أن تكون أكبر من صفر");

            received.TryGetValue(poLine.Id, out var already);
            if (already + reqLine.Quantity > poLine.Quantity + 0.0001m)
                return Error.Validation("GRN.ExcessQty", "الكمية المستلمة تتجاوز المتبقي في أمر الشراء");

            grnLines.Add(new GoodsReceiptLine
            {
                PoLineId = poLine.Id,
                ProductId = poLine.ProductId,
                Quantity = reqLine.Quantity,
                UnitCost = poLine.UnitCost,
            });
        }

        var grn = new GoodsReceiptNote
        {
            BranchId = order.BranchId,
            PurchaseOrderId = order.Id,
            GrnNumber = await data.NextGrnNumberAsync(order.BranchId, ct),
            ReceiptDate = req.ReceiptDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            Status = GoodsReceiptStatus.Draft,
            Notes = req.Notes?.Trim(),
            CreatedAt = DateTime.UtcNow,
            CreatedBy = command.UserId,
            Lines = grnLines,
        };

        await uow.Repository<GoodsReceiptNote>().AddAsync(grn, ct);
        await uow.SaveChangesAsync(ct);

        return await new GetGoodsReceiptQueryHandler(uow, data).HandleAsync(new GetGoodsReceiptQuery(grn.Id), ct);
    }
}

public sealed record PostGoodsReceiptCommand(long GrnId, long UserId) : ICommand<Result<GoodsReceiptDetailDto>>;

internal sealed class PostGoodsReceiptCommandHandler(
    IUnitOfWork uow, IPurchasesDataAccess data, IInventoryPostingService posting, IAuditService audit)
    : ICommandHandler<PostGoodsReceiptCommand, Result<GoodsReceiptDetailDto>>
{
    public async Task<Result<GoodsReceiptDetailDto>> HandleAsync(PostGoodsReceiptCommand command, CancellationToken ct)
    {
        var grn = await uow.Repository<GoodsReceiptNote>().Query()
            .Include(g => g.Lines)
            .Include(g => g.PurchaseOrder)
            .FirstOrDefaultAsync(g => g.Id == command.GrnId, ct);
        if (grn is null) return Error.NotFound("GRN.NotFound", "إشعار الاستلام غير موجود");
        if (grn.Status != GoodsReceiptStatus.Draft)
            return Error.Validation("GRN.NotDraft", "تم ترحيل هذا الاستلام مسبقاً");

        foreach (var line in grn.Lines)
        {
            var product = await uow.Repository<Product>().GetByIdAsync(line.ProductId, ct);
            if (product is null || !product.IsStockTracked) continue;

            var post = await posting.PostAsync(new InventoryPostRequest(
                grn.BranchId, line.ProductId, InventoryTransactionType.PurchaseReceipt,
                line.Quantity, line.UnitCost, "goods_receipt", grn.Id, line.Id, grn.Notes,
                $"grn-{grn.Id}-line-{line.Id}"), command.UserId, ct);
            if (post.IsFailure) return post.Error;
            line.InventoryLedgerId = post.Value!.LedgerId;
        }

        grn.Status = GoodsReceiptStatus.Posted;
        grn.PostedAt = DateTime.UtcNow;
        uow.Repository<GoodsReceiptNote>().Update(grn);
        await uow.SaveChangesAsync(ct);

        await data.UpdatePurchaseOrderReceiptStatusAsync(grn.PurchaseOrderId, ct);

        await audit.RecordAsync(grn.BranchId, command.UserId, "purchases", "goods_receipts",
            grn.Id, "Posted", null, new { grn.GrnNumber, grn.PurchaseOrderId }, ct: ct);

        return await new GetGoodsReceiptQueryHandler(uow, data).HandleAsync(new GetGoodsReceiptQuery(grn.Id), ct);
    }
}

public sealed record CreateInvoiceFromGrnCommand(long GrnId, long UserId) : ICommand<Result<PurchaseInvoiceDetailDto>>;

internal sealed class CreateInvoiceFromGrnCommandHandler(IUnitOfWork uow, IPurchasesDataAccess purchases)
    : ICommandHandler<CreateInvoiceFromGrnCommand, Result<PurchaseInvoiceDetailDto>>
{
    public async Task<Result<PurchaseInvoiceDetailDto>> HandleAsync(CreateInvoiceFromGrnCommand command, CancellationToken ct)
    {
        var grn = await uow.Repository<GoodsReceiptNote>().Query()
            .Include(g => g.Lines)
            .Include(g => g.PurchaseOrder).ThenInclude(o => o.Supplier)
            .FirstOrDefaultAsync(g => g.Id == command.GrnId, ct);
        if (grn is null) return Error.NotFound("GRN.NotFound", "إشعار الاستلام غير موجود");
        if (grn.Status != GoodsReceiptStatus.Posted)
            return Error.Validation("GRN.NotPosted", "يجب ترحيل الاستلام أولاً");

        var invoiced = await purchases.GetInvoicedQuantitiesByGrnLineAsync(grn.Id, ct);
        var lineReqs = new List<PurchaseLineRequest>();
        foreach (var line in grn.Lines)
        {
            invoiced.TryGetValue(line.Id, out var alreadyInvoiced);
            var qty = line.Quantity - alreadyInvoiced;
            if (qty <= 0.0001m) continue;

            var poLine = await uow.Repository<PurchaseOrderLine>().GetByIdAsync(line.PoLineId, ct);
            lineReqs.Add(new PurchaseLineRequest(
                line.ProductId, qty, line.UnitCost, poLine?.TaxRate, line.PoLineId, line.Id));
        }

        if (lineReqs.Count == 0)
            return Error.Validation("GRN.FullyInvoiced", "تم فوترة كل الكميات المستلمة");

        var order = grn.PurchaseOrder;
        var supplier = await uow.Repository<Supplier>().GetByIdAsync(order.SupplierId, ct);
        var invoice = new PurchaseInvoice
        {
            BranchId = grn.BranchId,
            InvoiceNumber = await purchases.NextPurchaseInvoiceNumberAsync(grn.BranchId, ct),
            SupplierId = order.SupplierId,
            InvoiceDate = DateOnly.FromDateTime(DateTime.UtcNow),
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(supplier?.PaymentTermsDays ?? 30),
            Status = PurchaseInvoiceStatus.Draft,
            PurchaseOrderId = order.Id,
            GoodsReceiptId = grn.Id,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = command.UserId,
        };

        var productIds = lineReqs.Select(l => l.ProductId).Distinct().ToList();
        var products = await uow.Repository<Product>().QueryNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        decimal subtotal = 0, taxTotal = 0;
        var lineNum = 1;
        foreach (var reqLine in lineReqs)
        {
            var taxRate = reqLine.TaxRate ?? products[reqLine.ProductId].TaxRate;
            var calc = PosCalculator.CalcLine(reqLine.Quantity, reqLine.UnitCost, 0, taxRate);
            subtotal += calc.Subtotal;
            taxTotal += calc.TaxAmount;

            invoice.Lines.Add(new PurchaseInvoiceLine
            {
                LineNumber = lineNum++,
                ProductId = reqLine.ProductId,
                Quantity = reqLine.Quantity,
                UnitCost = reqLine.UnitCost,
                TaxRate = taxRate,
                TaxAmount = calc.TaxAmount,
                LineTotal = calc.LineTotal,
                PoLineId = reqLine.PoLineId,
                GrnLineId = reqLine.GrnLineId,
            });
        }

        invoice.Subtotal = subtotal;
        invoice.TaxAmount = taxTotal;
        invoice.GrandTotal = subtotal + taxTotal;

        await uow.Repository<PurchaseInvoice>().AddAsync(invoice, ct);
        await uow.SaveChangesAsync(ct);

        return await new GetPurchaseInvoiceQueryHandler(uow, purchases)
            .HandleAsync(new GetPurchaseInvoiceQuery(invoice.Id), ct);
    }
}
