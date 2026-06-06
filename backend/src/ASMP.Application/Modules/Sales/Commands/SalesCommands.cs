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
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Sales.Commands;

public sealed record CreateSalesReturnCommand(CreateSalesReturnRequest Request, long UserId)
    : ICommand<Result<CreateSalesReturnResultDto>>;

internal sealed class CreateSalesReturnCommandHandler(
    IUnitOfWork uow, IInventoryPostingService posting, ISalesDataAccess salesData, IAuditService audit)
    : ICommandHandler<CreateSalesReturnCommand, Result<CreateSalesReturnResultDto>>
{
    public async Task<Result<CreateSalesReturnResultDto>> HandleAsync(CreateSalesReturnCommand command, CancellationToken ct)
    {
        var req = command.Request;
        if (req.Lines.Count == 0)
            return Error.Validation("Return.NoLines", "أضف سطراً واحداً على الأقل");

        var invoice = await uow.Repository<SalesInvoice>().Query()
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == req.InvoiceId, ct);
        if (invoice is null) return Error.NotFound("Invoice.NotFound", "الفاتورة غير موجودة");
        if (invoice.Status is InvoiceStatus.Draft or InvoiceStatus.Void)
            return Error.Validation("Return.InvalidInvoice", "لا يمكن إرجاع فاتورة مسودة أو ملغاة");

        var returnedQty = await salesData.GetReturnedQuantitiesByLineAsync(invoice.Id, ct);
        var lineCalcs = new List<(decimal Subtotal, decimal TaxAmount)>();
        var returnLines = new List<SalesReturnLine>();

        foreach (var reqLine in req.Lines)
        {
            var orig = invoice.Lines.FirstOrDefault(l => l.Id == reqLine.OriginalLineId);
            if (orig is null)
                return Error.Validation("Return.InvalidLine", $"السطر {reqLine.OriginalLineId} غير موجود");

            returnedQty.TryGetValue(orig.Id, out var already);
            if (reqLine.Quantity <= 0)
                return Error.Validation("Return.InvalidQty", "الكمية يجب أن تكون أكبر من صفر");
            if (already + reqLine.Quantity > orig.Quantity)
                return Error.Validation("Return.ExcessQty",
                    $"الكمية المرتجعة تتجاوز المتاح لـ {orig.Description}");

            var ratio = reqLine.Quantity / orig.Quantity;
            var lineDiscount = orig.DiscountAmount * ratio;
            var calc = PosCalculator.CalcLine(reqLine.Quantity, orig.UnitPrice, lineDiscount, orig.TaxRate);
            lineCalcs.Add((calc.Subtotal, calc.TaxAmount));

            returnLines.Add(new SalesReturnLine
            {
                OriginalLineId = orig.Id,
                ProductId = orig.ProductId,
                Quantity = reqLine.Quantity,
                UnitPrice = orig.UnitPrice,
                TaxAmount = calc.TaxAmount,
                LineTotal = calc.LineTotal,
            });
        }

        var totals = PosCalculator.CalcInvoice(lineCalcs, 0);
        var salesReturn = new SalesReturn
        {
            BranchId = invoice.BranchId,
            ReturnNumber = await salesData.NextReturnNumberAsync(invoice.BranchId, ct),
            OriginalInvoiceId = invoice.Id,
            ReturnDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Reason = req.Reason?.Trim(),
            Subtotal = totals.Subtotal,
            TaxAmount = totals.TaxAmount,
            GrandTotal = totals.GrandTotal,
            Status = ReturnStatus.Posted,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = command.UserId,
            Lines = returnLines,
        };

        await uow.Repository<SalesReturn>().AddAsync(salesReturn, ct);
        await uow.SaveChangesAsync(ct);

        foreach (var line in salesReturn.Lines.Where(l => l.ProductId.HasValue))
        {
            var product = await uow.Repository<Product>().GetByIdAsync(line.ProductId!.Value, ct);
            if (product is null || !product.IsStockTracked) continue;

            var post = await posting.PostAsync(new InventoryPostRequest(
                invoice.BranchId, line.ProductId!.Value, InventoryTransactionType.CustomerReturn,
                line.Quantity, 0, "sales_return", salesReturn.Id, line.Id, req.Reason,
                $"return-{salesReturn.Id}-line-{line.Id}"), command.UserId, ct);
            if (post.IsFailure) return post.Error;
            line.InventoryLedgerId = post.Value!.LedgerId;
        }

        var totalReturned = await uow.Repository<SalesReturn>().QueryNoTracking()
            .Where(r => r.OriginalInvoiceId == invoice.Id && r.Status == ReturnStatus.Posted)
            .SumAsync(r => r.GrandTotal, ct);

        if (totalReturned >= invoice.GrandTotal - 0.01m)
            invoice.Status = InvoiceStatus.Returned;

        uow.Repository<SalesInvoice>().Update(invoice);
        await uow.SaveChangesAsync(ct);

        await audit.RecordAsync(invoice.BranchId, command.UserId, "sales", "sales_returns",
            salesReturn.Id, "Posted", null,
            new { salesReturn.ReturnNumber, salesReturn.GrandTotal, invoice.Id }, ct: ct);

        return new CreateSalesReturnResultDto(salesReturn.Id, salesReturn.ReturnNumber, salesReturn.GrandTotal);
    }
}

public sealed record RecordInvoicePaymentCommand(long InvoiceId, RecordInvoicePaymentRequest Request, long UserId)
    : ICommand<Result<SalesInvoiceDetailDto>>;

internal sealed class RecordInvoicePaymentCommandHandler(
    IUnitOfWork uow, IPosDataAccess posData, ISalesDataAccess salesData,
    IJournalPostingService journal, IAuditService audit)
    : ICommandHandler<RecordInvoicePaymentCommand, Result<SalesInvoiceDetailDto>>
{
    public async Task<Result<SalesInvoiceDetailDto>> HandleAsync(RecordInvoicePaymentCommand command, CancellationToken ct)
    {
        var invoice = await uow.Repository<SalesInvoice>().GetByIdAsync(command.InvoiceId, ct);
        if (invoice is null) return Error.NotFound("Invoice.NotFound", "الفاتورة غير موجودة");
        if (invoice.Status is InvoiceStatus.Draft or InvoiceStatus.Void or InvoiceStatus.Returned)
            return Error.Validation("Payment.InvalidInvoice", "لا يمكن تسجيل دفع على هذه الفاتورة");

        var balance = invoice.GrandTotal - invoice.PaidAmount;
        if (command.Request.Amount <= 0)
            return Error.Validation("Payment.InvalidAmount", "المبلغ يجب أن يكون أكبر من صفر");
        if (command.Request.Amount > balance + 0.01m)
            return Error.Validation("Payment.Overpay", "المبلغ أكبر من الرصيد المستحق");

        var methods = (await posData.ListPaymentMethodsAsync(ct)).ToDictionary(m => m.Id);
        if (!methods.TryGetValue(command.Request.PaymentMethodId, out var method))
            return Error.Validation("Payment.InvalidMethod", "طريقة الدفع غير صالحة");

        var settlementKind = (PaymentSettlementKind)method.SettlementKind;
        if (settlementKind == PaymentSettlementKind.OnAccount)
            return Error.Validation("Payment.OnAccountNotAllowed", "لا يمكن تسجيل دفعة «آجل» — المتبقي يُسجل تلقائياً على الفاتورة");
        if (settlementKind == PaymentSettlementKind.BnplPlatform)
            return Error.Validation("Payment.BnplNotAllowed", "لا يمكن تسجيل دفعة تابي/تمارا يدوياً — تُسجَّل من نقطة البيع فقط");

        if (method.RequiresReference && string.IsNullOrWhiteSpace(command.Request.ReferenceNumber))
            return Error.Validation("Payment.ReferenceRequired", "مرجع الدفع مطلوب");

        var payment = new Payment
        {
            BranchId = invoice.BranchId,
            PaymentNumber = await posData.NextPaymentNumberAsync(invoice.BranchId, ct),
            PaymentType = PaymentType.CustomerReceipt,
            PaymentMethodId = command.Request.PaymentMethodId,
            PaymentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Amount = command.Request.Amount,
            ReferenceNumber = command.Request.ReferenceNumber?.Trim(),
            CustomerId = invoice.CustomerId,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = command.UserId,
            Allocations =
            [
                new PaymentAllocation
                {
                    DocumentType = "sales_invoice",
                    DocumentId = invoice.Id,
                    AllocatedAmount = command.Request.Amount,
                    CreatedAt = DateTime.UtcNow,
                },
            ],
        };

        await uow.Repository<Payment>().AddAsync(payment, ct);

        invoice.PaidAmount += command.Request.Amount;
        invoice.PaymentStatus = invoice.PaidAmount >= invoice.GrandTotal - 0.01m
            ? InvoicePaymentStatus.Paid
            : InvoicePaymentStatus.Partial;
        if (invoice.Status == InvoiceStatus.Posted && invoice.PaymentStatus != InvoicePaymentStatus.Unpaid)
            invoice.Status = invoice.PaymentStatus == InvoicePaymentStatus.Paid
                ? InvoiceStatus.Paid
                : InvoiceStatus.PartiallyPaid;

        uow.Repository<SalesInvoice>().Update(invoice);
        await uow.SaveChangesAsync(ct);

        var je = await journal.PostCustomerPaymentAsync(
            invoice.BranchId, payment.Id, payment.PaymentDate,
            payment.Amount, invoice.CustomerId, settlementKind, command.UserId, ct);
        if (je.IsSuccess)
        {
            payment.JournalEntryId = je.Value;
            uow.Repository<Payment>().Update(payment);
            await uow.SaveChangesAsync(ct);
        }

        await audit.RecordAsync(invoice.BranchId, command.UserId, "sales", "sales_invoices",
            invoice.Id, "PaymentRecorded", null,
            new { payment.PaymentNumber, command.Request.Amount }, ct: ct);

        return await new GetSalesInvoiceQueryHandler(uow, salesData).HandleAsync(
            new GetSalesInvoiceQuery(invoice.Id), ct);
    }
}

public sealed record VoidSalesInvoiceCommand(long InvoiceId, string? Reason, long UserId) : ICommand<Result>;

internal sealed class VoidSalesInvoiceCommandHandler(IUnitOfWork uow, IAuditService audit)
    : ICommandHandler<VoidSalesInvoiceCommand, Result>
{
    public async Task<Result> HandleAsync(VoidSalesInvoiceCommand command, CancellationToken ct)
    {
        var invoice = await uow.Repository<SalesInvoice>().GetByIdAsync(command.InvoiceId, ct);
        if (invoice is null) return Error.NotFound("Invoice.NotFound", "الفاتورة غير موجودة");
        if (invoice.Status is InvoiceStatus.Void)
            return Error.Validation("Invoice.AlreadyVoid", "الفاتورة ملغاة مسبقاً");
        if (invoice.Status is InvoiceStatus.Draft)
            return Error.Validation("Invoice.Draft", "لا يمكن إلغاء مسودة — احذفها بدلاً من ذلك");

        invoice.Status = InvoiceStatus.Void;
        invoice.UpdatedBy = command.UserId;
        uow.Repository<SalesInvoice>().Update(invoice);
        await uow.SaveChangesAsync(ct);

        await audit.RecordAsync(invoice.BranchId, command.UserId, "sales", "sales_invoices",
            invoice.Id, "Voided", null, new { command.Reason }, ct: ct);
        return Result.Success();
    }
}

public sealed record SettleBnplSettlementCommand(long SettlementId, SettleBnplSettlementRequest Request, long UserId)
    : ICommand<Result<BnplSettlementListItemDto>>;

internal sealed class SettleBnplSettlementCommandHandler(
    IUnitOfWork uow, IJournalPostingService journal, IAuditService audit)
    : ICommandHandler<SettleBnplSettlementCommand, Result<BnplSettlementListItemDto>>
{
    public async Task<Result<BnplSettlementListItemDto>> HandleAsync(SettleBnplSettlementCommand command, CancellationToken ct)
    {
        var settlement = await uow.Repository<BnplSettlement>().Query()
            .Include(s => s.PaymentMethod)
            .Include(s => s.SalesInvoice)
            .FirstOrDefaultAsync(s => s.Id == command.SettlementId, ct);
        if (settlement is null)
            return Error.NotFound("BnplSettlement.NotFound", "تسوية تابي/تمارا غير موجودة");
        if (settlement.Status != BnplSettlementStatus.Pending)
            return Error.Validation("BnplSettlement.NotPending", "التسوية مُسجَّلة مسبقاً أو ملغاة");

        var settledDate = command.Request.SettledDate ?? AppDates.Today;
        settlement.Status = BnplSettlementStatus.Settled;
        settlement.SettledDate = settledDate;
        settlement.BankReference = command.Request.BankReference?.Trim();
        settlement.SettledAt = DateTime.UtcNow;
        settlement.SettledBy = command.UserId;

        var je = await journal.PostBnplSettlementPayoutAsync(
            settlement.BranchId, settlement.Id, settledDate, settlement.Amount, command.UserId, ct);
        if (je.IsFailure) return je.Error;
        settlement.SettlementJournalEntryId = je.Value;

        uow.Repository<BnplSettlement>().Update(settlement);
        await uow.SaveChangesAsync(ct);

        string? customerName = null;
        if (settlement.CustomerId.HasValue)
            customerName = await uow.Repository<Customer>().QueryNoTracking()
                .Where(c => c.Id == settlement.CustomerId)
                .Select(c => c.DisplayName)
                .FirstOrDefaultAsync(ct);

        await audit.RecordAsync(settlement.BranchId, command.UserId, "sales", "bnpl_settlements",
            settlement.Id, "Settled", null,
            new { settlement.SettlementNumber, settlement.Amount, settledDate }, ct: ct);

        return new BnplSettlementListItemDto(
            settlement.Id,
            settlement.SettlementNumber,
            (byte)settlement.Status,
            settlement.PaymentMethodId,
            settlement.PaymentMethod.Name,
            settlement.PaymentMethod.NameAr,
            settlement.PlatformReference,
            settlement.Amount,
            settlement.ExpectedSettlementDate,
            settlement.SettledDate,
            settlement.SalesInvoiceId,
            settlement.SalesInvoice.InvoiceNumber,
            customerName,
            settlement.CreatedAt);
    }
}
