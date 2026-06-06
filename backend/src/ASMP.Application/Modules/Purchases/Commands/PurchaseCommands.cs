using ASMP.Application.Abstractions.Accounting;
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
using ASMP.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Purchases.Commands;

public sealed record CreateSupplierCommand(CreateSupplierRequest Request, long UserId) : ICommand<Result<SupplierDetailDto>>;

internal sealed class CreateSupplierCommandHandler(IUnitOfWork uow, IPurchasesDataAccess data, ICurrentUser user)
    : ICommandHandler<CreateSupplierCommand, Result<SupplierDetailDto>>
{
    public async Task<Result<SupplierDetailDto>> HandleAsync(CreateSupplierCommand command, CancellationToken ct)
    {
        var req = command.Request;
        if (string.IsNullOrWhiteSpace(req.Code))
            return Error.Validation("Supplier.Required", "رمز المورد مطلوب");
        if (!SupplierDisplay.TryNormalizeNames(req.Name, req.NameAr, out var name, out var nameAr))
            return Error.Validation("Supplier.Required", "اسم المورد مطلوب");
        if (await data.SupplierCodeExistsAsync(req.Code.Trim(), null, ct))
            return Error.Validation("Supplier.DuplicateCode", "رمز المورد مستخدم مسبقاً");

        var supplier = new Supplier
        {
            Code = req.Code.Trim().ToUpperInvariant(),
            Name = name,
            NameAr = nameAr,
            ContactPerson = req.ContactPerson?.Trim(),
            Phone = req.Phone?.Trim(),
            Email = req.Email?.Trim(),
            TaxNumber = req.TaxNumber?.Trim(),
            PaymentTermsDays = req.PaymentTermsDays > 0 ? req.PaymentTermsDays : 30,
            Notes = req.Notes?.Trim(),
            IsActive = true,
            CreatedBy = command.UserId,
        };
        await uow.Repository<Supplier>().AddAsync(supplier, ct);
        await uow.SaveChangesAsync(ct);
        return await new GetSupplierQueryHandler(uow, data, user).HandleAsync(new GetSupplierQuery(supplier.Id, null), ct);
    }
}

public sealed record UpdateSupplierCommand(long Id, UpdateSupplierRequest Request, long UserId) : ICommand<Result<SupplierDetailDto>>;

internal sealed class UpdateSupplierCommandHandler(IUnitOfWork uow, IPurchasesDataAccess data, ICurrentUser user)
    : ICommandHandler<UpdateSupplierCommand, Result<SupplierDetailDto>>
{
    public async Task<Result<SupplierDetailDto>> HandleAsync(UpdateSupplierCommand command, CancellationToken ct)
    {
        var supplier = await uow.Repository<Supplier>().GetByIdAsync(command.Id, ct);
        if (supplier is null) return Error.NotFound("Supplier.NotFound", "المورد غير موجود");
        if (await data.SupplierCodeExistsAsync(command.Request.Code.Trim(), command.Id, ct))
            return Error.Validation("Supplier.DuplicateCode", "رمز المورد مستخدم مسبقاً");
        if (!SupplierDisplay.TryNormalizeNames(command.Request.Name, command.Request.NameAr, out var name, out var nameAr))
            return Error.Validation("Supplier.Required", "اسم المورد مطلوب");

        supplier.Code = command.Request.Code.Trim().ToUpperInvariant();
        supplier.Name = name;
        supplier.NameAr = nameAr;
        supplier.ContactPerson = command.Request.ContactPerson?.Trim();
        supplier.Phone = command.Request.Phone?.Trim();
        supplier.Email = command.Request.Email?.Trim();
        supplier.TaxNumber = command.Request.TaxNumber?.Trim();
        supplier.PaymentTermsDays = command.Request.PaymentTermsDays;
        supplier.Notes = command.Request.Notes?.Trim();
        supplier.IsActive = command.Request.IsActive;
        supplier.UpdatedBy = command.UserId;

        uow.Repository<Supplier>().Update(supplier);
        await uow.SaveChangesAsync(ct);
        return await new GetSupplierQueryHandler(uow, data, user).HandleAsync(new GetSupplierQuery(supplier.Id, null), ct);
    }
}

public sealed record DeleteSupplierCommand(long Id, long UserId) : ICommand<Result>;

internal sealed class DeleteSupplierCommandHandler(IUnitOfWork uow)
    : ICommandHandler<DeleteSupplierCommand, Result>
{
    public async Task<Result> HandleAsync(DeleteSupplierCommand command, CancellationToken ct)
    {
        var supplier = await uow.Repository<Supplier>().GetByIdAsync(command.Id, ct);
        if (supplier is null) return Error.NotFound("Supplier.NotFound", "المورد غير موجود");
        supplier.IsDeleted = true;
        supplier.DeletedAt = DateTime.UtcNow;
        supplier.DeletedBy = command.UserId;
        uow.Repository<Supplier>().Update(supplier);
        await uow.SaveChangesAsync(ct);
        return Result.Success();
    }
}

public sealed record SavePurchaseInvoiceDraftCommand(SavePurchaseInvoiceRequest Request, long? BranchId, long UserId, long? InvoiceId = null)
    : ICommand<Result<PurchaseInvoiceDetailDto>>;

internal sealed class SavePurchaseInvoiceDraftCommandHandler(IUnitOfWork uow, IPurchasesDataAccess data, ICurrentUser user)
    : ICommandHandler<SavePurchaseInvoiceDraftCommand, Result<PurchaseInvoiceDetailDto>>
{
    public async Task<Result<PurchaseInvoiceDetailDto>> HandleAsync(SavePurchaseInvoiceDraftCommand command, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, command.BranchId);
        if (branch.IsFailure) return branch.Error;

        var build = await PurchaseInvoiceBuilder.BuildAsync(
            uow, data, branch.Value, command.Request, command.InvoiceId, command.UserId, PurchaseInvoiceStatus.Draft, ct);
        if (build.IsFailure) return build.Error;

        var invoice = build.Value!;
        if (command.InvoiceId.HasValue)
            uow.Repository<PurchaseInvoice>().Update(invoice);
        else
            await uow.Repository<PurchaseInvoice>().AddAsync(invoice, ct);

        await uow.SaveChangesAsync(ct);
        return await new GetPurchaseInvoiceQueryHandler(uow, data).HandleAsync(new GetPurchaseInvoiceQuery(invoice.Id), ct);
    }
}

internal static class PurchaseInvoiceBuilder
{
    public static async Task<Result<PurchaseInvoice>> BuildAsync(
        IUnitOfWork uow, IPurchasesDataAccess data, long branchId, SavePurchaseInvoiceRequest req,
        long? invoiceId, long userId, PurchaseInvoiceStatus targetStatus, CancellationToken ct)
    {
        if (req.Lines.Count == 0)
            return Error.Validation("Purchase.NoLines", "أضف منتجاً واحداً على الأقل");

        var supplier = await uow.Repository<Supplier>().GetByIdAsync(req.SupplierId, ct);
        if (supplier is null) return Error.NotFound("Supplier.NotFound", "المورد غير موجود");

        long? preservedPoId = null;
        long? preservedGrnId = null;
        var lineLinksByProduct = new Dictionary<long, (long? PoLineId, long? GrnLineId)>();

        PurchaseInvoice? invoice = null;
        if (invoiceId.HasValue)
        {
            invoice = await uow.Repository<PurchaseInvoice>().Query()
                .Include(i => i.Lines)
                .FirstOrDefaultAsync(i => i.Id == invoiceId.Value && i.Status == PurchaseInvoiceStatus.Draft, ct);
            if (invoice is null) return Error.NotFound("Purchase.NotFound", "المسودة غير موجودة");

            preservedPoId = invoice.PurchaseOrderId;
            preservedGrnId = invoice.GoodsReceiptId;
            foreach (var oldLine in invoice.Lines)
            {
                if (!lineLinksByProduct.ContainsKey(oldLine.ProductId))
                    lineLinksByProduct[oldLine.ProductId] = (oldLine.PoLineId, oldLine.GrnLineId);
            }

            foreach (var line in invoice.Lines.ToList())
                uow.Repository<PurchaseInvoiceLine>().Remove(line);
            invoice.Lines.Clear();
        }
        else
        {
            invoice = new PurchaseInvoice
            {
                BranchId = branchId,
                InvoiceNumber = await data.NextPurchaseInvoiceNumberAsync(branchId, ct),
                Status = targetStatus,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = userId,
            };
        }

        invoice.SupplierId = req.SupplierId;
        var supplierRef = string.IsNullOrWhiteSpace(req.SupplierInvoiceNumber)
            ? await data.NextSupplierInvoiceReferenceAsync(branchId, ct)
            : req.SupplierInvoiceNumber.Trim();
        if (await data.SupplierInvoiceNumberExistsAsync(branchId, supplierRef, invoiceId, ct))
            return Error.Validation("Purchase.DuplicateSupplierInvoice", "رقم فاتورة المورد مستخدم مسبقاً");
        invoice.SupplierInvoiceNumber = supplierRef;
        invoice.InvoiceDate = req.InvoiceDate;
        invoice.DueDate = req.DueDate ?? req.InvoiceDate.AddDays(supplier.PaymentTermsDays);
        invoice.AttachmentUrl = req.AttachmentUrl?.Trim();
        invoice.Notes = req.Notes?.Trim();
        invoice.PurchaseOrderId = req.PurchaseOrderId ?? preservedPoId;
        invoice.GoodsReceiptId = req.GoodsReceiptId ?? preservedGrnId;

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

            var poLineId = reqLine.PoLineId;
            var grnLineId = reqLine.GrnLineId;
            if ((!poLineId.HasValue || !grnLineId.HasValue) &&
                lineLinksByProduct.TryGetValue(reqLine.ProductId, out var links))
            {
                poLineId ??= links.PoLineId;
                grnLineId ??= links.GrnLineId;
            }

            invoice.Lines.Add(new PurchaseInvoiceLine
            {
                LineNumber = lineNum++,
                ProductId = reqLine.ProductId,
                Quantity = reqLine.Quantity,
                UnitCost = reqLine.UnitCost,
                TaxRate = taxRate,
                TaxAmount = calc.TaxAmount,
                LineTotal = calc.LineTotal,
                PoLineId = poLineId,
                GrnLineId = grnLineId,
            });
        }

        invoice.Subtotal = subtotal;
        invoice.TaxAmount = taxTotal;
        invoice.GrandTotal = subtotal + taxTotal;
        return invoice;
    }
}

public sealed record PostPurchaseInvoiceCommand(PostPurchaseInvoiceRequest Request, long? BranchId, long UserId)
    : ICommand<Result<PurchaseInvoiceDetailDto>>;

internal sealed class PostPurchaseInvoiceCommandHandler(
    IUnitOfWork uow, IPurchasesDataAccess purchases, IPosDataAccess posData,
    IInventoryPostingService posting, IJournalPostingService journal, IAuditService audit, ICurrentUser user)
    : ICommandHandler<PostPurchaseInvoiceCommand, Result<PurchaseInvoiceDetailDto>>
{
    public async Task<Result<PurchaseInvoiceDetailDto>> HandleAsync(PostPurchaseInvoiceCommand command, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, command.BranchId);
        if (branch.IsFailure) return branch.Error;

        var req = command.Request;
        PurchaseInvoice invoice;

        if (req.InvoiceId.HasValue)
        {
            var build = await PurchaseInvoiceBuilder.BuildAsync(
                uow, purchases, branch.Value, req.Invoice!, req.InvoiceId, command.UserId, PurchaseInvoiceStatus.Posted, ct);
            if (build.IsFailure) return build.Error;
            invoice = build.Value!;
            uow.Repository<PurchaseInvoice>().Update(invoice);
        }
        else if (req.Invoice is not null)
        {
            var build = await PurchaseInvoiceBuilder.BuildAsync(
                uow, purchases, branch.Value, req.Invoice, null, command.UserId, PurchaseInvoiceStatus.Posted, ct);
            if (build.IsFailure) return build.Error;
            invoice = build.Value!;
            await uow.Repository<PurchaseInvoice>().AddAsync(invoice, ct);
        }
        else
            return Error.Validation("Purchase.Required", "بيانات الفاتورة مطلوبة");

        invoice.Status = PurchaseInvoiceStatus.Posted;
        invoice.PostedAt = DateTime.UtcNow;
        await uow.SaveChangesAsync(ct);

        var skipInventory = invoice.GoodsReceiptId.HasValue;
        if (skipInventory)
        {
            var grnLines = await uow.Repository<GoodsReceiptLine>().QueryNoTracking()
                .Where(l => l.GrnId == invoice.GoodsReceiptId!.Value)
                .ToListAsync(ct);
            var grnById = grnLines.ToDictionary(l => l.Id);
            var grnByProduct = grnLines.GroupBy(l => l.ProductId)
                .ToDictionary(g => g.Key, g => g.ToList());

            foreach (var line in invoice.Lines)
            {
                if (line.GrnLineId.HasValue && grnById.TryGetValue(line.GrnLineId.Value, out var gl))
                {
                    line.InventoryLedgerId = gl.InventoryLedgerId;
                    continue;
                }

                if (grnByProduct.TryGetValue(line.ProductId, out var candidates))
                {
                    var match = candidates.FirstOrDefault(c => c.Quantity == line.Quantity)
                        ?? candidates.FirstOrDefault();
                    if (match is not null)
                    {
                        line.GrnLineId ??= match.Id;
                        line.InventoryLedgerId = match.InventoryLedgerId;
                    }
                }
            }

            if (invoice.PurchaseOrderId.HasValue)
            {
                var match = await ThreeWayMatchBuilder.BuildAsync(
                    uow, purchases, invoice.PurchaseOrderId.Value, invoice.GoodsReceiptId, invoice.Id, ct);
                if (match.Alerts.Count > 0)
                    return Error.Validation("Match.Failed", string.Join("؛ ", match.Alerts));
            }

            uow.Repository<PurchaseInvoice>().Update(invoice);
            await uow.SaveChangesAsync(ct);
        }
        else
        {
            foreach (var line in invoice.Lines)
            {
                var post = await posting.PostAsync(new InventoryPostRequest(
                    branch.Value, line.ProductId, InventoryTransactionType.PurchaseReceipt,
                    line.Quantity, line.UnitCost, "purchase_invoice", invoice.Id, line.Id, invoice.Notes,
                    $"pur-{invoice.Id}-line-{line.Id}"), command.UserId, ct);
                if (post.IsFailure) return post.Error;
                line.InventoryLedgerId = post.Value!.LedgerId;
            }

            uow.Repository<PurchaseInvoice>().Update(invoice);
            await uow.SaveChangesAsync(ct);
        }

        decimal paid = 0;
        var branchBalBefore = await purchases.GetSupplierBalanceAsync(invoice.SupplierId, branch.Value, ct);
        var creditUsedInPayments = 0m;

        if (req.Payments?.Count > 0)
        {
            var methods = (await posData.ListPaymentMethodsAsync(ct)).ToDictionary(m => m.Id);
            foreach (var p in req.Payments)
            {
                if (p.Amount <= 0) return Error.Validation("Payment.InvalidAmount", "مبلغ غير صالح");

                var isCredit = p.PaymentMethodId == SupplierCredit.SupplierCreditMethodId;
                if (isCredit)
                {
                    var available = SupplierCredit.AvailableCredit(branchBalBefore) - creditUsedInPayments;
                    if (p.Amount > available + 0.01m)
                        return Error.Validation("Credit.Insufficient", "رصيد المورد المسترد غير كافٍ");
                    if (p.Amount > invoice.GrandTotal - paid + 0.01m)
                        return Error.Validation("Credit.InvalidAmount", "مبلغ الرصيد يتجاوز إجمالي الفاتورة");
                    creditUsedInPayments += p.Amount;
                }
                else if (!methods.TryGetValue(p.PaymentMethodId, out _))
                {
                    return Error.Validation("Payment.InvalidMethod", "طريقة الدفع غير صالحة");
                }

                await uow.Repository<Payment>().AddAsync(new Payment
                {
                    BranchId = branch.Value,
                    PaymentNumber = await posData.NextPaymentNumberAsync(branch.Value, ct),
                    PaymentType = isCredit ? PaymentType.SupplierCreditApplication : PaymentType.SupplierPayment,
                    PaymentMethodId = p.PaymentMethodId,
                    PaymentDate = DateOnly.FromDateTime(DateTime.UtcNow),
                    Amount = p.Amount,
                    ReferenceNumber = p.ReferenceNumber,
                    SupplierId = invoice.SupplierId,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = command.UserId,
                    Allocations =
                    [
                        new PaymentAllocation
                        {
                            DocumentType = "purchase_invoice",
                            DocumentId = invoice.Id,
                            AllocatedAmount = p.Amount,
                            CreatedAt = DateTime.UtcNow,
                        },
                    ],
                }, ct);
                paid += p.Amount;
            }
        }

        var creditRequested = req.CreditApplicationAmount;
        var maxExtraCredit = Math.Min(
            SupplierCredit.AvailableCredit(branchBalBefore) - creditUsedInPayments,
            invoice.GrandTotal - paid);
        decimal creditToApply = 0;
        if (creditRequested is > 0)
        {
            if (creditRequested.Value > maxExtraCredit + 0.01m)
                return Error.Validation("Credit.Insufficient", "رصيد المورد المسترد غير كافٍ");
            creditToApply = Math.Min(creditRequested.Value, maxExtraCredit);
        }

        if (creditToApply > 0)
        {
            await uow.Repository<Payment>().AddAsync(new Payment
            {
                BranchId = branch.Value,
                PaymentNumber = await posData.NextPaymentNumberAsync(branch.Value, ct),
                PaymentType = PaymentType.SupplierCreditApplication,
                PaymentMethodId = SupplierCredit.SupplierCreditMethodId,
                PaymentDate = DateOnly.FromDateTime(DateTime.UtcNow),
                Amount = creditToApply,
                SupplierId = invoice.SupplierId,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = command.UserId,
                Allocations =
                [
                    new PaymentAllocation
                    {
                        DocumentType = "purchase_invoice",
                        DocumentId = invoice.Id,
                        AllocatedAmount = creditToApply,
                        CreatedAt = DateTime.UtcNow,
                    },
                ],
            }, ct);
            paid += creditToApply;
        }

        invoice.PaidAmount = paid;
        invoice.Status = paid >= invoice.GrandTotal - 0.01m
            ? PurchaseInvoiceStatus.Paid
            : paid > 0 ? PurchaseInvoiceStatus.PartiallyPaid : PurchaseInvoiceStatus.Posted;

        var netLiability = invoice.GrandTotal - paid;
        if (Math.Abs(netLiability) > 0.01m)
            await purchases.AdjustSupplierBalanceAsync(invoice.SupplierId, branch.Value, netLiability, ct);

        var je = await journal.PostPurchaseInvoiceAsync(
            branch.Value, invoice.Id, invoice.InvoiceDate,
            invoice.Subtotal, invoice.TaxAmount, invoice.SupplierId, command.UserId, ct);
        if (je.IsFailure) return je.Error;
        invoice.JournalEntryId = je.Value;

        await uow.SaveChangesAsync(ct);

        if (paid > 0)
        {
            var postedPayments = await uow.Repository<Payment>().Query()
                .Where(p => p.Allocations.Any(a =>
                    a.DocumentType == "purchase_invoice" && a.DocumentId == invoice.Id))
                .ToListAsync(ct);

            foreach (var payment in postedPayments.Where(p => !p.JournalEntryId.HasValue))
            {
                var jePay = payment.PaymentType == PaymentType.SupplierCreditApplication
                    ? await journal.PostSupplierCreditApplicationAsync(
                        branch.Value, payment.Id, payment.PaymentDate,
                        payment.Amount, invoice.SupplierId, command.UserId, ct)
                    : await journal.PostSupplierPaymentAsync(
                        branch.Value, payment.Id, payment.PaymentDate,
                        payment.Amount, invoice.SupplierId, command.UserId, ct);
                if (jePay.IsSuccess)
                {
                    payment.JournalEntryId = jePay.Value;
                    uow.Repository<Payment>().Update(payment);
                }
            }

            await uow.SaveChangesAsync(ct);
        }

        await audit.RecordAsync(branch.Value, command.UserId, "purchases", "purchase_invoices",
            invoice.Id, "Posted", null, new { invoice.InvoiceNumber, invoice.GrandTotal, paid }, ct: ct);

        return await new GetPurchaseInvoiceQueryHandler(uow, purchases).HandleAsync(new GetPurchaseInvoiceQuery(invoice.Id), ct);
    }
}

public sealed record RecordPurchasePaymentCommand(long InvoiceId, RecordPurchasePaymentRequest Request, long UserId)
    : ICommand<Result<PurchaseInvoiceDetailDto>>;

internal sealed class RecordPurchasePaymentCommandHandler(
    IUnitOfWork uow, IPurchasesDataAccess purchases, IPosDataAccess posData,
    IJournalPostingService journal, IAuditService audit)
    : ICommandHandler<RecordPurchasePaymentCommand, Result<PurchaseInvoiceDetailDto>>
{
    public async Task<Result<PurchaseInvoiceDetailDto>> HandleAsync(RecordPurchasePaymentCommand command, CancellationToken ct)
    {
        if (command.Request.PaymentMethodId == SupplierCredit.SupplierCreditMethodId)
        {
            return await new ApplySupplierCreditToInvoiceCommandHandler(uow, purchases, posData, journal, audit)
                .HandleAsync(
                    new ApplySupplierCreditToInvoiceCommand(
                        command.InvoiceId,
                        new ApplySupplierCreditRequest(command.Request.Amount),
                        command.UserId),
                    ct);
        }

        var invoice = await uow.Repository<PurchaseInvoice>().GetByIdAsync(command.InvoiceId, ct);
        if (invoice is null) return Error.NotFound("Purchase.NotFound", "الفاتورة غير موجودة");
        if (invoice.Status is PurchaseInvoiceStatus.Draft or PurchaseInvoiceStatus.Void or PurchaseInvoiceStatus.Returned)
            return Error.Validation("Payment.InvalidInvoice", "لا يمكن الدفع على هذه الفاتورة");

        var returned = await purchases.GetReturnedTotalByInvoiceAsync(invoice.Id, ct);
        var balance = invoice.GrandTotal - returned - invoice.PaidAmount;
        if (command.Request.Amount <= 0 || command.Request.Amount > balance + 0.01m)
            return Error.Validation("Payment.InvalidAmount", "مبلغ الدفع غير صالح");

        var payment = new Payment
        {
            BranchId = invoice.BranchId,
            PaymentNumber = await posData.NextPaymentNumberAsync(invoice.BranchId, ct),
            PaymentType = PaymentType.SupplierPayment,
            PaymentMethodId = command.Request.PaymentMethodId,
            PaymentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Amount = command.Request.Amount,
            ReferenceNumber = command.Request.ReferenceNumber?.Trim(),
            SupplierId = invoice.SupplierId,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = command.UserId,
            Allocations =
            [
                new PaymentAllocation
                {
                    DocumentType = "purchase_invoice",
                    DocumentId = invoice.Id,
                    AllocatedAmount = command.Request.Amount,
                    CreatedAt = DateTime.UtcNow,
                },
            ],
        };
        await uow.Repository<Payment>().AddAsync(payment, ct);

        invoice.PaidAmount += command.Request.Amount;
        var balanceAfter = invoice.GrandTotal - returned - invoice.PaidAmount;
        invoice.Status = balanceAfter <= 0.01m
            ? PurchaseInvoiceStatus.Paid
            : PurchaseInvoiceStatus.PartiallyPaid;

        await purchases.AdjustSupplierBalanceAsync(invoice.SupplierId, invoice.BranchId, -command.Request.Amount, ct);
        uow.Repository<PurchaseInvoice>().Update(invoice);
        await uow.SaveChangesAsync(ct);

        var je = await journal.PostSupplierPaymentAsync(
            invoice.BranchId, payment.Id, payment.PaymentDate,
            payment.Amount, invoice.SupplierId, command.UserId, ct);
        if (je.IsSuccess)
        {
            payment.JournalEntryId = je.Value;
            uow.Repository<Payment>().Update(payment);
            await uow.SaveChangesAsync(ct);
        }

        await audit.RecordAsync(invoice.BranchId, command.UserId, "purchases", "purchase_invoices",
            invoice.Id, "PaymentRecorded", null, new { command.Request.Amount }, ct: ct);

        return await new GetPurchaseInvoiceQueryHandler(uow, purchases).HandleAsync(new GetPurchaseInvoiceQuery(invoice.Id), ct);
    }
}

public sealed record RecordBulkPurchasePaymentCommand(RecordBulkPurchasePaymentRequest Request, long UserId)
    : ICommand<Result<BulkPurchasePaymentResultDto>>;

internal sealed class RecordBulkPurchasePaymentCommandHandler(
    IUnitOfWork uow, IPurchasesDataAccess purchases, IPosDataAccess posData,
    IJournalPostingService journal, IAuditService audit)
    : ICommandHandler<RecordBulkPurchasePaymentCommand, Result<BulkPurchasePaymentResultDto>>
{
    public async Task<Result<BulkPurchasePaymentResultDto>> HandleAsync(RecordBulkPurchasePaymentCommand command, CancellationToken ct)
    {
        var req = command.Request;
        if (req.Allocations.Count == 0)
            return Error.Validation("Payment.NoAllocations", "حدّد فاتورة واحدة على الأقل");
        if (req.Amount <= 0)
            return Error.Validation("Payment.InvalidAmount", "مبلغ الدفع غير صالح");
        if (req.PaymentMethodId == SupplierCredit.SupplierCreditMethodId)
            return Error.Validation("Payment.InvalidMethod", "رصيد المورد المسترد غير متاح في الدفع المجمّع — طبّقه على كل فاتورة");

        var allocationSum = req.Allocations.Sum(a => a.Amount);
        if (Math.Abs(allocationSum - req.Amount) > 0.01m)
            return Error.Validation("Payment.AllocationMismatch", "مجموع التوزيع لا يساوي مبلغ الدفع");

        var invoiceIds = req.Allocations.Select(a => a.InvoiceId).Distinct().ToList();
        var invoices = await uow.Repository<PurchaseInvoice>().Query()
            .Where(i => invoiceIds.Contains(i.Id))
            .ToListAsync(ct);

        if (invoices.Count != invoiceIds.Count)
            return Error.NotFound("Purchase.NotFound", "إحدى الفواتير غير موجودة");
        if (invoices.Any(i => i.SupplierId != req.SupplierId))
            return Error.Validation("Payment.SupplierMismatch", "جميع الفواتير يجب أن تكون لنفس المورد");
        if (invoices.Any(i => i.Status is PurchaseInvoiceStatus.Draft or PurchaseInvoiceStatus.Void or PurchaseInvoiceStatus.Returned))
            return Error.Validation("Payment.InvalidInvoice", "لا يمكن الدفع على مسودة أو فاتورة ملغاة أو مرتجعة");

        var branchId = invoices[0].BranchId;
        if (invoices.Any(i => i.BranchId != branchId))
            return Error.Validation("Payment.BranchMismatch", "جميع الفواتير يجب أن تكون في نفس الفرع");

        var returnedTotals = new Dictionary<long, decimal>();
        foreach (var id in invoiceIds)
            returnedTotals[id] = await purchases.GetReturnedTotalByInvoiceAsync(id, ct);

        foreach (var alloc in req.Allocations)
        {
            var invoice = invoices.First(i => i.Id == alloc.InvoiceId);
            returnedTotals.TryGetValue(invoice.Id, out var returned);
            var balance = invoice.GrandTotal - returned - invoice.PaidAmount;
            if (alloc.Amount <= 0 || alloc.Amount > balance + 0.01m)
                return Error.Validation("Payment.InvalidAllocation", $"مبلغ غير صالح للفاتورة {invoice.InvoiceNumber}");
        }

        var payment = new Payment
        {
            BranchId = branchId,
            PaymentNumber = await posData.NextPaymentNumberAsync(branchId, ct),
            PaymentType = PaymentType.SupplierPayment,
            PaymentMethodId = req.PaymentMethodId,
            PaymentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Amount = req.Amount,
            ReferenceNumber = req.ReferenceNumber?.Trim(),
            SupplierId = req.SupplierId,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = command.UserId,
            Allocations = req.Allocations.Select(a => new PaymentAllocation
            {
                DocumentType = "purchase_invoice",
                DocumentId = a.InvoiceId,
                AllocatedAmount = a.Amount,
                CreatedAt = DateTime.UtcNow,
            }).ToList(),
        };
        await uow.Repository<Payment>().AddAsync(payment, ct);

        foreach (var alloc in req.Allocations)
        {
            var invoice = invoices.First(i => i.Id == alloc.InvoiceId);
            invoice.PaidAmount += alloc.Amount;
            returnedTotals.TryGetValue(invoice.Id, out var returned);
            var balanceAfter = invoice.GrandTotal - returned - invoice.PaidAmount;
            invoice.Status = balanceAfter <= 0.01m
                ? PurchaseInvoiceStatus.Paid
                : PurchaseInvoiceStatus.PartiallyPaid;
            uow.Repository<PurchaseInvoice>().Update(invoice);
        }

        await purchases.AdjustSupplierBalanceAsync(req.SupplierId, branchId, -req.Amount, ct);
        await uow.SaveChangesAsync(ct);

        var je = await journal.PostSupplierPaymentAsync(
            branchId, payment.Id, payment.PaymentDate, payment.Amount, req.SupplierId, command.UserId, ct);
        if (je.IsSuccess)
        {
            payment.JournalEntryId = je.Value;
            uow.Repository<Payment>().Update(payment);
            await uow.SaveChangesAsync(ct);
        }

        await audit.RecordAsync(branchId, command.UserId, "purchases", "payments",
            payment.Id, "BulkPaymentRecorded", null,
            new { req.Amount, InvoiceCount = req.Allocations.Count }, ct: ct);

        return new BulkPurchasePaymentResultDto(payment.Id, payment.PaymentNumber, payment.Amount, req.Allocations.Count);
    }
}

public sealed record VoidPurchaseInvoiceCommand(long InvoiceId, string? Reason, long UserId) : ICommand<Result>;

internal sealed class VoidPurchaseInvoiceCommandHandler(
    IUnitOfWork uow, IPurchasesDataAccess purchases, IAuditService audit)
    : ICommandHandler<VoidPurchaseInvoiceCommand, Result>
{
    public async Task<Result> HandleAsync(VoidPurchaseInvoiceCommand command, CancellationToken ct)
    {
        var invoice = await uow.Repository<PurchaseInvoice>().GetByIdAsync(command.InvoiceId, ct);
        if (invoice is null) return Error.NotFound("Purchase.NotFound", "فاتورة الشراء غير موجودة");
        if (invoice.Status is PurchaseInvoiceStatus.Void)
            return Error.Validation("Purchase.AlreadyVoid", "الفاتورة ملغاة مسبقاً");
        if (invoice.Status is PurchaseInvoiceStatus.Draft)
            return Error.Validation("Purchase.Draft", "لا يمكن إلغاء مسودة — احذفها أو عدّلها");
        if (invoice.PaidAmount > 0.01m)
            return Error.Validation("Purchase.HasPayments", "لا يمكن إلغاء فاتورة عليها مدفوعات");

        var returned = await purchases.GetReturnedTotalByInvoiceAsync(invoice.Id, ct);
        if (returned > 0.01m)
            return Error.Validation("Purchase.HasReturns", "لا يمكن إلغاء فاتورة عليها مرتجعات");

        var outstanding = invoice.GrandTotal - invoice.PaidAmount - returned;
        if (outstanding > 0.01m)
            await purchases.AdjustSupplierBalanceAsync(invoice.SupplierId, invoice.BranchId, -outstanding, ct);

        invoice.Status = PurchaseInvoiceStatus.Void;
        uow.Repository<PurchaseInvoice>().Update(invoice);
        await uow.SaveChangesAsync(ct);

        await audit.RecordAsync(invoice.BranchId, command.UserId, "purchases", "purchase_invoices",
            invoice.Id, "Voided", null, new { command.Reason }, ct: ct);
        return Result.Success();
    }
}

public sealed record CreatePurchaseReturnCommand(CreatePurchaseReturnRequest Request, long UserId)
    : ICommand<Result<CreatePurchaseReturnResultDto>>;

internal sealed class CreatePurchaseReturnCommandHandler(
    IUnitOfWork uow, IPurchasesDataAccess purchases, IInventoryPostingService posting,
    IJournalPostingService journal, IAuditService audit)
    : ICommandHandler<CreatePurchaseReturnCommand, Result<CreatePurchaseReturnResultDto>>
{
    public async Task<Result<CreatePurchaseReturnResultDto>> HandleAsync(CreatePurchaseReturnCommand command, CancellationToken ct)
    {
        var req = command.Request;
        if (req.Lines.Count == 0)
            return Error.Validation("Return.NoLines", "أضف سطراً واحداً على الأقل");

        var invoice = await uow.Repository<PurchaseInvoice>().Query()
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == req.InvoiceId, ct);
        if (invoice is null) return Error.NotFound("Purchase.NotFound", "فاتورة الشراء غير موجودة");
        if (invoice.Status is PurchaseInvoiceStatus.Draft or PurchaseInvoiceStatus.Void or PurchaseInvoiceStatus.Returned)
            return Error.Validation("Return.InvalidInvoice", "لا يمكن إرجاع فاتورة مسودة أو ملغاة أو مرتجعة بالكامل");

        var returnedQty = await purchases.GetReturnedQuantitiesByLineAsync(invoice.Id, ct);
        var lineCalcs = new List<(decimal Subtotal, decimal TaxAmount)>();
        var returnLines = new List<PurchaseReturnLine>();

        foreach (var reqLine in req.Lines)
        {
            var orig = invoice.Lines.FirstOrDefault(l => l.Id == reqLine.OriginalLineId);
            if (orig is null)
                return Error.Validation("Return.InvalidLine", $"السطر {reqLine.OriginalLineId} غير موجود");

            returnedQty.TryGetValue(orig.Id, out var already);
            if (reqLine.Quantity <= 0)
                return Error.Validation("Return.InvalidQty", "الكمية يجب أن تكون أكبر من صفر");
            if (already + reqLine.Quantity > orig.Quantity + 0.0001m)
                return Error.Validation("Return.ExcessQty", "الكمية المرتجعة تتجاوز المتاح");

            var calc = PosCalculator.CalcLine(reqLine.Quantity, orig.UnitCost, 0, orig.TaxRate);
            lineCalcs.Add((calc.Subtotal, calc.TaxAmount));

            returnLines.Add(new PurchaseReturnLine
            {
                OriginalLineId = orig.Id,
                ProductId = orig.ProductId,
                Quantity = reqLine.Quantity,
                UnitCost = orig.UnitCost,
                TaxAmount = calc.TaxAmount,
                LineTotal = calc.LineTotal,
            });
        }

        var totals = PosCalculator.CalcInvoice(lineCalcs, 0);
        var purchaseReturn = new PurchaseReturn
        {
            BranchId = invoice.BranchId,
            ReturnNumber = await purchases.NextPurchaseReturnNumberAsync(invoice.BranchId, ct),
            OriginalInvoiceId = invoice.Id,
            ReturnDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Reason = req.Reason?.Trim(),
            Subtotal = totals.Subtotal,
            TaxAmount = totals.TaxAmount,
            GrandTotal = totals.GrandTotal,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = command.UserId,
            Lines = returnLines,
        };

        await uow.Repository<PurchaseReturn>().AddAsync(purchaseReturn, ct);
        await uow.SaveChangesAsync(ct);

        foreach (var line in purchaseReturn.Lines)
        {
            var product = await uow.Repository<Product>().GetByIdAsync(line.ProductId, ct);
            if (product is null || !product.IsStockTracked) continue;

            var post = await posting.PostAsync(new InventoryPostRequest(
                invoice.BranchId, line.ProductId, InventoryTransactionType.ReturnToSupplier,
                -line.Quantity, line.UnitCost, "purchase_return", purchaseReturn.Id, line.Id, req.Reason,
                $"pret-{purchaseReturn.Id}-line-{line.Id}"), command.UserId, ct);
            if (post.IsFailure) return post.Error;
            line.InventoryLedgerId = post.Value!.LedgerId;
        }

        await purchases.AdjustSupplierBalanceAsync(invoice.SupplierId, invoice.BranchId, -purchaseReturn.GrandTotal, ct);

        var je = await journal.PostPurchaseReturnAsync(
            invoice.BranchId, purchaseReturn.Id, purchaseReturn.ReturnDate,
            purchaseReturn.Subtotal, purchaseReturn.TaxAmount, invoice.SupplierId, command.UserId, ct);
        if (je.IsFailure) return je.Error;
        purchaseReturn.JournalEntryId = je.Value;

        var returnedTotal = await purchases.GetReturnedTotalByInvoiceAsync(invoice.Id, ct);
        if (returnedTotal >= invoice.GrandTotal - 0.01m)
            invoice.Status = PurchaseInvoiceStatus.Returned;
        else
        {
            var balanceDue = invoice.GrandTotal - returnedTotal - invoice.PaidAmount;
            if (balanceDue <= 0.01m && invoice.PaidAmount >= invoice.GrandTotal - returnedTotal - 0.01m)
                invoice.Status = PurchaseInvoiceStatus.Paid;
            else if (invoice.PaidAmount > 0.01m)
                invoice.Status = PurchaseInvoiceStatus.PartiallyPaid;
        }

        uow.Repository<PurchaseReturn>().Update(purchaseReturn);
        uow.Repository<PurchaseInvoice>().Update(invoice);
        await uow.SaveChangesAsync(ct);

        await audit.RecordAsync(invoice.BranchId, command.UserId, "purchases", "purchase_returns",
            purchaseReturn.Id, "Posted", null,
            new { purchaseReturn.ReturnNumber, purchaseReturn.GrandTotal, invoice.Id }, ct: ct);

        return new CreatePurchaseReturnResultDto(purchaseReturn.Id, purchaseReturn.ReturnNumber, purchaseReturn.GrandTotal);
    }
}

public sealed record RecordSupplierRefundCommand(
    long SupplierId, RecordSupplierRefundRequest Request, long? BranchId, long UserId)
    : ICommand<Result<RecordSupplierRefundResultDto>>;

internal sealed class RecordSupplierRefundCommandHandler(
    IUnitOfWork uow, IPurchasesDataAccess purchases, IPosDataAccess posData,
    IJournalPostingService journal, IAuditService audit, ICurrentUser user)
    : ICommandHandler<RecordSupplierRefundCommand, Result<RecordSupplierRefundResultDto>>
{
    public async Task<Result<RecordSupplierRefundResultDto>> HandleAsync(RecordSupplierRefundCommand command, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, command.BranchId);
        if (branch.IsFailure) return branch.Error;

        var supplier = await uow.Repository<Supplier>().GetByIdAsync(command.SupplierId, ct);
        if (supplier is null) return Error.NotFound("Supplier.NotFound", "المورد غير موجود");

        var req = command.Request;
        if (req.Amount <= 0)
            return Error.Validation("Refund.InvalidAmount", "مبلغ الاسترداد غير صالح");

        var methods = (await posData.ListPaymentMethodsAsync(ct)).ToDictionary(m => m.Id);
        if (!methods.TryGetValue(req.PaymentMethodId, out _))
            return Error.Validation("Refund.InvalidMethod", "طريقة الدفع غير صالحة");
        if (req.PaymentMethodId == SupplierCredit.SupplierCreditMethodId)
            return Error.Validation("Refund.InvalidMethod", "لا يمكن الاسترداد بطريقة رصيد مسترد");

        var branchBalance = await purchases.GetSupplierBalanceAsync(command.SupplierId, branch.Value, ct);
        var available = SupplierCredit.AvailableCredit(branchBalance);
        if (req.Amount > available + 0.01m)
            return Error.Validation("Refund.InsufficientCredit", "رصيد المورد المسترد غير كافٍ");

        var payment = new Payment
        {
            BranchId = branch.Value,
            PaymentNumber = await posData.NextPaymentNumberAsync(branch.Value, ct),
            PaymentType = PaymentType.SupplierRefund,
            PaymentMethodId = req.PaymentMethodId,
            PaymentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Amount = req.Amount,
            ReferenceNumber = req.ReferenceNumber?.Trim(),
            SupplierId = command.SupplierId,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = command.UserId,
        };
        await uow.Repository<Payment>().AddAsync(payment, ct);

        await purchases.AdjustSupplierBalanceAsync(command.SupplierId, branch.Value, req.Amount, ct);
        await uow.SaveChangesAsync(ct);

        var je = await journal.PostSupplierRefundAsync(
            branch.Value, payment.Id, payment.PaymentDate, payment.Amount,
            command.SupplierId, req.PaymentMethodId, command.UserId, ct);
        if (je.IsSuccess)
        {
            payment.JournalEntryId = je.Value;
            uow.Repository<Payment>().Update(payment);
            await uow.SaveChangesAsync(ct);
        }

        await audit.RecordAsync(branch.Value, command.UserId, "purchases", "suppliers",
            command.SupplierId, "RefundRecorded", null, new { req.Amount, payment.PaymentNumber }, ct: ct);

        var remaining = SupplierCredit.AvailableCredit(branchBalance + req.Amount);
        return new RecordSupplierRefundResultDto(payment.Id, payment.PaymentNumber, req.Amount, remaining);
    }
}

public sealed record ApplySupplierCreditToInvoiceCommand(
    long InvoiceId, ApplySupplierCreditRequest Request, long UserId)
    : ICommand<Result<PurchaseInvoiceDetailDto>>;

internal sealed class ApplySupplierCreditToInvoiceCommandHandler(
    IUnitOfWork uow, IPurchasesDataAccess purchases, IPosDataAccess posData,
    IJournalPostingService journal, IAuditService audit)
    : ICommandHandler<ApplySupplierCreditToInvoiceCommand, Result<PurchaseInvoiceDetailDto>>
{
    public async Task<Result<PurchaseInvoiceDetailDto>> HandleAsync(ApplySupplierCreditToInvoiceCommand command, CancellationToken ct)
    {
        var invoice = await uow.Repository<PurchaseInvoice>().GetByIdAsync(command.InvoiceId, ct);
        if (invoice is null) return Error.NotFound("Purchase.NotFound", "الفاتورة غير موجودة");
        if (invoice.Status is PurchaseInvoiceStatus.Draft or PurchaseInvoiceStatus.Void or PurchaseInvoiceStatus.Returned)
            return Error.Validation("Credit.InvalidInvoice", "لا يمكن تطبيق الرصيد على هذه الفاتورة");

        var returned = await purchases.GetReturnedTotalByInvoiceAsync(invoice.Id, ct);
        var balanceDue = invoice.GrandTotal - returned - invoice.PaidAmount;
        if (balanceDue <= 0.01m)
            return Error.Validation("Credit.NoBalance", "لا يوجد مبلغ مستحق على الفاتورة");

        var amount = command.Request.Amount;
        if (amount <= 0 || amount > balanceDue + 0.01m)
            return Error.Validation("Credit.InvalidAmount", "مبلغ تطبيق الرصيد غير صالح");

        var branchBalance = await purchases.GetSupplierBalanceAsync(invoice.SupplierId, invoice.BranchId, ct);
        var available = await purchases.GetSupplierApplicableCreditAsync(invoice.SupplierId, invoice.BranchId, ct);
        if (amount > available + 0.01m)
            return Error.Validation("Credit.Insufficient", "رصيد المورد المسترد غير كافٍ");

        var payment = new Payment
        {
            BranchId = invoice.BranchId,
            PaymentNumber = await posData.NextPaymentNumberAsync(invoice.BranchId, ct),
            PaymentType = PaymentType.SupplierCreditApplication,
            PaymentMethodId = SupplierCredit.SupplierCreditMethodId,
            PaymentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Amount = amount,
            SupplierId = invoice.SupplierId,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = command.UserId,
            Allocations =
            [
                new PaymentAllocation
                {
                    DocumentType = "purchase_invoice",
                    DocumentId = invoice.Id,
                    AllocatedAmount = amount,
                    CreatedAt = DateTime.UtcNow,
                },
            ],
        };
        await uow.Repository<Payment>().AddAsync(payment, ct);

        invoice.PaidAmount += amount;
        var balanceAfter = invoice.GrandTotal - returned - invoice.PaidAmount;
        invoice.Status = balanceAfter <= 0.01m
            ? PurchaseInvoiceStatus.Paid
            : PurchaseInvoiceStatus.PartiallyPaid;

        await purchases.AdjustSupplierBalanceAsync(invoice.SupplierId, invoice.BranchId, -amount, ct);
        uow.Repository<PurchaseInvoice>().Update(invoice);
        await uow.SaveChangesAsync(ct);

        var je = await journal.PostSupplierCreditApplicationAsync(
            invoice.BranchId, payment.Id, payment.PaymentDate, payment.Amount,
            invoice.SupplierId, command.UserId, ct);
        if (je.IsSuccess)
        {
            payment.JournalEntryId = je.Value;
            uow.Repository<Payment>().Update(payment);
            await uow.SaveChangesAsync(ct);
        }

        await audit.RecordAsync(invoice.BranchId, command.UserId, "purchases", "purchase_invoices",
            invoice.Id, "CreditApplied", null, new { amount }, ct: ct);

        return await new GetPurchaseInvoiceQueryHandler(uow, purchases).HandleAsync(new GetPurchaseInvoiceQuery(invoice.Id), ct);
    }
}
