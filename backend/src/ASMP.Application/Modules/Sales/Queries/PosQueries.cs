using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Sales.Dtos;
using ASMP.Domain.Common;
using ASMP.Domain.Customers;
using ASMP.Domain.Sales;
using ASMP.Domain.Vehicles;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Sales.Queries;

public sealed record ListPaymentMethodsQuery : IQuery<IReadOnlyList<PaymentMethodDto>>;

internal sealed class ListPaymentMethodsQueryHandler(IPosDataAccess data)
    : IQueryHandler<ListPaymentMethodsQuery, IReadOnlyList<PaymentMethodDto>>
{
    public Task<IReadOnlyList<PaymentMethodDto>> HandleAsync(ListPaymentMethodsQuery query, CancellationToken ct) =>
        data.ListPaymentMethodsAsync(ct);
}

public sealed record GetPosCustomerCreditQuery(long CustomerId, long? BranchId)
    : IQuery<Result<PosCustomerCreditDto>>;

internal sealed class GetPosCustomerCreditQueryHandler(
    IUnitOfWork uow, IAccountingDataAccess accountingData, ICurrentUser user)
    : IQueryHandler<GetPosCustomerCreditQuery, Result<PosCustomerCreditDto>>
{
    public async Task<Result<PosCustomerCreditDto>> HandleAsync(GetPosCustomerCreditQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;

        var customer = await uow.Repository<Customer>().GetByIdAsync(query.CustomerId, ct);
        if (customer is null) return Error.NotFound("Customer.NotFound", "العميل غير موجود");

        var glBalance = await accountingData.GetCustomerBalanceAsync(query.CustomerId, branch.Value, ct);
        var available = Math.Max(0, customer.CreditLimit - glBalance);

        return new PosCustomerCreditDto(query.CustomerId, customer.CreditLimit, glBalance, available);
    }
}

public sealed record GetPosSuggestionsQuery(long? BranchId, int Limit = 8)
    : IQuery<IReadOnlyList<PosSuggestionDto>>;

internal sealed class GetPosSuggestionsQueryHandler(IPosDataAccess data, ICurrentUser user)
    : IQueryHandler<GetPosSuggestionsQuery, IReadOnlyList<PosSuggestionDto>>
{
    public async Task<IReadOnlyList<PosSuggestionDto>> HandleAsync(GetPosSuggestionsQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return [];
        return await data.GetSuggestionsAsync(branch.Value, query.Limit, ct);
    }
}

public sealed record ListPosHoldsQuery(long? BranchId) : IQuery<IReadOnlyList<PosHoldListItemDto>>;

internal sealed class ListPosHoldsQueryHandler(IUnitOfWork uow, ICurrentUser user)
    : IQueryHandler<ListPosHoldsQuery, IReadOnlyList<PosHoldListItemDto>>
{
    public async Task<IReadOnlyList<PosHoldListItemDto>> HandleAsync(ListPosHoldsQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return [];

        var rows = await uow.Repository<SalesInvoice>().QueryNoTracking()
            .Where(i => i.BranchId == branch.Value &&
                        i.InvoiceType == InvoiceType.Pos &&
                        i.Status == InvoiceStatus.Draft)
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new
            {
                i.Id,
                i.InvoiceNumber,
                i.Notes,
                i.GrandTotal,
                LineCount = i.Lines.Count,
                i.CreatedAt,
                i.CustomerId,
            })
            .ToListAsync(ct);

        var customerIds = rows.Where(r => r.CustomerId.HasValue).Select(r => r.CustomerId!.Value).Distinct().ToList();
        var customerMap = customerIds.Count == 0
            ? new Dictionary<long, string>()
            : await uow.Repository<Customer>().QueryNoTracking()
                .Where(c => customerIds.Contains(c.Id))
                .ToDictionaryAsync(c => c.Id, c => c.DisplayName, ct);

        return rows.Select(i =>
        {
            string? label = null;
            if (i.Notes?.StartsWith("HOLD:") == true)
                label = i.Notes.Split('|')[0].Replace("HOLD:", "");
            customerMap.TryGetValue(i.CustomerId ?? 0, out var customerName);
            return new PosHoldListItemDto(
                i.Id, i.InvoiceNumber, label, i.GrandTotal, i.LineCount, i.CreatedAt,
                i.CustomerId.HasValue ? customerName : null);
        }).ToList();
    }
}

public sealed record GetPosHoldQuery(long Id) : IQuery<Result<PosHoldDetailDto>>;

internal sealed class GetPosHoldQueryHandler(IUnitOfWork uow)
    : IQueryHandler<GetPosHoldQuery, Result<PosHoldDetailDto>>
{
    public async Task<Result<PosHoldDetailDto>> HandleAsync(GetPosHoldQuery query, CancellationToken ct)
    {
        var invoice = await uow.Repository<SalesInvoice>().QueryNoTracking()
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == query.Id &&
                i.InvoiceType == InvoiceType.Pos && i.Status == InvoiceStatus.Draft, ct);
        if (invoice is null) return Error.NotFound("Pos.HoldNotFound", "الفاتورة المعلّقة غير موجودة");

        string? label = null;
        var notes = invoice.Notes;
        if (notes?.StartsWith("HOLD:") == true)
        {
            var parts = notes.Split('|', 2);
            label = parts[0].Replace("HOLD:", "");
            notes = parts.Length > 1 ? parts[1] : null;
        }

        return new PosHoldDetailDto(
            invoice.Id,
            invoice.InvoiceNumber,
            invoice.CustomerId,
            invoice.VehicleId,
            invoice.DiscountAmount,
            notes,
            label,
            invoice.Lines.OrderBy(l => l.LineNumber).Select(l => new PosHoldLineDto(
                l.ProductId, l.Description, l.Quantity, l.UnitPrice, l.DiscountAmount, l.TaxRate)).ToList());
    }
}

public sealed record GetPosReceiptQuery(long InvoiceId) : IQuery<Result<PosReceiptDto>>;

internal sealed class GetPosReceiptQueryHandler(IUnitOfWork uow, IPosDataAccess posData)
    : IQueryHandler<GetPosReceiptQuery, Result<PosReceiptDto>>
{
    public async Task<Result<PosReceiptDto>> HandleAsync(GetPosReceiptQuery query, CancellationToken ct)
    {
        var invoice = await uow.Repository<SalesInvoice>().QueryNoTracking()
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == query.InvoiceId, ct);
        if (invoice is null) return Error.NotFound("Invoice.NotFound", "الفاتورة غير موجودة");

        var branchName = await posData.GetBranchDisplayNameAsync(invoice.BranchId, ct);

        string? customerName = null;
        if (invoice.CustomerId.HasValue)
        {
            customerName = await uow.Repository<Customer>().QueryNoTracking()
                .Where(c => c.Id == invoice.CustomerId)
                .Select(c => c.DisplayName)
                .FirstOrDefaultAsync(ct);
        }

        string? plate = null;
        if (invoice.VehicleId.HasValue)
        {
            plate = await uow.Repository<Vehicle>().QueryNoTracking()
                .Where(v => v.Id == invoice.VehicleId)
                .Select(v => v.PlateNumber)
                .FirstOrDefaultAsync(ct);
        }

        var payments = await uow.Repository<Payment>().QueryNoTracking()
            .Include(p => p.PaymentMethod)
            .Where(p => p.Allocations.Any(a => a.DocumentType == "sales_invoice" && a.DocumentId == invoice.Id))
            .Select(p => new PosReceiptPaymentDto(
                p.PaymentMethod.NameAr ?? p.PaymentMethod.Name,
                p.Amount,
                p.ReferenceNumber))
            .ToListAsync(ct);

        var balanceDue = Math.Max(0, invoice.GrandTotal - invoice.PaidAmount);
        if (balanceDue > 0.01m)
            payments.Add(new PosReceiptPaymentDto("على الآجل", balanceDue, null));

        return new PosReceiptDto(
            invoice.InvoiceNumber,
            invoice.InvoiceDate,
            branchName,
            customerName,
            plate,
            invoice.Lines.OrderBy(l => l.LineNumber).Select(l => new PosReceiptLineDto(
                l.Description, l.Quantity, l.UnitPrice, l.LineTotal)).ToList(),
            invoice.Subtotal,
            invoice.DiscountAmount,
            invoice.TaxAmount,
            invoice.GrandTotal,
            invoice.PaidAmount,
            payments);
    }
}
