using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Purchases.Dtos;
using ASMP.Domain.Common;
using ASMP.Domain.Products;
using ASMP.Domain.Purchases;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Purchases.Queries;

public sealed record ListPurchaseOrdersQuery(PagedRequest Request, long? BranchId, byte? Status, long? SupplierId)
    : IQuery<PagedResult<PurchaseOrderListItemDto>>;

internal sealed class ListPurchaseOrdersQueryHandler(IUnitOfWork uow, ICurrentUser user)
    : IQueryHandler<ListPurchaseOrdersQuery, PagedResult<PurchaseOrderListItemDto>>
{
    public async Task<PagedResult<PurchaseOrderListItemDto>> HandleAsync(ListPurchaseOrdersQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return new PagedResult<PurchaseOrderListItemDto>([], 1, 20, 0);

        var req = query.Request;
        var q = uow.Repository<PurchaseOrder>().QueryNoTracking()
            .Where(o => o.BranchId == branch.Value);

        if (query.SupplierId.HasValue) q = q.Where(o => o.SupplierId == query.SupplierId.Value);
        if (query.Status.HasValue) q = q.Where(o => (byte)o.Status == query.Status.Value);
        if (!string.IsNullOrWhiteSpace(req.Search))
        {
            var s = req.Search.Trim();
            q = q.Where(o =>
                EF.Functions.Like(o.OrderNumber, $"%{s}%") ||
                EF.Functions.Like(o.Supplier.Name, $"%{s}%") ||
                (o.Supplier.NameAr != null && EF.Functions.Like(o.Supplier.NameAr, $"%{s}%")));
        }

        var total = await q.LongCountAsync(ct);
        var raw = await q
            .Include(o => o.Supplier)
            .Include(o => o.Lines)
            .OrderByDescending(o => o.OrderDate)
            .Skip(req.Skip).Take(req.SafePageSize)
            .ToListAsync(ct);

        var orderIds = raw.Select(o => o.Id).ToList();
        var receivedTotals = orderIds.Count == 0
            ? new Dictionary<long, decimal>()
            : await uow.Repository<GoodsReceiptLine>().QueryNoTracking()
                .Where(l => orderIds.Contains(l.Grn.PurchaseOrderId) && l.Grn.Status == GoodsReceiptStatus.Posted)
                .GroupBy(l => l.Grn.PurchaseOrderId)
                .Select(g => new { OrderId = g.Key, Qty = g.Sum(x => x.Quantity) })
                .ToDictionaryAsync(x => x.OrderId, x => x.Qty, ct);

        var orderedTotals = raw.ToDictionary(o => o.Id, o => o.Lines.Sum(l => l.Quantity));

        var items = raw.Select(o =>
        {
            receivedTotals.TryGetValue(o.Id, out var recv);
            orderedTotals.TryGetValue(o.Id, out var ord);
            var pct = ord > 0 ? Math.Min(100, recv / ord * 100) : 0;
            return new PurchaseOrderListItemDto(
                o.Id, o.PublicId, o.OrderNumber, SupplierDisplay.Name(o.Supplier.Name, o.Supplier.NameAr),
                o.OrderDate, (byte)o.Status, o.GrandTotal, pct);
        }).ToList();

        return new PagedResult<PurchaseOrderListItemDto>(items, req.SafePage, req.SafePageSize, total);
    }
}

public sealed record GetPurchaseOrderQuery(long Id) : IQuery<Result<PurchaseOrderDetailDto>>;

internal sealed class GetPurchaseOrderQueryHandler(IUnitOfWork uow, IPurchasesDataAccess purchases)
    : IQueryHandler<GetPurchaseOrderQuery, Result<PurchaseOrderDetailDto>>
{
    public async Task<Result<PurchaseOrderDetailDto>> HandleAsync(GetPurchaseOrderQuery query, CancellationToken ct)
    {
        var order = await uow.Repository<PurchaseOrder>().QueryNoTracking()
            .Include(o => o.Supplier)
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == query.Id, ct);
        if (order is null) return Error.NotFound("PO.NotFound", "أمر الشراء غير موجود");

        var productIds = order.Lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await uow.Repository<Product>().QueryNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var received = await purchases.GetReceivedQuantitiesByPoLineAsync(order.Id, ct);

        var lines = order.Lines.OrderBy(l => l.LineNumber).Select(l =>
        {
            products.TryGetValue(l.ProductId, out var p);
            received.TryGetValue(l.Id, out var recv);
            return new PurchaseOrderLineDto(
                l.Id, l.LineNumber, l.ProductId, ProductDisplayName.Choose(p?.Name, p?.NameAr), p?.Sku,
                l.Quantity, l.UnitCost, l.TaxRate, l.TaxAmount, l.LineTotal,
                recv, Math.Max(0, l.Quantity - recv));
        }).ToList();

        var receipts = await uow.Repository<GoodsReceiptNote>().QueryNoTracking()
            .Where(g => g.PurchaseOrderId == order.Id)
            .OrderByDescending(g => g.ReceiptDate)
            .Select(g => new GoodsReceiptSummaryDto(
                g.Id, g.GrnNumber, g.ReceiptDate, (byte)g.Status,
                g.Lines.Sum(l => l.Quantity)))
            .ToListAsync(ct);

        return new PurchaseOrderDetailDto(
            order.Id, order.PublicId, order.OrderNumber, order.SupplierId,
            SupplierDisplay.Name(order.Supplier.Name, order.Supplier.NameAr),
            order.BranchId, (byte)order.Status, order.OrderDate, order.ExpectedDeliveryDate,
            order.Subtotal, order.TaxAmount, order.GrandTotal, order.Notes,
            order.CreatedAt, order.ApprovedAt, lines, receipts);
    }
}

public sealed record ListGoodsReceiptsQuery(PagedRequest Request, long? BranchId, long? OrderId, byte? Status)
    : IQuery<PagedResult<GoodsReceiptListItemDto>>;

internal sealed class ListGoodsReceiptsQueryHandler(IUnitOfWork uow, ICurrentUser user)
    : IQueryHandler<ListGoodsReceiptsQuery, PagedResult<GoodsReceiptListItemDto>>
{
    public async Task<PagedResult<GoodsReceiptListItemDto>> HandleAsync(ListGoodsReceiptsQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return new PagedResult<GoodsReceiptListItemDto>([], 1, 20, 0);

        var req = query.Request;
        var q = uow.Repository<GoodsReceiptNote>().QueryNoTracking()
            .Where(g => g.BranchId == branch.Value);

        if (query.OrderId.HasValue) q = q.Where(g => g.PurchaseOrderId == query.OrderId.Value);
        if (query.Status.HasValue) q = q.Where(g => (byte)g.Status == query.Status.Value);
        if (!string.IsNullOrWhiteSpace(req.Search))
        {
            var s = req.Search.Trim();
            q = q.Where(g =>
                EF.Functions.Like(g.GrnNumber, $"%{s}%") ||
                EF.Functions.Like(g.PurchaseOrder.OrderNumber, $"%{s}%"));
        }

        var total = await q.LongCountAsync(ct);
        var items = await q
            .Include(g => g.PurchaseOrder).ThenInclude(o => o.Supplier)
            .OrderByDescending(g => g.ReceiptDate)
            .Skip(req.Skip).Take(req.SafePageSize)
            .Select(g => new GoodsReceiptListItemDto(
                g.Id, g.PublicId, g.GrnNumber, g.PurchaseOrder.OrderNumber,
                g.PurchaseOrder.Supplier.NameAr ?? g.PurchaseOrder.Supplier.Name, g.ReceiptDate, (byte)g.Status,
                g.Lines.Sum(l => l.Quantity)))
            .ToListAsync(ct);

        return new PagedResult<GoodsReceiptListItemDto>(items, req.SafePage, req.SafePageSize, total);
    }
}

public sealed record GetGoodsReceiptQuery(long Id) : IQuery<Result<GoodsReceiptDetailDto>>;

internal sealed class GetGoodsReceiptQueryHandler(IUnitOfWork uow, IPurchasesDataAccess purchases)
    : IQueryHandler<GetGoodsReceiptQuery, Result<GoodsReceiptDetailDto>>
{
    public async Task<Result<GoodsReceiptDetailDto>> HandleAsync(GetGoodsReceiptQuery query, CancellationToken ct)
    {
        var grn = await uow.Repository<GoodsReceiptNote>().QueryNoTracking()
            .Include(g => g.PurchaseOrder).ThenInclude(o => o.Supplier)
            .Include(g => g.Lines)
            .FirstOrDefaultAsync(g => g.Id == query.Id, ct);
        if (grn is null) return Error.NotFound("GRN.NotFound", "إشعار الاستلام غير موجود");

        var poLines = await uow.Repository<PurchaseOrderLine>().QueryNoTracking()
            .Where(l => grn.Lines.Select(x => x.PoLineId).Contains(l.Id))
            .ToDictionaryAsync(l => l.Id, ct);

        var productIds = grn.Lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await uow.Repository<Product>().QueryNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var lines = grn.Lines.Select(l =>
        {
            products.TryGetValue(l.ProductId, out var p);
            poLines.TryGetValue(l.PoLineId, out var poLine);
            return new GoodsReceiptLineDto(
                l.Id, l.PoLineId, l.ProductId, ProductDisplayName.Choose(p?.Name, p?.NameAr), p?.Sku,
                l.Quantity, l.UnitCost, poLine?.Quantity ?? 0, poLine?.UnitCost ?? 0,
                l.InventoryLedgerId);
        }).ToList();

        return new GoodsReceiptDetailDto(
            grn.Id, grn.PublicId, grn.GrnNumber, grn.PurchaseOrderId, grn.PurchaseOrder.OrderNumber,
            grn.PurchaseOrder.SupplierId, SupplierDisplay.Name(grn.PurchaseOrder.Supplier.Name, grn.PurchaseOrder.Supplier.NameAr), grn.BranchId, (byte)grn.Status,
            grn.ReceiptDate, grn.Notes, grn.CreatedAt, grn.PostedAt, lines);
    }
}

public sealed record GetThreeWayMatchQuery(long? InvoiceId, long? OrderId) : IQuery<Result<ThreeWayMatchReportDto>>;

internal sealed class GetThreeWayMatchQueryHandler(IUnitOfWork uow, IPurchasesDataAccess purchases)
    : IQueryHandler<GetThreeWayMatchQuery, Result<ThreeWayMatchReportDto>>
{
    public async Task<Result<ThreeWayMatchReportDto>> HandleAsync(GetThreeWayMatchQuery query, CancellationToken ct)
    {
        long? orderId = query.OrderId;
        long? invoiceId = query.InvoiceId;
        long? grnId = null;

        if (invoiceId.HasValue)
        {
            var inv = await uow.Repository<PurchaseInvoice>().QueryNoTracking()
                .FirstOrDefaultAsync(i => i.Id == invoiceId.Value, ct);
            if (inv is null) return Error.NotFound("Purchase.NotFound", "الفاتورة غير موجودة");
            orderId = inv.PurchaseOrderId;
            grnId = inv.GoodsReceiptId;
        }

        if (!orderId.HasValue)
            return Error.Validation("Match.Required", "معرّف أمر الشراء أو الفاتورة مطلوب");

        var report = await ThreeWayMatchBuilder.BuildAsync(uow, purchases, orderId.Value, grnId, invoiceId, ct);
        return report;
    }
}

internal static class ThreeWayMatchBuilder
{
    public static async Task<ThreeWayMatchReportDto> BuildAsync(
        IUnitOfWork uow, IPurchasesDataAccess purchases,
        long orderId, long? grnId, long? invoiceId, CancellationToken ct)
    {
        var order = await uow.Repository<PurchaseOrder>().QueryNoTracking()
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct);

        var received = await purchases.GetReceivedQuantitiesByPoLineAsync(orderId, ct);
        var productIds = order!.Lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await uow.Repository<Product>().QueryNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        Dictionary<long, decimal> invoicedByPoLine = [];
        if (invoiceId.HasValue)
        {
            var invLines = await uow.Repository<PurchaseInvoiceLine>().QueryNoTracking()
                .Where(l => l.InvoiceId == invoiceId.Value)
                .ToListAsync(ct);
            invoicedByPoLine = invLines
                .Where(l => l.PoLineId.HasValue)
                .GroupBy(l => l.PoLineId!.Value)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        }

        var matchLines = new List<ThreeWayMatchLineDto>();
        var alerts = new List<string>();

        foreach (var poLine in order.Lines.OrderBy(l => l.LineNumber))
        {
            products.TryGetValue(poLine.ProductId, out var p);
            received.TryGetValue(poLine.Id, out var recvQty);
            invoicedByPoLine.TryGetValue(poLine.Id, out var invQty);

            decimal? invoiceUnitCost = null;
            if (invoiceId.HasValue)
            {
                invoiceUnitCost = await uow.Repository<PurchaseInvoiceLine>().QueryNoTracking()
                    .Where(l => l.InvoiceId == invoiceId.Value && l.PoLineId == poLine.Id)
                    .Select(l => (decimal?)l.UnitCost)
                    .FirstOrDefaultAsync(ct);
            }

            var qtyMismatch = invQty > recvQty + 0.0001m || recvQty > poLine.Quantity + 0.0001m;
            var priceMismatch = invoiceUnitCost.HasValue &&
                Math.Abs(invoiceUnitCost.Value - poLine.UnitCost) > 0.01m;

            if (qtyMismatch)
                alerts.Add($"اختلاف كمية: {ProductDisplayName.Choose(p?.Name, p?.NameAr)} — أمر {poLine.Quantity} / استلام {recvQty} / فاتورة {invQty}");
            if (priceMismatch)
                alerts.Add($"اختلاف سعر: {ProductDisplayName.Choose(p?.Name, p?.NameAr)} — أمر {poLine.UnitCost:N2} / فاتورة {invoiceUnitCost:N2}");

            matchLines.Add(new ThreeWayMatchLineDto(
                poLine.Id, null, null, ProductDisplayName.Choose(p?.Name, p?.NameAr), p?.Sku,
                poLine.Quantity, recvQty, invQty,
                poLine.UnitCost, invoiceUnitCost ?? poLine.UnitCost,
                qtyMismatch, priceMismatch));
        }

        string? orderNumber = order.OrderNumber;
        string? grnNumber = grnId.HasValue
            ? await uow.Repository<GoodsReceiptNote>().QueryNoTracking()
                .Where(g => g.Id == grnId.Value).Select(g => g.GrnNumber).FirstOrDefaultAsync(ct)
            : null;
        string? invoiceNumber = invoiceId.HasValue
            ? await uow.Repository<PurchaseInvoice>().QueryNoTracking()
                .Where(i => i.Id == invoiceId.Value).Select(i => i.InvoiceNumber).FirstOrDefaultAsync(ct)
            : null;

        var isMatched = matchLines.All(l => !l.QtyMismatch && !l.PriceMismatch) &&
                        matchLines.Any(l => l.InvoicedQty > 0);

        return new ThreeWayMatchReportDto(
            orderId, orderNumber, grnId, grnNumber, invoiceId, invoiceNumber,
            isMatched, matchLines, alerts);
    }
}
