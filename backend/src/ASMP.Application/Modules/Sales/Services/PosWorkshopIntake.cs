using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Common;
using ASMP.Application.Modules.Sales.Dtos;
using ASMP.Application.Modules.Sales.Services;
using ASMP.Domain.Common;
using ASMP.Domain.Products;
using ASMP.Domain.Vehicles;
using ASMP.Domain.Workshop;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Sales.Services;

internal static class PosWorkshopIntake
{
    public static async Task<Result<ServiceOrder>> EnsureOrderWithCartLinesAsync(
        IUnitOfWork uow,
        IWorkshopDataAccess workshopData,
        IInventoryDataAccess inventoryData,
        long branchId,
        long customerId,
        long vehicleId,
        decimal headerDiscount,
        string? notes,
        IReadOnlyList<PosLineRequest> lines,
        long userId,
        CancellationToken ct)
    {
        if (lines.Count == 0)
            return Error.Validation("Pos.NoLines", "أضف منتجاً أو خدمة واحدة على الأقل");

        var stockCheck = await ValidateStockAsync(uow, inventoryData, branchId, lines, ct);
        if (stockCheck.IsFailure) return stockCheck.Error;

        var visit = await uow.Repository<Visit>().Query()
            .Where(v => v.VehicleId == vehicleId && v.CustomerId == customerId)
            .Where(v => v.Status != VisitStatus.Completed && v.Status != VisitStatus.Cancelled)
            .OrderByDescending(v => v.CheckInAt)
            .FirstOrDefaultAsync(ct);

        if (visit is null)
        {
            var vehicle = await uow.Repository<Vehicle>().GetByIdAsync(vehicleId, ct);
            if (vehicle is null)
                return Error.NotFound("Vehicle.NotFound", "المركبة غير موجودة");

            if (vehicle.CurrentMileage.HasValue)
            {
                var mileageResult = vehicle.RecordMileage(vehicle.CurrentMileage.Value);
                if (mileageResult.IsFailure) return mileageResult.Error;
                await uow.Repository<MileageLog>().AddAsync(
                    MileageLog.Create(vehicle.Id, vehicle.CurrentMileage.Value, MileageSourceType.ServiceOrder, null, userId, branchId), ct);
                uow.Repository<Vehicle>().Update(vehicle);
            }

            visit = new Visit
            {
                BranchId = branchId,
                CustomerId = customerId,
                VehicleId = vehicleId,
                VisitNumber = await workshopData.NextVisitNumberAsync(branchId, ct),
                CheckInAt = DateTime.UtcNow,
                MileageIn = vehicle?.CurrentMileage,
                CustomerComplaint = notes?.Trim(),
                Status = VisitStatus.CheckedIn,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = userId,
            };
            await uow.Repository<Visit>().AddAsync(visit, ct);
            await uow.SaveChangesAsync(ct);
        }

        var order = new ServiceOrder
        {
            BranchId = branchId,
            VisitId = visit.Id,
            OrderNumber = await workshopData.NextServiceOrderNumberAsync(branchId, ct),
            Status = ServiceOrderStatus.Draft,
            Priority = ServiceOrderPriority.Normal,
            Notes = notes?.Trim(),
            DiscountAmount = headerDiscount,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId,
        };
        await uow.Repository<ServiceOrder>().AddAsync(order, ct);
        await uow.SaveChangesAsync(ct);
        await uow.Repository<ServiceOrderStatusHistory>().AddAsync(new ServiceOrderStatusHistory
        {
            ServiceOrderId = order.Id,
            ToStatus = ServiceOrderStatus.Draft,
            ChangedAt = DateTime.UtcNow,
            ChangedBy = userId,
            Notes = "إنشاء من نقطة البيع",
        }, ct);

        if (visit.Status == VisitStatus.CheckedIn)
        {
            visit.Status = VisitStatus.InProgress;
            visit.UpdatedAt = DateTime.UtcNow;
            visit.UpdatedBy = userId;
            uow.Repository<Visit>().Update(visit);
        }

        await uow.SaveChangesAsync(ct);

        var products = await LoadProductsAsync(uow, lines, ct);
        var maxSort = 0;

        foreach (var reqLine in lines)
        {
            var lineType = reqLine.ProductId.HasValue ? ServiceOrderLineType.Part : ServiceOrderLineType.Labor;
            var taxRate = reqLine.TaxRate ?? 15m;
            var unitPrice = reqLine.UnitPrice;
            var description = reqLine.Description.Trim();
            string? serviceCode = null;

            if (reqLine.ProductId.HasValue && products.TryGetValue(reqLine.ProductId.Value, out var product))
            {
                taxRate = product.TaxRate;
                if (unitPrice <= 0) unitPrice = product.SellPrice;
                if (string.IsNullOrWhiteSpace(description)) description = product.NameAr ?? product.Name;
            }

            var calc = PosCalculator.CalcLine(reqLine.Quantity, unitPrice, reqLine.DiscountAmount, taxRate);
            await uow.Repository<ServiceOrderLine>().AddAsync(new ServiceOrderLine
            {
                ServiceOrderId = order.Id,
                LineType = lineType,
                ProductId = reqLine.ProductId,
                ServiceCode = serviceCode,
                Description = description,
                Quantity = reqLine.Quantity,
                UnitPrice = unitPrice,
                DiscountAmount = reqLine.DiscountAmount,
                TaxRate = taxRate,
                TaxAmount = calc.TaxAmount,
                LineTotal = calc.LineTotal,
                SortOrder = ++maxSort,
            }, ct);
        }

        order.UpdatedAt = DateTime.UtcNow;
        order.UpdatedBy = userId;
        uow.Repository<ServiceOrder>().Update(order);
        await uow.SaveChangesAsync(ct);
        await workshopData.RecalculateServiceOrderTotalsAsync(order.Id, ct);

        var reloaded = await uow.Repository<ServiceOrder>().Query()
            .Include(o => o.Lines)
            .Include(o => o.Visit)
            .FirstAsync(o => o.Id == order.Id, ct);

        return reloaded.Lines.Count == 0
            ? Error.Validation("ServiceOrder.NoLines", "أضف بنوداً قبل الفوترة")
            : reloaded;
    }

    private static async Task<Result> ValidateStockAsync(
        IUnitOfWork uow,
        IInventoryDataAccess inventoryData,
        long branchId,
        IReadOnlyList<PosLineRequest> lines,
        CancellationToken ct)
    {
        var productIds = lines.Where(l => l.ProductId.HasValue).Select(l => l.ProductId!.Value).Distinct().ToList();
        if (productIds.Count == 0) return Result.Success();

        var products = await uow.Repository<Product>().QueryNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);
        var stock = await inventoryData.GetStockQuantitiesAsync(branchId, productIds, ct);

        foreach (var line in lines.Where(l => l.ProductId.HasValue))
        {
            if (!products.TryGetValue(line.ProductId!.Value, out var p) || !p.IsStockTracked) continue;
            stock.TryGetValue(line.ProductId.Value, out var qty);
            if (qty < line.Quantity)
                return Error.Validation("Pos.InsufficientStock", $"الكمية غير كافية لـ {p.Name}. المتاح: {qty:N2}");
        }

        return Result.Success();
    }

    private static async Task<Dictionary<long, Product>> LoadProductsAsync(
        IUnitOfWork uow,
        IReadOnlyList<PosLineRequest> lines,
        CancellationToken ct)
    {
        var productIds = lines.Where(l => l.ProductId.HasValue).Select(l => l.ProductId!.Value).Distinct().ToList();
        if (productIds.Count == 0) return [];

        return await uow.Repository<Product>().QueryNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);
    }
}
