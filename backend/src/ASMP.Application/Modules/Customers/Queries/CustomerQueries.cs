using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Customers.Dtos;
using ASMP.Application.Modules.Customers.Mappings;
using ASMP.Domain.Common;
using ASMP.Domain.Customers;
using ASMP.Domain.Sales;
using ASMP.Domain.Workshop;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Customers.Queries;

public sealed record ListCustomersQuery(PagedRequest Request, string? Phone = null) : IQuery<PagedResult<CustomerListItemDto>>;

internal sealed class ListCustomersQueryHandler(IUnitOfWork uow) : IQueryHandler<ListCustomersQuery, PagedResult<CustomerListItemDto>>
{
    public async Task<PagedResult<CustomerListItemDto>> HandleAsync(ListCustomersQuery query, CancellationToken ct)
    {
        var request = query.Request;
        var q = uow.Repository<Customer>().QueryNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Phone))
        {
            var digits = Customer.ExtractDigits(query.Phone);
            var mobileKey = Customer.SaudiMobileKey(query.Phone);
            if (digits.Length > 0)
            {
                q = q.Where(c =>
                    (c.Phone != null && EF.Functions.Like(c.Phone, $"%{digits}%")) ||
                    (c.NormalizedPhone != null && EF.Functions.Like(c.NormalizedPhone, $"%{digits}%")) ||
                    (mobileKey != null &&
                        ((c.Phone != null && EF.Functions.Like(c.Phone, $"%{mobileKey}")) ||
                         (c.NormalizedPhone != null && EF.Functions.Like(c.NormalizedPhone, $"%{mobileKey}")))));
            }
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim();
            var searchDigits = Customer.ExtractDigits(search);
            var searchMobileKey = Customer.SaudiMobileKey(search);
            q = q.Where(c =>
                EF.Functions.Like(c.DisplayName, $"%{search}%") ||
                (c.DisplayNameAr != null && EF.Functions.Like(c.DisplayNameAr, $"%{search}%")) ||
                (c.Email != null && EF.Functions.Like(c.Email, $"%{search}%")) ||
                (searchDigits.Length >= 2 && c.Phone != null && EF.Functions.Like(c.Phone, $"%{searchDigits}%")) ||
                (searchDigits.Length >= 2 && c.NormalizedPhone != null && EF.Functions.Like(c.NormalizedPhone, $"%{searchDigits}%")) ||
                (searchMobileKey != null &&
                    ((c.Phone != null && EF.Functions.Like(c.Phone, $"%{searchMobileKey}")) ||
                     (c.NormalizedPhone != null && EF.Functions.Like(c.NormalizedPhone, $"%{searchMobileKey}")))) ||
                (c.TaxNumber != null && EF.Functions.Like(c.TaxNumber, $"%{search}%")));
        }

        var total = await q.LongCountAsync(ct);

        q = (request.SortBy?.ToLowerInvariant(), request.SortDescending) switch
        {
            ("name", true) => q.OrderByDescending(c => c.DisplayName),
            ("name", false) => q.OrderBy(c => c.DisplayName),
            ("balance", true) => q.OrderByDescending(c => c.Balance),
            ("balance", false) => q.OrderBy(c => c.Balance),
            _ => q.OrderByDescending(c => c.Id),
        };

        var items = await q
            .Skip(request.Skip).Take(request.SafePageSize)
            .Select(CustomerMapper.ToListItemExpression)
            .ToListAsync(ct);

        return new PagedResult<CustomerListItemDto>(items, request.SafePage, request.SafePageSize, total);
    }
}

public sealed record LookupCustomersQuery(string Query, int Limit = 10) : IQuery<IReadOnlyList<CustomerLookupItemDto>>;

internal sealed class LookupCustomersQueryHandler(IUnitOfWork uow)
    : IQueryHandler<LookupCustomersQuery, IReadOnlyList<CustomerLookupItemDto>>
{
    public async Task<IReadOnlyList<CustomerLookupItemDto>> HandleAsync(LookupCustomersQuery query, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(query.Query))
            return [];

        var search = query.Query.Trim();
        var searchDigits = Customer.ExtractDigits(search);
        var searchMobileKey = Customer.SaudiMobileKey(search);
        var limit = query.Limit is < 1 or > 50 ? 10 : query.Limit;

        return await uow.Repository<Customer>().QueryNoTracking()
            .Where(c =>
                EF.Functions.Like(c.DisplayName, $"%{search}%") ||
                (c.DisplayNameAr != null && EF.Functions.Like(c.DisplayNameAr, $"%{search}%")) ||
                (searchDigits.Length >= 2 && c.Phone != null && EF.Functions.Like(c.Phone, $"%{searchDigits}%")) ||
                (searchDigits.Length >= 2 && c.NormalizedPhone != null && EF.Functions.Like(c.NormalizedPhone, $"%{searchDigits}%")) ||
                (searchMobileKey != null &&
                    ((c.Phone != null && EF.Functions.Like(c.Phone, $"%{searchMobileKey}")) ||
                     (c.NormalizedPhone != null && EF.Functions.Like(c.NormalizedPhone, $"%{searchMobileKey}")))))
            .OrderBy(c => c.DisplayName)
            .Take(limit)
            .Select(c => new CustomerLookupItemDto(c.Id, c.PublicId, c.DisplayName, c.Phone, c.Type))
            .ToListAsync(ct);
    }
}

public sealed record GetCustomerByPhoneQuery(string Phone) : IQuery<Result<CustomerDetailDto>>;

internal sealed class GetCustomerByPhoneQueryHandler(IUnitOfWork uow)
    : IQueryHandler<GetCustomerByPhoneQuery, Result<CustomerDetailDto>>
{
    public async Task<Result<CustomerDetailDto>> HandleAsync(GetCustomerByPhoneQuery query, CancellationToken ct)
    {
        var normalized = Customer.NormalizePhone(query.Phone);
        var mobileKey = Customer.SaudiMobileKey(query.Phone);
        if (mobileKey is null)
            return Error.Validation("Customer.InvalidPhone", "رقم الجوال غير صالح");

        var customer = await uow.Repository<Customer>().QueryNoTracking()
            .FirstOrDefaultAsync(c =>
                (normalized != null && c.NormalizedPhone == normalized) ||
                (c.Phone != null && EF.Functions.Like(c.Phone, $"%{mobileKey}")) ||
                (c.NormalizedPhone != null && EF.Functions.Like(c.NormalizedPhone, $"%{mobileKey}")),
                ct);

        return customer is null
            ? Error.NotFound("Customer.NotFound", "لم يُعثر على عميل بهذا الرقم")
            : CustomerMapper.ToDetail(customer);
    }
}

public sealed record GetCustomerProfileQuery(long Id) : IQuery<Result<CustomerProfileDto>>;

internal sealed class GetCustomerProfileQueryHandler(
    IUnitOfWork uow, IAccountingDataAccess accountingData, ICurrentUser user)
    : IQueryHandler<GetCustomerProfileQuery, Result<CustomerProfileDto>>
{
    private static IQueryable<SalesInvoice> CustomerInvoices(IUnitOfWork uow, long customerId) =>
        uow.Repository<SalesInvoice>().QueryNoTracking()
            .Where(i => i.CustomerId == customerId)
            .Where(i => !(i.Status == InvoiceStatus.Draft && i.InvoiceType == InvoiceType.Pos))
            .Where(i => i.Status != InvoiceStatus.Void);

    public async Task<Result<CustomerProfileDto>> HandleAsync(GetCustomerProfileQuery query, CancellationToken ct)
    {
        var customer = await uow.Repository<Customer>().QueryNoTracking()
            .FirstOrDefaultAsync(c => c.Id == query.Id, ct);
        if (customer is null)
            return Error.NotFound("Customer.NotFound", "العميل غير موجود");

        var branch = BranchResolver.Resolve(user, null);
        var branchId = branch.IsSuccess ? branch.Value : 0L;

        var notes = await uow.Repository<CustomerNote>().QueryNoTracking()
            .Where(n => n.CustomerId == query.Id)
            .OrderByDescending(n => n.IsPinned).ThenByDescending(n => n.CreatedAt)
            .Take(50)
            .Select(n => new CustomerNoteDto(n.Id, n.CustomerId, n.Content, n.IsPinned, n.CreatedAt, n.CreatedBy, n.UpdatedAt))
            .ToListAsync(ct);

        var totalNotes = await uow.Repository<CustomerNote>().QueryNoTracking()
            .CountAsync(n => n.CustomerId == query.Id, ct);

        var activities = await uow.Repository<CustomerActivity>().QueryNoTracking()
            .Where(a => a.CustomerId == query.Id)
            .OrderByDescending(a => a.CreatedAt)
            .Take(50)
            .Select(a => new CustomerActivityDto(a.Id, a.Type, a.Description, a.UserId, null, a.CreatedAt))
            .ToListAsync(ct);

        var totalActivities = await uow.Repository<CustomerActivity>().QueryNoTracking()
            .CountAsync(a => a.CustomerId == query.Id, ct);

        var invoiceBase = CustomerInvoices(uow, query.Id);
        var totalInvoices = await invoiceBase.CountAsync(ct);

        var totalWorkEvents = await CustomerWorkTimelineBuilder.CountAsync(uow, query.Id, ct);

        var today = AppDates.Today;
        var openRows = await invoiceBase
            .Where(i =>
                (i.PaymentStatus == InvoicePaymentStatus.Unpaid || i.PaymentStatus == InvoicePaymentStatus.Partial) &&
                i.Status != InvoiceStatus.Returned &&
                i.GrandTotal - i.PaidAmount > 0.01m)
            .Select(i => new { Balance = i.GrandTotal - i.PaidAmount, i.DueDate })
            .ToListAsync(ct);

        var openInvoicesBalance = openRows.Sum(r => r.Balance);
        var openInvoiceCount = openRows.Count;
        var overdueRows = openRows.Where(r => r.DueDate.HasValue && r.DueDate.Value < today).ToList();
        var overdueBalance = overdueRows.Sum(r => r.Balance);
        var overdueInvoiceCount = overdueRows.Count;

        var glBalance = branchId > 0
            ? await accountingData.GetCustomerBalanceAsync(query.Id, branchId, ct)
            : 0m;
        var availableCredit = Math.Max(0, customer.CreditLimit - glBalance);

        var lastInvoiceAt = await invoiceBase.MaxAsync(i => (DateTime?)i.CreatedAt, ct);
        var lastPaymentAt = await uow.Repository<Payment>().QueryNoTracking()
            .Where(p => p.CustomerId == query.Id && p.PaymentType == PaymentType.CustomerReceipt)
            .MaxAsync(p => (DateTime?)p.CreatedAt, ct);
        var lastVisitAt = await uow.Repository<Visit>().QueryNoTracking()
            .Where(v => v.CustomerId == query.Id)
            .MaxAsync(v => (DateTime?)v.CheckInAt, ct);

        DateTime? lastTransactionAt = null;
        foreach (var dt in new[] { lastInvoiceAt, lastPaymentAt, lastVisitAt })
        {
            if (dt.HasValue && (!lastTransactionAt.HasValue || dt.Value > lastTransactionAt.Value))
                lastTransactionAt = dt;
        }

        var receivables = new CustomerReceivablesSummaryDto(
            glBalance,
            availableCredit,
            openInvoicesBalance,
            openInvoiceCount,
            overdueBalance,
            overdueInvoiceCount,
            lastTransactionAt);

        return new CustomerProfileDto(
            CustomerMapper.ToDetail(customer),
            notes,
            activities,
            totalNotes,
            totalActivities,
            totalInvoices,
            totalWorkEvents,
            receivables);
    }
}

public sealed record ListCustomerNotesQuery(long CustomerId, PagedRequest Request) : IQuery<PagedResult<CustomerNoteDto>>;

internal sealed class ListCustomerNotesQueryHandler(IUnitOfWork uow)
    : IQueryHandler<ListCustomerNotesQuery, PagedResult<CustomerNoteDto>>
{
    public async Task<PagedResult<CustomerNoteDto>> HandleAsync(ListCustomerNotesQuery query, CancellationToken ct)
    {
        var q = uow.Repository<CustomerNote>().QueryNoTracking()
            .Where(n => n.CustomerId == query.CustomerId)
            .OrderByDescending(n => n.IsPinned).ThenByDescending(n => n.CreatedAt);

        var total = await q.LongCountAsync(ct);
        var items = await q.Skip(query.Request.Skip).Take(query.Request.SafePageSize)
            .Select(n => new CustomerNoteDto(n.Id, n.CustomerId, n.Content, n.IsPinned, n.CreatedAt, n.CreatedBy, n.UpdatedAt))
            .ToListAsync(ct);

        return new PagedResult<CustomerNoteDto>(items, query.Request.SafePage, query.Request.SafePageSize, total);
    }
}

public sealed record ListCustomerActivityQuery(long CustomerId, PagedRequest Request) : IQuery<PagedResult<CustomerActivityDto>>;

internal sealed class ListCustomerActivityQueryHandler(IUnitOfWork uow)
    : IQueryHandler<ListCustomerActivityQuery, PagedResult<CustomerActivityDto>>
{
    public async Task<PagedResult<CustomerActivityDto>> HandleAsync(ListCustomerActivityQuery query, CancellationToken ct)
    {
        var q = uow.Repository<CustomerActivity>().QueryNoTracking()
            .Where(a => a.CustomerId == query.CustomerId)
            .OrderByDescending(a => a.CreatedAt);

        var total = await q.LongCountAsync(ct);
        var items = await q.Skip(query.Request.Skip).Take(query.Request.SafePageSize)
            .Select(a => new CustomerActivityDto(a.Id, a.Type, a.Description, a.UserId, null, a.CreatedAt))
            .ToListAsync(ct);

        return new PagedResult<CustomerActivityDto>(items, query.Request.SafePage, query.Request.SafePageSize, total);
    }
}

public sealed record GetCustomerByIdQuery(long Id) : IQuery<Result<CustomerDetailDto>>;

internal sealed class GetCustomerByIdQueryHandler(IUnitOfWork uow)
    : IQueryHandler<GetCustomerByIdQuery, Result<CustomerDetailDto>>
{
    public async Task<Result<CustomerDetailDto>> HandleAsync(GetCustomerByIdQuery query, CancellationToken ct)
    {
        var customer = await uow.Repository<Customer>().QueryNoTracking()
            .FirstOrDefaultAsync(c => c.Id == query.Id, ct);
        return customer is null
            ? Error.NotFound("Customer.NotFound", "العميل غير موجود")
            : CustomerMapper.ToDetail(customer);
    }
}

public sealed record GetCustomerStatsQuery : IQuery<CustomerStatsDto>;

internal sealed class GetCustomerStatsQueryHandler(IUnitOfWork uow)
    : IQueryHandler<GetCustomerStatsQuery, CustomerStatsDto>
{
    public async Task<CustomerStatsDto> HandleAsync(GetCustomerStatsQuery query, CancellationToken ct)
    {
        var q = uow.Repository<Customer>().QueryNoTracking();
        var total = await q.CountAsync(ct);
        var individual = await q.CountAsync(c => c.Type == CustomerType.Individual, ct);
        var company = await q.CountAsync(c => c.Type == CustomerType.Company, ct);
        var balance = await q.SumAsync(c => c.Balance, ct);
        return new CustomerStatsDto(total, individual, company, balance);
    }
}
