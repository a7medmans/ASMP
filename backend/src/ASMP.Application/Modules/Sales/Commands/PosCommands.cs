using ASMP.Application.Abstractions.Accounting;
using ASMP.Application.Abstractions.Audit;
using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Inventory;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Sales.Dtos;
using ASMP.Application.Modules.Sales.Queries;
using ASMP.Application.Modules.Sales.Services;
using ASMP.Domain.Common;
using ASMP.Domain.Customers;
using ASMP.Domain.Inventory;
using ASMP.Domain.Products;
using ASMP.Domain.Sales;
using ASMP.Domain.Vehicles;
using ASMP.Domain.Workshop;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Sales.Commands;

public sealed record PosCheckoutCommand(PosCheckoutRequest Request, long? BranchId, long UserId)
    : ICommand<Result<PosCheckoutResultDto>>;

internal sealed class PosCheckoutCommandHandler(
    IUnitOfWork uow, IInventoryPostingService posting, IJournalPostingService journal,
    IInventoryDataAccess inventoryData, IPosDataAccess posData, IWorkshopDataAccess workshopData,
    IAccountingDataAccess accountingData,
    IAuditService audit, ICurrentUser user)
    : ICommandHandler<PosCheckoutCommand, Result<PosCheckoutResultDto>>
{
    public Task<Result<PosCheckoutResultDto>> HandleAsync(PosCheckoutCommand command, CancellationToken ct) =>
        uow.ExecuteInTransactionAsync(token => HandleCoreAsync(command, token), ct);

    private async Task<Result<PosCheckoutResultDto>> HandleCoreAsync(PosCheckoutCommand command, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, command.BranchId);
        if (branch.IsFailure) return branch.Error;

        var req = command.Request;
        if (req.Lines.Count == 0)
            return Error.Validation("Pos.NoLines", "أضف منتجاً أو خدمة واحدة على الأقل");

        if (req.SaleMode == PosSaleMode.Workshop)
        {
            if (!req.CustomerId.HasValue || !req.VehicleId.HasValue)
                return Error.Validation("Pos.WorkshopContextRequired", "عمل مركز الخدمة يتطلب اختيار العميل والمركبة");
            if (req.HoldId.HasValue)
                return Error.Validation("Pos.WorkshopHold", "لا يمكن إتمام عمل مركز الخدمة من فاتورة معلّقة");
        }

        SalesInvoice? invoice = null;
        long? linkedServiceOrderId = null;
        long? linkedVisitId = null;
        ServiceOrder? workshopOrder = null;

        if (req.HoldId.HasValue)
        {
            invoice = await uow.Repository<SalesInvoice>().Query()
                .Include(i => i.Lines)
                .FirstOrDefaultAsync(i => i.Id == req.HoldId.Value &&
                    i.Status == InvoiceStatus.Draft && i.InvoiceType == InvoiceType.Pos, ct);
            if (invoice is null)
                return Error.NotFound("Pos.HoldNotFound", "الفاتورة المعلّقة غير موجودة");
            foreach (var oldLine in invoice.Lines.ToList())
                uow.Repository<SalesInvoiceLine>().Remove(oldLine);
            invoice.Lines.Clear();
        }

        if (req.SaleMode == PosSaleMode.Workshop)
        {
            var orderResult = await PosWorkshopIntake.EnsureOrderWithCartLinesAsync(
                uow, workshopData, inventoryData, branch.Value,
                req.CustomerId!.Value, req.VehicleId!.Value,
                req.HeaderDiscount, req.Notes, req.Lines, command.UserId, ct);
            if (orderResult.IsFailure) return orderResult.Error;

            workshopOrder = orderResult.Value!;
            linkedServiceOrderId = workshopOrder.Id;
            linkedVisitId = workshopOrder.VisitId;

            var invoiceResult = await BuildInvoiceFromServiceOrderAsync(workshopOrder, branch.Value, command.UserId, ct);
            if (invoiceResult.IsFailure) return invoiceResult.Error;
            invoice = invoiceResult.Value!;
        }
        else
        {
            var build = await BuildInvoiceAsync(branch.Value, req.CustomerId, req.VehicleId,
                req.HeaderDiscount, req.Notes, req.Lines, invoice, command.UserId, ct);
            if (build.IsFailure) return build.Error;
            invoice = build.Value!;
        }

        var payPlan = await PlanPaymentsAsync(
            invoice, branch.Value, req.Payments, req.CustomerId, ct);
        if (payPlan.IsFailure) return payPlan.Error;

        var planned = payPlan.Value!;
        invoice!.PaidAmount = planned.ImmediatePaid;
        invoice.PaymentStatus = planned.PaymentStatus;
        invoice.Status = planned.InvoiceStatus;
        invoice.PostedAt = DateTime.UtcNow;
        if (planned.OnAccountAmount > 0.01m)
            invoice.DueDate = AppDates.Today.AddDays(PaymentMethodSettlement.DefaultCreditTermsDays);
        if (planned.CustomerId.HasValue)
            invoice.CustomerId = planned.CustomerId;

        if (workshopOrder is not null)
        {
            var fromStatus = workshopOrder.Status;
            workshopOrder.SalesInvoiceId = invoice.Id;
            workshopOrder.Status = ServiceOrderStatus.Invoiced;
            workshopOrder.UpdatedAt = DateTime.UtcNow;
            workshopOrder.UpdatedBy = command.UserId;
            await uow.Repository<ServiceOrderStatusHistory>().AddAsync(new ServiceOrderStatusHistory
            {
                ServiceOrderId = workshopOrder.Id,
                FromStatus = fromStatus,
                ToStatus = ServiceOrderStatus.Invoiced,
                ChangedAt = DateTime.UtcNow,
                ChangedBy = command.UserId,
                Notes = "فوترة من نقطة البيع",
            }, ct);
            uow.Repository<ServiceOrder>().Update(workshopOrder);
        }

        if (req.HoldId.HasValue)
            uow.Repository<SalesInvoice>().Update(invoice);
        else if (req.SaleMode != PosSaleMode.Workshop)
            await uow.Repository<SalesInvoice>().AddAsync(invoice, ct);
        else
            uow.Repository<SalesInvoice>().Update(invoice);

        await uow.SaveChangesAsync(ct);

        var payResult = await PersistPlannedPaymentsAsync(invoice, branch.Value, planned, command.UserId, ct);
        if (payResult.IsFailure) return payResult.Error;

        var applied = payResult.Value!;

        foreach (var line in invoice.Lines.Where(l => l.ProductId.HasValue))
        {
            var product = await uow.Repository<Product>().GetByIdAsync(line.ProductId!.Value, ct);
            if (product is null || !product.IsStockTracked) continue;

            var post = await posting.PostAsync(new InventoryPostRequest(
                branch.Value, line.ProductId!.Value, InventoryTransactionType.SaleIssue,
                -line.Quantity, 0, "sales_invoice", invoice.Id, line.Id, null,
                $"pos-{invoice.Id}-line-{line.Id}"), command.UserId, ct);
            if (post.IsFailure) return post.Error;
            line.InventoryLedgerId = post.Value!.LedgerId;
            line.CostAmount = post.Value.WacAfter * line.Quantity;
        }

        await uow.SaveChangesAsync(ct);

        foreach (var draft in applied.BnplSettlements)
        {
            var settlement = new BnplSettlement
            {
                BranchId = branch.Value,
                SettlementNumber = await posData.NextBnplSettlementNumberAsync(branch.Value, ct),
                PaymentId = draft.Payment.Id,
                PaymentMethodId = draft.PaymentMethodId,
                SalesInvoiceId = invoice.Id,
                CustomerId = invoice.CustomerId,
                PlatformReference = draft.PlatformReference,
                Amount = draft.Payment.Amount,
                ExpectedSettlementDate = AppDates.Today.AddDays(
                    PaymentMethodSettlement.BnplSettlementDays(draft.MethodCode)),
                CreatedAt = DateTime.UtcNow,
                CreatedBy = command.UserId,
            };
            await uow.Repository<BnplSettlement>().AddAsync(settlement, ct);
        }

        var cogs = invoice.Lines.Sum(l => l.CostAmount ?? 0);
        var je = await journal.PostSalesInvoiceAsync(
            branch.Value, invoice.Id, invoice.InvoiceDate,
            invoice.Subtotal, invoice.TaxAmount, cogs, invoice.CustomerId, command.UserId, ct);
        if (je.IsFailure) return je.Error;
        invoice.JournalEntryId = je.Value;

        foreach (var (payment, settlementKind) in applied.PostedPayments)
        {
            var payJe = await journal.PostCustomerPaymentAsync(
                branch.Value, payment.Id, payment.PaymentDate, payment.Amount,
                invoice.CustomerId, settlementKind, command.UserId, ct);
            if (payJe.IsSuccess)
            {
                payment.JournalEntryId = payJe.Value;
                uow.Repository<Payment>().Update(payment);
            }
        }

        var bnplSettlements = await uow.Repository<BnplSettlement>().Query()
            .Where(s => s.SalesInvoiceId == invoice.Id && s.Status == BnplSettlementStatus.Pending)
            .ToListAsync(ct);
        foreach (var settlement in bnplSettlements)
        {
            var payment = applied.PostedPayments.Select(p => p.Payment)
                .FirstOrDefault(p => p.Id == settlement.PaymentId);
            settlement.CheckoutJournalEntryId = payment?.JournalEntryId;
            uow.Repository<BnplSettlement>().Update(settlement);
        }

        uow.Repository<SalesInvoice>().Update(invoice);
        await uow.SaveChangesAsync(ct);

        await audit.RecordAsync(branch.Value, command.UserId, "sales", "sales_invoices",
            invoice.Id, "Posted", null,
            new
            {
                invoice.InvoiceNumber,
                invoice.GrandTotal,
                invoice.PaidAmount,
                applied.OnAccountAmount,
                LineCount = invoice.Lines.Count,
            }, ct: ct);

        var balanceDue = Math.Max(0, invoice.GrandTotal - invoice.PaidAmount);
        return new PosCheckoutResultDto(
            invoice.Id, invoice.PublicId, invoice.InvoiceNumber,
            invoice.GrandTotal, invoice.PaidAmount, balanceDue, (byte)invoice.PaymentStatus,
            linkedServiceOrderId, linkedVisitId);
    }

    private async Task<Result<SalesInvoice>> BuildInvoiceFromServiceOrderAsync(
        ServiceOrder order,
        long branchId,
        long userId,
        CancellationToken ct)
    {
        var lineCalcs = order.Lines.Select(l => (l.LineTotal - l.TaxAmount, l.TaxAmount)).ToList();
        var totals = PosCalculator.CalcInvoice(lineCalcs, order.DiscountAmount);

        var invoice = new SalesInvoice
        {
            BranchId = branchId,
            InvoiceNumber = await posData.NextPosInvoiceNumberAsync(branchId, ct),
            InvoiceType = InvoiceType.ServiceOrder,
            Status = InvoiceStatus.Draft,
            InvoiceDate = AppDates.Today,
            CustomerId = order.Visit.CustomerId,
            VehicleId = order.Visit.VehicleId,
            ServiceOrderId = order.Id,
            Subtotal = totals.Subtotal,
            TaxAmount = totals.TaxAmount,
            GrandTotal = totals.GrandTotal,
            DiscountAmount = order.DiscountAmount,
            PaidAmount = 0,
            PaymentStatus = InvoicePaymentStatus.Unpaid,
            Notes = order.Notes,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId,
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
        return invoice;
    }

    private async Task<Result<SalesInvoice>> BuildInvoiceAsync(
        long branchId, long? customerId, long? vehicleId,
        decimal headerDiscount, string? notes, IReadOnlyList<PosLineRequest> lines,
        SalesInvoice? existing, long userId, CancellationToken ct)
    {
        var productIds = lines.Where(l => l.ProductId.HasValue).Select(l => l.ProductId!.Value).Distinct().ToList();
        var products = productIds.Count == 0
            ? new Dictionary<long, Product>()
            : await uow.Repository<Product>().QueryNoTracking()
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, ct);

        if (customerId.HasValue && await uow.Repository<Customer>().GetByIdAsync(customerId.Value, ct) is null)
            return Error.NotFound("Customer.NotFound", "العميل غير موجود");

        if (vehicleId.HasValue && await uow.Repository<Vehicle>().GetByIdAsync(vehicleId.Value, ct) is null)
            return Error.NotFound("Vehicle.NotFound", "المركبة غير موجودة");

        if (productIds.Count > 0)
        {
            var stock = await inventoryData.GetStockQuantitiesAsync(branchId, productIds, ct);
            foreach (var line in lines.Where(l => l.ProductId.HasValue))
            {
                if (!products.TryGetValue(line.ProductId!.Value, out var p) || !p.IsStockTracked) continue;
                stock.TryGetValue(line.ProductId.Value, out var qty);
                if (qty < line.Quantity)
                    return Error.Validation("Pos.InsufficientStock",
                        $"الكمية غير كافية لـ {p.Name}. المتاح: {qty:N2}");
            }
        }

        var invoice = existing ?? new SalesInvoice
        {
            BranchId = branchId,
            InvoiceNumber = await posData.NextPosInvoiceNumberAsync(branchId, ct),
            InvoiceType = InvoiceType.Pos,
            Status = InvoiceStatus.Draft,
            InvoiceDate = AppDates.Today,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId,
        };

        invoice.CustomerId = customerId;
        invoice.VehicleId = vehicleId;
        invoice.DiscountAmount = headerDiscount;
        invoice.Notes = notes;

        var lineCalcs = new List<(decimal Subtotal, decimal TaxAmount)>();
        var lineNum = 1;
        foreach (var reqLine in lines)
        {
            var taxRate = reqLine.TaxRate ?? 15m;
            if (reqLine.ProductId.HasValue && products.TryGetValue(reqLine.ProductId.Value, out var p))
                taxRate = p.TaxRate;

            var calc = PosCalculator.CalcLine(reqLine.Quantity, reqLine.UnitPrice, reqLine.DiscountAmount, taxRate);
            lineCalcs.Add((calc.Subtotal, calc.TaxAmount));

            invoice.Lines.Add(new SalesInvoiceLine
            {
                LineNumber = lineNum++,
                ProductId = reqLine.ProductId,
                Description = reqLine.Description.Trim(),
                Quantity = reqLine.Quantity,
                UnitPrice = reqLine.UnitPrice,
                DiscountAmount = reqLine.DiscountAmount,
                TaxRate = taxRate,
                TaxAmount = calc.TaxAmount,
                LineTotal = calc.LineTotal,
            });
        }

        var totals = PosCalculator.CalcInvoice(lineCalcs, headerDiscount);
        invoice.Subtotal = totals.Subtotal;
        invoice.TaxAmount = totals.TaxAmount;
        invoice.GrandTotal = totals.GrandTotal;
        invoice.PaidAmount = 0;
        invoice.PaymentStatus = InvoicePaymentStatus.Unpaid;

        return invoice;
    }

    private sealed record PlannedPayment(
        byte PaymentMethodId,
        string MethodCode,
        decimal Amount,
        string? ReferenceNumber,
        PaymentSettlementKind SettlementKind);

    private sealed record PaymentApplicationPlan(
        decimal ImmediatePaid,
        decimal OnAccountAmount,
        InvoicePaymentStatus PaymentStatus,
        InvoiceStatus InvoiceStatus,
        long? CustomerId,
        IReadOnlyList<PlannedPayment> RecordedPayments);

    private sealed record BnplSettlementDraft(
        Payment Payment, byte PaymentMethodId, string MethodCode, string PlatformReference);

    private sealed record PaymentApplicationResult(
        decimal ImmediatePaid,
        decimal OnAccountAmount,
        InvoicePaymentStatus PaymentStatus,
        InvoiceStatus InvoiceStatus,
        IReadOnlyList<(Payment Payment, PaymentSettlementKind Kind)> PostedPayments,
        IReadOnlyList<BnplSettlementDraft> BnplSettlements);

    private async Task<Result<PaymentApplicationPlan>> PlanPaymentsAsync(
        SalesInvoice invoice, long branchId, IReadOnlyList<PosPaymentInput> payments,
        long? requestCustomerId, CancellationToken ct)
    {
        if (payments.Count == 0)
            return Error.Validation("Pos.NoPayments", "أضف طريقة دفع واحدة على الأقل");

        var methods = (await posData.ListPaymentMethodsAsync(ct)).ToDictionary(m => m.Id);
        decimal immediatePaid = 0;
        decimal onAccountAmount = 0;
        var recordedPayments = new List<PlannedPayment>();
        long? customerId = invoice.CustomerId ?? requestCustomerId;

        foreach (var p in payments)
        {
            if (p.Amount <= 0)
                return Error.Validation("Pos.InvalidPayment", "مبلغ الدفع يجب أن يكون أكبر من صفر");
            if (!methods.TryGetValue(p.PaymentMethodId, out var method))
                return Error.Validation("Pos.InvalidMethod", "طريقة الدفع غير صالحة");

            var settlementKind = (PaymentSettlementKind)method.SettlementKind;
            var planned = new PlannedPayment(
                p.PaymentMethodId,
                method.Code,
                p.Amount,
                p.ReferenceNumber?.Trim(),
                settlementKind);

            if (settlementKind == PaymentSettlementKind.OnAccount)
            {
                onAccountAmount += p.Amount;
                continue;
            }

            if (settlementKind == PaymentSettlementKind.BnplPlatform)
            {
                if (!customerId.HasValue)
                    return Error.Validation("Bnpl.CustomerRequired", "يجب اختيار عميل للبيع عبر تابي/تمارا");
                if (string.IsNullOrWhiteSpace(p.ReferenceNumber))
                    return Error.Validation("Bnpl.ReferenceRequired", $"رقم طلب {method.NameAr ?? method.Name} مطلوب");
            }
            else if (method.RequiresReference && string.IsNullOrWhiteSpace(p.ReferenceNumber))
            {
                return Error.Validation("Pos.ReferenceRequired", $"مرجع الدفع مطلوب لـ {method.NameAr ?? method.Name}");
            }

            recordedPayments.Add(planned);
            immediatePaid += p.Amount;
        }

        if (immediatePaid + onAccountAmount + 0.01m < invoice.GrandTotal)
            return Error.Validation("Pos.Underpaid", "المبلغ المدفوع أقل من الإجمالي");

        if (onAccountAmount > 0.01m)
        {
            if (!customerId.HasValue)
                return Error.Validation("Credit.CustomerRequired", "يجب اختيار عميل للبيع على الآجل");

            var customer = await uow.Repository<Customer>().GetByIdAsync(customerId.Value, ct);
            if (customer is null)
                return Error.NotFound("Customer.NotFound", "العميل غير موجود");

            if (customer.CreditLimit <= 0)
                return Error.Validation("Credit.NoLimit", "العميل ليس لديه حد ائتماني — حدّث بيانات العميل أولاً");

            var glBalance = await accountingData.GetCustomerBalanceAsync(customerId.Value, branchId, ct);
            if (glBalance + onAccountAmount > customer.CreditLimit + 0.01m)
            {
                var available = Math.Max(0, customer.CreditLimit - glBalance);
                return Error.Validation("Credit.LimitExceeded",
                    $"تجاوز الحد الائتماني. المتاح: {available:N2} ر.س — المطلوب على الآجل: {onAccountAmount:N2} ر.س");
            }
        }

        var paidOnInvoice = Math.Min(immediatePaid, invoice.GrandTotal);
        var paymentStatus = ResolvePaymentStatus(paidOnInvoice, onAccountAmount, invoice.GrandTotal);
        var invoiceStatus = paymentStatus switch
        {
            InvoicePaymentStatus.Paid => InvoiceStatus.Paid,
            InvoicePaymentStatus.Partial => InvoiceStatus.PartiallyPaid,
            _ => InvoiceStatus.Posted,
        };

        return new PaymentApplicationPlan(
            paidOnInvoice,
            onAccountAmount,
            paymentStatus,
            invoiceStatus,
            customerId,
            recordedPayments);
    }

    private static InvoicePaymentStatus ResolvePaymentStatus(
        decimal immediatePaid, decimal onAccountAmount, decimal grandTotal)
    {
        if (immediatePaid + 0.01m >= grandTotal)
            return InvoicePaymentStatus.Paid;
        if (immediatePaid > 0.01m)
            return InvoicePaymentStatus.Partial;
        if (onAccountAmount > 0.01m)
            return InvoicePaymentStatus.Unpaid;
        return InvoicePaymentStatus.Unpaid;
    }

    private async Task<Result<PaymentApplicationResult>> PersistPlannedPaymentsAsync(
        SalesInvoice invoice, long branchId, PaymentApplicationPlan plan, long userId, CancellationToken ct)
    {
        var postedPayments = new List<(Payment, PaymentSettlementKind)>();
        var bnplSettlements = new List<BnplSettlementDraft>();

        foreach (var p in plan.RecordedPayments)
        {
            var payment = new Payment
            {
                BranchId = branchId,
                PaymentNumber = await posData.NextPaymentNumberAsync(branchId, ct),
                PaymentType = PaymentType.CustomerReceipt,
                PaymentMethodId = p.PaymentMethodId,
                PaymentDate = AppDates.Today,
                Amount = p.Amount,
                ReferenceNumber = p.ReferenceNumber,
                CustomerId = plan.CustomerId,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = userId,
                Allocations =
                [
                    new PaymentAllocation
                    {
                        DocumentType = "sales_invoice",
                        DocumentId = invoice.Id,
                        AllocatedAmount = p.Amount,
                        CreatedAt = DateTime.UtcNow,
                    }
                ],
            };
            await uow.Repository<Payment>().AddAsync(payment, ct);
            postedPayments.Add((payment, p.SettlementKind));

            if (p.SettlementKind == PaymentSettlementKind.BnplPlatform)
            {
                bnplSettlements.Add(new BnplSettlementDraft(
                    payment, p.PaymentMethodId, p.MethodCode, p.ReferenceNumber!));
            }
        }

        return new PaymentApplicationResult(
            plan.ImmediatePaid,
            plan.OnAccountAmount,
            plan.PaymentStatus,
            plan.InvoiceStatus,
            postedPayments,
            bnplSettlements);
    }
}

public sealed record SavePosHoldCommand(PosHoldRequest Request, long? BranchId, long UserId)
    : ICommand<Result<PosHoldDetailDto>>;

internal sealed class SavePosHoldCommandHandler(
    IUnitOfWork uow, IPosDataAccess posData, ICurrentUser user)
    : ICommandHandler<SavePosHoldCommand, Result<PosHoldDetailDto>>
{
    public async Task<Result<PosHoldDetailDto>> HandleAsync(SavePosHoldCommand command, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, command.BranchId);
        if (branch.IsFailure) return branch.Error;
        if (command.Request.Lines.Count == 0)
            return Error.Validation("Pos.NoLines", "أضف سطراً واحداً على الأقل");

        SalesInvoice invoice;
        if (command.Request.HoldId.HasValue)
        {
            var existing = await uow.Repository<SalesInvoice>().Query()
                .Include(i => i.Lines)
                .FirstOrDefaultAsync(i => i.Id == command.Request.HoldId.Value &&
                    i.Status == InvoiceStatus.Draft && i.InvoiceType == InvoiceType.Pos, ct);
            if (existing is null) return Error.NotFound("Pos.HoldNotFound", "الفاتورة المعلّقة غير موجودة");
            foreach (var oldLine in existing.Lines.ToList())
                uow.Repository<SalesInvoiceLine>().Remove(oldLine);
            invoice = existing;
            invoice.Lines.Clear();
        }
        else
        {
            invoice = new SalesInvoice
            {
                BranchId = branch.Value,
                InvoiceNumber = await posData.NextPosInvoiceNumberAsync(branch.Value, ct),
                InvoiceType = InvoiceType.Pos,
                Status = InvoiceStatus.Draft,
                InvoiceDate = AppDates.Today,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = command.UserId,
            };
            await uow.Repository<SalesInvoice>().AddAsync(invoice, ct);
        }

        var label = command.Request.Label?.Trim();
        invoice.CustomerId = command.Request.CustomerId;
        invoice.VehicleId = command.Request.VehicleId;
        invoice.DiscountAmount = command.Request.HeaderDiscount;
        invoice.Notes = string.IsNullOrEmpty(label)
            ? command.Request.Notes
            : $"HOLD:{label}|{command.Request.Notes ?? ""}".TrimEnd('|');

        var lineCalcs = new List<(decimal Subtotal, decimal TaxAmount)>();
        var n = 1;
        foreach (var line in command.Request.Lines)
        {
            var taxRate = line.TaxRate ?? 15m;
            var calc = PosCalculator.CalcLine(line.Quantity, line.UnitPrice, line.DiscountAmount, taxRate);
            lineCalcs.Add((calc.Subtotal, calc.TaxAmount));
            invoice.Lines.Add(new SalesInvoiceLine
            {
                InvoiceId = invoice.Id,
                LineNumber = n++,
                ProductId = line.ProductId,
                Description = line.Description.Trim(),
                Quantity = line.Quantity,
                UnitPrice = line.UnitPrice,
                DiscountAmount = line.DiscountAmount,
                TaxRate = taxRate,
                TaxAmount = calc.TaxAmount,
                LineTotal = calc.LineTotal,
            });
        }

        var totals = PosCalculator.CalcInvoice(lineCalcs, command.Request.HeaderDiscount);
        invoice.Subtotal = totals.Subtotal;
        invoice.TaxAmount = totals.TaxAmount;
        invoice.GrandTotal = totals.GrandTotal;

        if (command.Request.HoldId.HasValue)
            uow.Repository<SalesInvoice>().Update(invoice);

        await uow.SaveChangesAsync(ct);
        return await new GetPosHoldQueryHandler(uow).HandleAsync(new GetPosHoldQuery(invoice.Id), ct);
    }
}

public sealed record DeletePosHoldCommand(long HoldId) : ICommand<Result>;

internal sealed class DeletePosHoldCommandHandler(IUnitOfWork uow)
    : ICommandHandler<DeletePosHoldCommand, Result>
{
    public async Task<Result> HandleAsync(DeletePosHoldCommand command, CancellationToken ct)
    {
        var invoice = await uow.Repository<SalesInvoice>().Query()
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == command.HoldId &&
                i.Status == InvoiceStatus.Draft && i.InvoiceType == InvoiceType.Pos, ct);
        if (invoice is null) return Error.NotFound("Pos.HoldNotFound", "الفاتورة المعلّقة غير موجودة");

        foreach (var line in invoice.Lines.ToList())
            uow.Repository<SalesInvoiceLine>().Remove(line);
        uow.Repository<SalesInvoice>().Remove(invoice);
        await uow.SaveChangesAsync(ct);
        return Result.Success();
    }
}
