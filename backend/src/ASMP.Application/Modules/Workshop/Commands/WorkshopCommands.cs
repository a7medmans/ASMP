using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Notifications;
using ASMP.Application.Abstractions.Inventory;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Sales.Services;
using ASMP.Application.Modules.Workshop.Dtos;
using ASMP.Application.Modules.Workshop.Queries;
using ASMP.Domain.Common;
using ASMP.Domain.Customers;
using ASMP.Domain.Inventory;
using ASMP.Domain.Products;
using ASMP.Domain.Sales;
using ASMP.Domain.Vehicles;
using ASMP.Domain.Workshop;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Workshop.Commands;

public sealed record CheckInVisitCommand(CheckInVisitRequest Request, long UserId, long? BranchId)
    : ICommand<Result<VisitDetailDto>>;

internal sealed class CheckInVisitCommandHandler(IUnitOfWork uow, IWorkshopDataAccess data, ICurrentUser user)
    : ICommandHandler<CheckInVisitCommand, Result<VisitDetailDto>>
{
    public async Task<Result<VisitDetailDto>> HandleAsync(CheckInVisitCommand command, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, command.BranchId);
        if (branch.IsFailure) return branch.Error;

        var req = command.Request;
        if (await uow.Repository<Customer>().GetByIdAsync(req.CustomerId, ct) is null)
            return Error.NotFound("Customer.NotFound", "العميل غير موجود");

        var vehicle = await uow.Repository<Vehicle>().GetByIdAsync(req.VehicleId, ct);
        if (vehicle is null) return Error.NotFound("Vehicle.NotFound", "المركبة غير موجودة");

        if (req.MileageIn.HasValue)
        {
            var mileageResult = vehicle.RecordMileage(req.MileageIn.Value);
            if (mileageResult.IsFailure) return mileageResult.Error;
            await uow.Repository<MileageLog>().AddAsync(
                MileageLog.Create(vehicle.Id, req.MileageIn.Value, MileageSourceType.ServiceOrder, null, command.UserId, branch.Value), ct);
            uow.Repository<Vehicle>().Update(vehicle);
        }

        var visit = new Visit
        {
            BranchId = branch.Value,
            CustomerId = req.CustomerId,
            VehicleId = req.VehicleId,
            VisitNumber = await data.NextVisitNumberAsync(branch.Value, ct),
            CheckInAt = DateTime.UtcNow,
            MileageIn = req.MileageIn,
            FuelLevel = req.FuelLevel,
            CustomerComplaint = req.CustomerComplaint?.Trim(),
            Status = VisitStatus.CheckedIn,
            AssignedAdvisorId = req.AssignedAdvisorId,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = command.UserId,
        };

        await uow.Repository<Visit>().AddAsync(visit, ct);
        await uow.SaveChangesAsync(ct);

        return await new GetVisitQueryHandler(uow, data, user).HandleAsync(new GetVisitQuery(visit.Id), ct);
    }
}

public sealed record CheckOutVisitCommand(long VisitId, long UserId) : ICommand<Result<VisitDetailDto>>;

internal sealed class CheckOutVisitCommandHandler(IUnitOfWork uow, IWorkshopDataAccess data, ICurrentUser user)
    : ICommandHandler<CheckOutVisitCommand, Result<VisitDetailDto>>
{
    public async Task<Result<VisitDetailDto>> HandleAsync(CheckOutVisitCommand command, CancellationToken ct)
    {
        var visit = await uow.Repository<Visit>().GetByIdAsync(command.VisitId, ct);
        if (visit is null) return Error.NotFound("Visit.NotFound", "الزيارة غير موجودة");

        visit.Status = VisitStatus.Completed;
        visit.CheckOutAt = DateTime.UtcNow;
        visit.UpdatedAt = DateTime.UtcNow;
        visit.UpdatedBy = command.UserId;
        uow.Repository<Visit>().Update(visit);
        await uow.SaveChangesAsync(ct);

        return await new GetVisitQueryHandler(uow, data, user).HandleAsync(new GetVisitQuery(visit.Id), ct);
    }
}

public sealed record CreateServiceOrderCommand(CreateServiceOrderRequest Request, long UserId)
    : ICommand<Result<ServiceOrderDetailDto>>;

internal sealed class CreateServiceOrderCommandHandler(IUnitOfWork uow, IWorkshopDataAccess data, ICurrentUser user)
    : ICommandHandler<CreateServiceOrderCommand, Result<ServiceOrderDetailDto>>
{
    public async Task<Result<ServiceOrderDetailDto>> HandleAsync(CreateServiceOrderCommand command, CancellationToken ct)
    {
        var visit = await uow.Repository<Visit>().GetByIdAsync(command.Request.VisitId, ct);
        if (visit is null) return Error.NotFound("Visit.NotFound", "الزيارة غير موجودة");

        var order = new ServiceOrder
        {
            BranchId = visit.BranchId,
            VisitId = visit.Id,
            OrderNumber = await data.NextServiceOrderNumberAsync(visit.BranchId, ct),
            Status = ServiceOrderStatus.Draft,
            Priority = (ServiceOrderPriority)command.Request.Priority,
            BayId = command.Request.BayId,
            AssignedTechnicianId = command.Request.AssignedTechnicianId,
            PromisedAt = command.Request.PromisedAt,
            Notes = command.Request.Notes?.Trim(),
            CreatedAt = DateTime.UtcNow,
            CreatedBy = command.UserId,
        };

        await uow.Repository<ServiceOrder>().AddAsync(order, ct);
        await WorkshopCommandHelpers.AppendStatusHistoryAsync(uow, order, null, ServiceOrderStatus.Draft, command.UserId, "إنشاء أمر الخدمة", ct);
        await uow.SaveChangesAsync(ct);

        if (visit.Status == VisitStatus.CheckedIn)
        {
            visit.Status = VisitStatus.InProgress;
            visit.UpdatedAt = DateTime.UtcNow;
            visit.UpdatedBy = command.UserId;
            uow.Repository<Visit>().Update(visit);
            await uow.SaveChangesAsync(ct);
        }

        return await new GetServiceOrderQueryHandler(uow, data, user).HandleAsync(new GetServiceOrderQuery(order.Id), ct);
    }
}

public sealed record UpdateServiceOrderCommand(long Id, UpdateServiceOrderRequest Request, long UserId)
    : ICommand<Result<ServiceOrderDetailDto>>;

internal sealed class UpdateServiceOrderCommandHandler(IUnitOfWork uow, IWorkshopDataAccess data, ICurrentUser user)
    : ICommandHandler<UpdateServiceOrderCommand, Result<ServiceOrderDetailDto>>
{
    public async Task<Result<ServiceOrderDetailDto>> HandleAsync(UpdateServiceOrderCommand command, CancellationToken ct)
    {
        var order = await uow.Repository<ServiceOrder>().GetByIdAsync(command.Id, ct);
        if (order is null) return Error.NotFound("ServiceOrder.NotFound", "أمر الخدمة غير موجود");
        if (order.Status is ServiceOrderStatus.Invoiced or ServiceOrderStatus.Cancelled)
            return Error.Validation("ServiceOrder.Locked", "لا يمكن تعديل أمر مغلق");

        var req = command.Request;
        if (req.Priority.HasValue) order.Priority = (ServiceOrderPriority)req.Priority.Value;
        if (req.BayId.HasValue) order.BayId = req.BayId;
        if (req.AssignedTechnicianId.HasValue) order.AssignedTechnicianId = req.AssignedTechnicianId;
        if (req.PromisedAt.HasValue) order.PromisedAt = req.PromisedAt;
        if (req.Notes is not null) order.Notes = req.Notes.Trim();
        if (req.DiscountAmount.HasValue) order.DiscountAmount = req.DiscountAmount.Value;

        order.UpdatedAt = DateTime.UtcNow;
        order.UpdatedBy = command.UserId;
        uow.Repository<ServiceOrder>().Update(order);
        await data.RecalculateServiceOrderTotalsAsync(order.Id, ct);

        return await new GetServiceOrderQueryHandler(uow, data, user).HandleAsync(new GetServiceOrderQuery(order.Id), ct);
    }
}

public sealed record UpdateServiceOrderStatusCommand(long Id, UpdateServiceOrderStatusRequest Request, long UserId)
    : ICommand<Result<ServiceOrderDetailDto>>;

internal sealed class UpdateServiceOrderStatusCommandHandler(
    IUnitOfWork uow, IWorkshopDataAccess data, ICurrentUser user, INotificationService notifications)
    : ICommandHandler<UpdateServiceOrderStatusCommand, Result<ServiceOrderDetailDto>>
{
    public async Task<Result<ServiceOrderDetailDto>> HandleAsync(UpdateServiceOrderStatusCommand command, CancellationToken ct)
    {
        var order = await uow.Repository<ServiceOrder>().Query()
            .Include(o => o.Visit).ThenInclude(v => v.Vehicle)
            .Include(o => o.Visit).ThenInclude(v => v.Customer)
            .FirstOrDefaultAsync(o => o.Id == command.Id, ct);
        if (order is null) return Error.NotFound("ServiceOrder.NotFound", "أمر الخدمة غير موجود");

        var newStatus = (ServiceOrderStatus)command.Request.Status;
        var from = order.Status;
        if (from == newStatus)
            return await new GetServiceOrderQueryHandler(uow, data, user).HandleAsync(new GetServiceOrderQuery(order.Id), ct);

        order.Status = newStatus;
        order.UpdatedAt = DateTime.UtcNow;
        order.UpdatedBy = command.UserId;

        if (newStatus == ServiceOrderStatus.InProgress && !order.StartedAt.HasValue)
            order.StartedAt = DateTime.UtcNow;
        if (newStatus == ServiceOrderStatus.Completed)
            order.CompletedAt = DateTime.UtcNow;

        await WorkshopCommandHelpers.AppendStatusHistoryAsync(uow, order, from, newStatus, command.UserId, command.Request.Notes, ct);
        uow.Repository<ServiceOrder>().Update(order);
        await uow.SaveChangesAsync(ct);

        if (newStatus == ServiceOrderStatus.Completed)
        {
            var c = order.Visit.Customer;
            await notifications.PublishEventAsync("service_order_completed", new Dictionary<string, string>
            {
                ["orderNumber"] = order.OrderNumber,
                ["plate"] = order.Visit.Vehicle.PlateNumber,
                ["phone"] = c.Phone ?? "",
                ["email"] = c.Email ?? "",
                ["customerName"] = c.DisplayName,
            }, order.BranchId, customerId: c.Id, vehicleId: order.Visit.VehicleId,
            referenceType: "service_order", referenceId: order.Id, ct: ct);
        }

        return await new GetServiceOrderQueryHandler(uow, data, user).HandleAsync(new GetServiceOrderQuery(order.Id), ct);
    }
}

public sealed record AddServiceOrderLineCommand(long ServiceOrderId, AddServiceOrderLineRequest Request, long UserId)
    : ICommand<Result<ServiceOrderDetailDto>>;

internal sealed class AddServiceOrderLineCommandHandler(IUnitOfWork uow, IWorkshopDataAccess data, ICurrentUser user)
    : ICommandHandler<AddServiceOrderLineCommand, Result<ServiceOrderDetailDto>>
{
    public async Task<Result<ServiceOrderDetailDto>> HandleAsync(AddServiceOrderLineCommand command, CancellationToken ct)
    {
        var order = await uow.Repository<ServiceOrder>().Query()
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == command.ServiceOrderId, ct);
        if (order is null) return Error.NotFound("ServiceOrder.NotFound", "أمر الخدمة غير موجود");
        if (order.Status is ServiceOrderStatus.Invoiced or ServiceOrderStatus.Cancelled)
            return Error.Validation("ServiceOrder.Locked", "لا يمكن تعديل أمر مغلق");

        var req = command.Request;
        var lineType = (ServiceOrderLineType)req.LineType;
        decimal taxRate = req.TaxRate ?? 15m;
        string description = req.Description.Trim();
        string? serviceCode = req.ServiceCode?.Trim();
        decimal unitPrice = req.UnitPrice;

        if (req.CatalogServiceId.HasValue)
        {
            var catalog = await data.GetServiceByIdAsync(req.CatalogServiceId.Value, ct);
            if (catalog is null) return Error.NotFound("Service.NotFound", "الخدمة غير موجودة");
            description = catalog.Name;
            serviceCode = catalog.Code;
            unitPrice = unitPrice > 0 ? unitPrice : catalog.DefaultPrice;
            taxRate = catalog.TaxRate;
        }

        if (lineType == ServiceOrderLineType.Part)
        {
            if (!req.ProductId.HasValue)
                return Error.Validation("Line.ProductRequired", "حدد المنتج لقطعة الغيار");
            var product = await uow.Repository<Product>().GetByIdAsync(req.ProductId.Value, ct);
            if (product is null) return Error.NotFound("Product.NotFound", "المنتج غير موجود");
            if (string.IsNullOrWhiteSpace(description)) description = product.Name;
            taxRate = product.TaxRate;
            if (unitPrice <= 0) unitPrice = product.SellPrice;
        }

        var calc = PosCalculator.CalcLine(req.Quantity, unitPrice, req.DiscountAmount, taxRate);
        var maxSort = order.Lines.Count == 0 ? 0 : order.Lines.Max(l => l.SortOrder);

        var line = new ServiceOrderLine
        {
            ServiceOrderId = order.Id,
            LineType = lineType,
            ProductId = req.ProductId,
            ServiceCode = serviceCode,
            Description = description,
            Quantity = req.Quantity,
            UnitPrice = unitPrice,
            DiscountAmount = req.DiscountAmount,
            TaxRate = taxRate,
            TaxAmount = calc.TaxAmount,
            LineTotal = calc.LineTotal,
            TechnicianId = req.TechnicianId,
            SortOrder = maxSort + 1,
        };

        await uow.Repository<ServiceOrderLine>().AddAsync(line, ct);
        await uow.SaveChangesAsync(ct);
        await data.RecalculateServiceOrderTotalsAsync(order.Id, ct);

        return await new GetServiceOrderQueryHandler(uow, data, user).HandleAsync(new GetServiceOrderQuery(order.Id), ct);
    }
}

public sealed record RemoveServiceOrderLineCommand(long ServiceOrderId, long LineId, long UserId)
    : ICommand<Result<ServiceOrderDetailDto>>;

internal sealed class RemoveServiceOrderLineCommandHandler(IUnitOfWork uow, IWorkshopDataAccess data, ICurrentUser user)
    : ICommandHandler<RemoveServiceOrderLineCommand, Result<ServiceOrderDetailDto>>
{
    public async Task<Result<ServiceOrderDetailDto>> HandleAsync(RemoveServiceOrderLineCommand command, CancellationToken ct)
    {
        var line = await uow.Repository<ServiceOrderLine>().GetByIdAsync(command.LineId, ct);
        if (line is null || line.ServiceOrderId != command.ServiceOrderId)
            return Error.NotFound("Line.NotFound", "السطر غير موجود");
        if (line.InventoryLedgerId.HasValue)
            return Error.Validation("Line.Consumed", "لا يمكن حذف قطعة تم صرفها من المخزون");

        uow.Repository<ServiceOrderLine>().Remove(line);
        await uow.SaveChangesAsync(ct);
        await data.RecalculateServiceOrderTotalsAsync(command.ServiceOrderId, ct);

        return await new GetServiceOrderQueryHandler(uow, data, user).HandleAsync(new GetServiceOrderQuery(command.ServiceOrderId), ct);
    }
}

public sealed record ConsumeServiceOrderPartsCommand(long ServiceOrderId, long UserId) : ICommand<Result<ServiceOrderDetailDto>>;

internal sealed class ConsumeServiceOrderPartsCommandHandler(
    IUnitOfWork uow, IWorkshopDataAccess data, IInventoryPostingService posting, ICurrentUser user)
    : ICommandHandler<ConsumeServiceOrderPartsCommand, Result<ServiceOrderDetailDto>>
{
    public async Task<Result<ServiceOrderDetailDto>> HandleAsync(ConsumeServiceOrderPartsCommand command, CancellationToken ct)
    {
        var order = await uow.Repository<ServiceOrder>().Query()
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == command.ServiceOrderId, ct);
        if (order is null) return Error.NotFound("ServiceOrder.NotFound", "أمر الخدمة غير موجود");

        foreach (var line in order.Lines.Where(l => l.LineType == ServiceOrderLineType.Part && l.ProductId.HasValue && !l.InventoryLedgerId.HasValue))
        {
            var product = await uow.Repository<Product>().GetByIdAsync(line.ProductId!.Value, ct);
            if (product is null || !product.IsStockTracked) continue;

            var post = await posting.PostAsync(new InventoryPostRequest(
                order.BranchId, line.ProductId!.Value, InventoryTransactionType.ServiceConsumption,
                -line.Quantity, product.CostPrice, "service_order", order.Id, line.Id,
                $"SO {order.OrderNumber}", $"so-{order.Id}-line-{line.Id}"), command.UserId, ct);
            if (post.IsFailure) return post.Error;

            line.InventoryLedgerId = post.Value!.LedgerId;
            line.Status = ServiceOrderLineStatus.Done;
            uow.Repository<ServiceOrderLine>().Update(line);
        }

        await uow.SaveChangesAsync(ct);
        return await new GetServiceOrderQueryHandler(uow, data, user).HandleAsync(new GetServiceOrderQuery(order.Id), ct);
    }
}

public sealed record StartLaborCommand(long ServiceOrderId, StartLaborRequest Request, long UserId)
    : ICommand<Result<ServiceOrderDetailDto>>;

internal sealed class StartLaborCommandHandler(IUnitOfWork uow, IWorkshopDataAccess data, ICurrentUser user)
    : ICommandHandler<StartLaborCommand, Result<ServiceOrderDetailDto>>
{
    public async Task<Result<ServiceOrderDetailDto>> HandleAsync(StartLaborCommand command, CancellationToken ct)
    {
        var order = await uow.Repository<ServiceOrder>().GetByIdAsync(command.ServiceOrderId, ct);
        if (order is null) return Error.NotFound("ServiceOrder.NotFound", "أمر الخدمة غير موجود");

        var open = await uow.Repository<LaborTimesheet>().QueryNoTracking()
            .AnyAsync(t => t.ServiceOrderId == command.ServiceOrderId && t.TechnicianId == command.Request.TechnicianId && !t.EndedAt.HasValue, ct);
        if (open)
            return Error.Validation("Labor.AlreadyOpen", "يوجد تسجيل وقت مفتوح لهذا الفني");

        await uow.Repository<LaborTimesheet>().AddAsync(new LaborTimesheet
        {
            ServiceOrderId = command.ServiceOrderId,
            ServiceOrderLineId = command.Request.ServiceOrderLineId,
            TechnicianId = command.Request.TechnicianId,
            StartedAt = DateTime.UtcNow,
            HourlyRate = command.Request.HourlyRate,
            Notes = command.Request.Notes?.Trim(),
        }, ct);
        await uow.SaveChangesAsync(ct);

        return await new GetServiceOrderQueryHandler(uow, data, user).HandleAsync(new GetServiceOrderQuery(command.ServiceOrderId), ct);
    }
}

public sealed record StopLaborCommand(long ServiceOrderId, StopLaborRequest Request, long UserId)
    : ICommand<Result<ServiceOrderDetailDto>>;

internal sealed class StopLaborCommandHandler(IUnitOfWork uow, IWorkshopDataAccess data, ICurrentUser user)
    : ICommandHandler<StopLaborCommand, Result<ServiceOrderDetailDto>>
{
    public async Task<Result<ServiceOrderDetailDto>> HandleAsync(StopLaborCommand command, CancellationToken ct)
    {
        var sheet = await uow.Repository<LaborTimesheet>().GetByIdAsync(command.Request.TimesheetId, ct);
        if (sheet is null || sheet.ServiceOrderId != command.ServiceOrderId)
            return Error.NotFound("Labor.NotFound", "تسجيل الوقت غير موجود");
        if (sheet.EndedAt.HasValue)
            return Error.Validation("Labor.AlreadyClosed", "تم إغلاق تسجيل الوقت مسبقاً");

        sheet.EndedAt = DateTime.UtcNow;
        uow.Repository<LaborTimesheet>().Update(sheet);
        await uow.SaveChangesAsync(ct);

        return await new GetServiceOrderQueryHandler(uow, data, user).HandleAsync(new GetServiceOrderQuery(command.ServiceOrderId), ct);
    }
}

public sealed record SaveInspectionCommand(long VisitId, SaveInspectionRequest Request, long UserId)
    : ICommand<Result<InspectionDto>>;

internal sealed class SaveInspectionCommandHandler(IUnitOfWork uow, IWorkshopDataAccess data)
    : ICommandHandler<SaveInspectionCommand, Result<InspectionDto>>
{
    public async Task<Result<InspectionDto>> HandleAsync(SaveInspectionCommand command, CancellationToken ct)
    {
        if (await uow.Repository<Visit>().GetByIdAsync(command.VisitId, ct) is null)
            return Error.NotFound("Visit.NotFound", "الزيارة غير موجودة");

        var template = await data.GetInspectionTemplateAsync(command.Request.TemplateId, ct);
        if (template is null)
            return Error.NotFound("InspectionTemplate.NotFound", "قالب الفحص غير موجود");

        var inspection = new Inspection
        {
            VisitId = command.VisitId,
            ServiceOrderId = command.Request.ServiceOrderId,
            TemplateId = command.Request.TemplateId,
            InspectedBy = command.UserId,
            InspectedAt = DateTime.UtcNow,
            OverallNotes = command.Request.OverallNotes?.Trim(),
        };

        foreach (var r in command.Request.Results)
        {
            inspection.Results.Add(new InspectionResult
            {
                TemplateItemId = r.TemplateItemId,
                ResultStatus = (InspectionResultStatus)r.ResultStatus,
                Notes = r.Notes?.Trim(),
            });
        }

        await uow.Repository<Inspection>().AddAsync(inspection, ct);
        await uow.SaveChangesAsync(ct);

        return new InspectionDto(
            inspection.Id, inspection.VisitId, inspection.TemplateId, inspection.InspectedAt, inspection.OverallNotes,
            inspection.Results.Select(x => new InspectionResultDto(x.TemplateItemId, (byte)x.ResultStatus, x.Notes)).ToList());
    }
}

public sealed record UpsertWorkshopServiceCommand(int? Id, UpsertWorkshopServiceRequest Request)
    : ICommand<Result<WorkshopServiceDto>>;

internal sealed class UpsertWorkshopServiceCommandHandler(IWorkshopDataAccess data)
    : ICommandHandler<UpsertWorkshopServiceCommand, Result<WorkshopServiceDto>>
{
    public async Task<Result<WorkshopServiceDto>> HandleAsync(UpsertWorkshopServiceCommand command, CancellationToken ct)
    {
        var req = command.Request;
        if (string.IsNullOrWhiteSpace(req.Code) || string.IsNullOrWhiteSpace(req.Name))
            return Error.Validation("Service.Required", "الرمز والاسم مطلوبان");

        return await data.UpsertServiceAsync(command.Id, req, ct);
    }
}

public sealed record CreateInvoiceFromServiceOrderCommand(long ServiceOrderId, long UserId)
    : ICommand<Result<long>>;

internal sealed class CreateInvoiceFromServiceOrderCommandHandler(
    IUnitOfWork uow, IWorkshopDataAccess data, IPosDataAccess posData)
    : ICommandHandler<CreateInvoiceFromServiceOrderCommand, Result<long>>
{
    public async Task<Result<long>> HandleAsync(CreateInvoiceFromServiceOrderCommand command, CancellationToken ct)
    {
        var order = await uow.Repository<ServiceOrder>().Query()
            .Include(o => o.Visit)
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == command.ServiceOrderId, ct);
        if (order is null) return Error.NotFound("ServiceOrder.NotFound", "أمر الخدمة غير موجود");
        if (order.SalesInvoiceId.HasValue)
            return Error.Validation("ServiceOrder.AlreadyInvoiced", "تم إصدار فاتورة مسبقاً");
        if (order.Lines.Count == 0)
            return Error.Validation("ServiceOrder.NoLines", "أضف بنوداً قبل الفوترة");

        var lineCalcs = order.Lines.Select(l => (l.LineTotal - l.TaxAmount, l.TaxAmount)).ToList();
        var totals = PosCalculator.CalcInvoice(lineCalcs, order.DiscountAmount);

        var invoice = new SalesInvoice
        {
            BranchId = order.BranchId,
            InvoiceNumber = await posData.NextPosInvoiceNumberAsync(order.BranchId, ct),
            InvoiceType = InvoiceType.ServiceOrder,
            Status = InvoiceStatus.Draft,
            InvoiceDate = DateOnly.FromDateTime(DateTime.UtcNow),
            CustomerId = order.Visit.CustomerId,
            VehicleId = order.Visit.VehicleId,
            ServiceOrderId = order.Id,
            Subtotal = totals.Subtotal,
            TaxAmount = totals.TaxAmount,
            GrandTotal = totals.GrandTotal,
            DiscountAmount = order.DiscountAmount,
            PaidAmount = 0,
            PaymentStatus = InvoicePaymentStatus.Unpaid,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = command.UserId,
        };

        var lineNum = 1;
        foreach (var l in order.Lines.OrderBy(x => x.SortOrder))
        {
            invoice.Lines.Add(new SalesInvoiceLine
            {
                LineNumber = lineNum++,
                ProductId = l.ProductId,
                Description = l.Description,
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice,
                DiscountAmount = l.DiscountAmount,
                TaxRate = l.TaxRate,
                TaxAmount = l.TaxAmount,
                LineTotal = l.LineTotal,
            });
        }

        await uow.Repository<SalesInvoice>().AddAsync(invoice, ct);
        await uow.SaveChangesAsync(ct);

        var fromStatus = order.Status;
        order.SalesInvoiceId = invoice.Id;
        order.Status = ServiceOrderStatus.Invoiced;
        order.UpdatedAt = DateTime.UtcNow;
        order.UpdatedBy = command.UserId;
        await WorkshopCommandHelpers.AppendStatusHistoryAsync(
            uow, order, fromStatus, ServiceOrderStatus.Invoiced, command.UserId, "إصدار فاتورة", ct);
        uow.Repository<ServiceOrder>().Update(order);
        await uow.SaveChangesAsync(ct);

        return invoice.Id;
    }
}

internal static class WorkshopCommandHelpers
{
    public static async Task AppendStatusHistoryAsync(
        IUnitOfWork uow, ServiceOrder order, ServiceOrderStatus? from, ServiceOrderStatus to,
        long userId, string? notes, CancellationToken ct)
    {
        await uow.Repository<ServiceOrderStatusHistory>().AddAsync(new ServiceOrderStatusHistory
        {
            ServiceOrderId = order.Id,
            FromStatus = from,
            ToStatus = to,
            ChangedAt = DateTime.UtcNow,
            ChangedBy = userId,
            Notes = notes?.Trim(),
        }, ct);
    }
}
