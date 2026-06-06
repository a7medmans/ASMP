using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Domain.Common;
using ASMP.Application.Modules.Accounting.Dtos;
using ASMP.Domain.Accounting;
using ASMP.Domain.Customers;
using ASMP.Domain.Purchases;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Application.Modules.Accounting.Queries;

public sealed record ListAccountsQuery(PagedRequest Request, bool? ActiveOnly, byte? AccountTypeId)
    : IQuery<PagedResult<AccountListItemDto>>;

internal sealed class ListAccountsQueryHandler(IUnitOfWork uow, IAccountingDataAccess data)
    : IQueryHandler<ListAccountsQuery, PagedResult<AccountListItemDto>>
{
    public async Task<PagedResult<AccountListItemDto>> HandleAsync(ListAccountsQuery query, CancellationToken ct)
    {
        var q = uow.Repository<ChartOfAccount>().QueryNoTracking()
            .Include(a => a.AccountType)
            .AsQueryable();

        if (query.ActiveOnly == true) q = q.Where(a => a.IsActive);
        if (query.AccountTypeId.HasValue) q = q.Where(a => a.AccountTypeId == query.AccountTypeId);

        if (!string.IsNullOrWhiteSpace(query.Request.Search))
        {
            var s = query.Request.Search.Trim();
            q = q.Where(a => a.AccountCode.Contains(s) || a.Name.Contains(s) || (a.NameAr != null && a.NameAr.Contains(s)));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(a => a.AccountCode)
            .Skip((query.Request.Page - 1) * query.Request.PageSize)
            .Take(query.Request.PageSize)
            .Select(a => new
            {
                a.Id,
                a.PublicId,
                a.AccountCode,
                a.Name,
                a.NameAr,
                a.AccountTypeId,
                TypeCode = a.AccountType.Code,
                TypeName = a.AccountType.Name,
                a.AccountType.NormalBalance,
                a.ParentId,
                a.Level,
                a.IsPostable,
                a.IsSystem,
                a.IsActive,
                a.Description,
                a.CreatedAt,
            })
            .ToListAsync(ct);

        var dtos = new List<AccountListItemDto>();
        foreach (var a in items)
        {
            var bal = await GetAccountBalanceAsync(uow, a.Id, ct);
            var typeName = AccountTypeDisplay.LocalizedName(a.AccountTypeId, a.TypeName);
            dtos.Add(new(
                a.Id, a.PublicId, a.AccountCode, a.Name, a.NameAr,
                a.AccountTypeId, a.TypeCode, typeName, a.NormalBalance,
                a.ParentId, a.Level, a.IsPostable, a.IsSystem, a.IsActive,
                a.Description, a.CreatedAt, bal));
        }
        return new PagedResult<AccountListItemDto>(dtos, query.Request.SafePage, query.Request.SafePageSize, total);
    }

    internal static async Task<decimal> GetAccountBalanceAsync(IUnitOfWork uow, long accountId, CancellationToken ct)
    {
        var debit = await uow.Repository<JournalEntryLine>().QueryNoTracking()
            .Where(l => l.AccountId == accountId && l.JournalEntry.Status == JournalEntryStatus.Posted)
            .SumAsync(l => l.DebitAmount, ct);
        var credit = await uow.Repository<JournalEntryLine>().QueryNoTracking()
            .Where(l => l.AccountId == accountId && l.JournalEntry.Status == JournalEntryStatus.Posted)
            .SumAsync(l => l.CreditAmount, ct);
        return debit - credit;
    }
}

public sealed record GetAccountQuery(long Id) : IQuery<Result<AccountDetailDto>>;

internal sealed class GetAccountQueryHandler(IUnitOfWork uow)
    : IQueryHandler<GetAccountQuery, Result<AccountDetailDto>>
{
    public async Task<Result<AccountDetailDto>> HandleAsync(GetAccountQuery query, CancellationToken ct)
    {
        var a = await uow.Repository<ChartOfAccount>().QueryNoTracking()
            .Include(x => x.AccountType)
            .FirstOrDefaultAsync(x => x.Id == query.Id, ct);
        if (a is null) return Error.NotFound("Account.NotFound", "الحساب غير موجود");

        var bal = await ListAccountsQueryHandler.GetAccountBalanceAsync(uow, a.Id, ct);
        return new AccountDetailDto(a.Id, a.PublicId, a.AccountCode, a.Name, a.NameAr,
            a.AccountTypeId, a.AccountType.Name, a.ParentId, a.Level, a.IsPostable, a.IsSystem,
            a.IsActive, a.Description, bal);
    }
}

public sealed record ListJournalEntriesQuery(PagedRequest Request, long? BranchId, DateOnly? From, DateOnly? To, byte? Status)
    : IQuery<PagedResult<JournalEntryListItemDto>>;

internal sealed class ListJournalEntriesQueryHandler(IUnitOfWork uow, ICurrentUser user)
    : IQueryHandler<ListJournalEntriesQuery, PagedResult<JournalEntryListItemDto>>
{
    public async Task<PagedResult<JournalEntryListItemDto>> HandleAsync(ListJournalEntriesQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return new PagedResult<JournalEntryListItemDto>([], 1, 20, 0);

        var q = uow.Repository<JournalEntry>().QueryNoTracking()
            .Where(j => j.BranchId == branch.Value);

        if (query.From.HasValue) q = q.Where(j => j.EntryDate >= query.From);
        if (query.To.HasValue) q = q.Where(j => j.EntryDate <= query.To);
        if (query.Status.HasValue) q = q.Where(j => (byte)j.Status == query.Status);

        if (!string.IsNullOrWhiteSpace(query.Request.Search))
        {
            var s = query.Request.Search.Trim();
            q = q.Where(j => j.EntryNumber.Contains(s) || j.Description.Contains(s));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(j => j.EntryDate).ThenByDescending(j => j.Id)
            .Skip((query.Request.Page - 1) * query.Request.PageSize)
            .Take(query.Request.PageSize)
            .Select(j => new JournalEntryListItemDto(
                j.Id, j.EntryNumber, j.EntryDate, j.Description,
                j.ReferenceType, j.ReferenceId, (byte)j.Status,
                j.TotalDebit, j.TotalCredit, j.CreatedAt))
            .ToListAsync(ct);

        return new PagedResult<JournalEntryListItemDto>(items, query.Request.SafePage, query.Request.SafePageSize, total);
    }
}

public sealed record GetJournalEntryQuery(long Id) : IQuery<Result<JournalEntryDetailDto>>;

internal sealed class GetJournalEntryQueryHandler(IUnitOfWork uow)
    : IQueryHandler<GetJournalEntryQuery, Result<JournalEntryDetailDto>>
{
    public async Task<Result<JournalEntryDetailDto>> HandleAsync(GetJournalEntryQuery query, CancellationToken ct)
    {
        var j = await uow.Repository<JournalEntry>().QueryNoTracking()
            .Include(x => x.Lines).ThenInclude(l => l.Account)
            .FirstOrDefaultAsync(x => x.Id == query.Id, ct);
        if (j is null) return Error.NotFound("Journal.NotFound", "القيد غير موجود");

        var lines = j.Lines.OrderBy(l => l.LineNumber).Select(l => new JournalLineDto(
            l.Id, l.LineNumber, l.AccountId, l.Account.AccountCode,
            AccountDisplay.Name(l.Account.Name, l.Account.NameAr),
            AccountDisplay.LineDescription(l.Description),
            l.DebitAmount, l.CreditAmount, l.CustomerId, l.SupplierId)).ToList();

        return new JournalEntryDetailDto(j.Id, j.PublicId, j.EntryNumber, j.EntryDate, j.Description,
            j.ReferenceType, j.ReferenceId, (byte)j.Status, j.TotalDebit, j.TotalCredit,
            j.PostedAt, lines);
    }
}

public sealed record GetGeneralLedgerQuery(long? BranchId, DateOnly From, DateOnly To, long? AccountId)
    : IQuery<Result<GeneralLedgerResultDto>>;

internal sealed class GetGeneralLedgerQueryHandler(IAccountingDataAccess data, ICurrentUser user)
    : IQueryHandler<GetGeneralLedgerQuery, Result<GeneralLedgerResultDto>>
{
    public async Task<Result<GeneralLedgerResultDto>> HandleAsync(GetGeneralLedgerQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;
        return await data.GetGeneralLedgerAsync(branch.Value, query.From, query.To, query.AccountId, ct);
    }
}

public sealed record GetTrialBalanceQuery(long? BranchId, DateOnly? AsOf)
    : IQuery<Result<TrialBalanceResultDto>>;

internal sealed class GetTrialBalanceQueryHandler(IAccountingDataAccess data, ICurrentUser user)
    : IQueryHandler<GetTrialBalanceQuery, Result<TrialBalanceResultDto>>
{
    public async Task<Result<TrialBalanceResultDto>> HandleAsync(GetTrialBalanceQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;
        var asOf = query.AsOf ?? DateOnly.FromDateTime(DateTime.UtcNow);
        return await data.GetTrialBalanceAsync(branch.Value, asOf, ct);
    }
}

public sealed record GetProfitAndLossQuery(long? BranchId, DateOnly From, DateOnly To)
    : IQuery<Result<ProfitAndLossResultDto>>;

internal sealed class GetProfitAndLossQueryHandler(IAccountingDataAccess data, ICurrentUser user)
    : IQueryHandler<GetProfitAndLossQuery, Result<ProfitAndLossResultDto>>
{
    public async Task<Result<ProfitAndLossResultDto>> HandleAsync(GetProfitAndLossQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;
        return await data.GetProfitAndLossAsync(branch.Value, query.From, query.To, ct);
    }
}

public sealed record GetFinancialSummaryQuery(long? BranchId, DateOnly? AsOf)
    : IQuery<Result<FinancialSummaryDto>>;

internal sealed class GetFinancialSummaryQueryHandler(IAccountingDataAccess data, ICurrentUser user)
    : IQueryHandler<GetFinancialSummaryQuery, Result<FinancialSummaryDto>>
{
    public async Task<Result<FinancialSummaryDto>> HandleAsync(GetFinancialSummaryQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;
        var asOf = query.AsOf ?? DateOnly.FromDateTime(DateTime.UtcNow);
        return await data.GetFinancialSummaryAsync(branch.Value, asOf, ct);
    }
}

public sealed record GetDailyProfitTrendQuery(long? BranchId, DateOnly From, DateOnly To)
    : IQuery<Result<DailyProfitTrendResultDto>>;

internal sealed class GetDailyProfitTrendQueryHandler(IAccountingDataAccess data, ICurrentUser user)
    : IQueryHandler<GetDailyProfitTrendQuery, Result<DailyProfitTrendResultDto>>
{
    public async Task<Result<DailyProfitTrendResultDto>> HandleAsync(GetDailyProfitTrendQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;
        return await data.GetDailyProfitTrendAsync(branch.Value, query.From, query.To, ct);
    }
}

public sealed record ListExpensesQuery(
    PagedRequest Request,
    long? BranchId,
    byte? Status,
    DateOnly? From,
    DateOnly? To)
    : IQuery<PagedResult<ExpenseListItemDto>>;

internal sealed class ListExpensesQueryHandler(IUnitOfWork uow, ICurrentUser user)
    : IQueryHandler<ListExpensesQuery, PagedResult<ExpenseListItemDto>>
{
    public async Task<PagedResult<ExpenseListItemDto>> HandleAsync(ListExpensesQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return new PagedResult<ExpenseListItemDto>([], 1, 20, 0);

        var q = uow.Repository<Expense>().QueryNoTracking()
            .Include(e => e.Category)
            .Where(e => e.BranchId == branch.Value);

        if (query.From.HasValue) q = q.Where(e => e.ExpenseDate >= query.From);
        if (query.To.HasValue) q = q.Where(e => e.ExpenseDate <= query.To);
        if (query.Status.HasValue) q = q.Where(e => (byte)e.Status == query.Status);

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(e => e.ExpenseDate)
            .Skip((query.Request.Page - 1) * query.Request.PageSize)
            .Take(query.Request.PageSize)
            .Select(e => new ExpenseListItemDto(
                e.Id,
                e.ExpenseNumber,
                e.ExpenseDate,
                e.Category.NameAr != null && e.Category.NameAr != "" ? e.Category.NameAr : e.Category.Name,
                e.Amount,
                e.TaxAmount,
                e.Amount + e.TaxAmount,
                (byte)e.Status,
                e.Description))
            .ToListAsync(ct);

        return new PagedResult<ExpenseListItemDto>(items, query.Request.SafePage, query.Request.SafePageSize, total);
    }
}

public sealed record ListExpenseCategoriesQuery() : IQuery<IReadOnlyList<ExpenseCategoryDto>>;

internal sealed class ListExpenseCategoriesQueryHandler(IAccountingDataAccess data)
    : IQueryHandler<ListExpenseCategoriesQuery, IReadOnlyList<ExpenseCategoryDto>>
{
    public async Task<IReadOnlyList<ExpenseCategoryDto>> HandleAsync(ListExpenseCategoriesQuery query, CancellationToken ct)
    {
        var items = await data.ListExpenseCategoriesAsync(ct);
        return items.Select(c => new ExpenseCategoryDto(c.Id, c.Code, c.Name, c.NameAr, c.AccountId, c.IsActive)).ToList();
    }
}

public sealed record GetCustomerGlBalanceQuery(long CustomerId, long? BranchId) : IQuery<Result<decimal>>;

internal sealed class GetCustomerGlBalanceQueryHandler(IAccountingDataAccess data, ICurrentUser user)
    : IQueryHandler<GetCustomerGlBalanceQuery, Result<decimal>>
{
    public async Task<Result<decimal>> HandleAsync(GetCustomerGlBalanceQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;
        return await data.GetCustomerBalanceAsync(query.CustomerId, branch.Value, ct);
    }
}

public sealed record GetSupplierGlBalanceQuery(long SupplierId, long? BranchId) : IQuery<Result<decimal>>;

internal sealed class GetSupplierGlBalanceQueryHandler(IAccountingDataAccess data, ICurrentUser user)
    : IQueryHandler<GetSupplierGlBalanceQuery, Result<decimal>>
{
    public async Task<Result<decimal>> HandleAsync(GetSupplierGlBalanceQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;
        return await data.GetSupplierBalanceFromGlAsync(query.SupplierId, branch.Value, ct);
    }
}

public sealed record ListAccountTypesQuery() : IQuery<IReadOnlyList<(byte Id, string Code, string Name)>>;

internal sealed class ListAccountTypesQueryHandler(IAccountingDataAccess data)
    : IQueryHandler<ListAccountTypesQuery, IReadOnlyList<(byte Id, string Code, string Name)>>
{
    public Task<IReadOnlyList<(byte Id, string Code, string Name)>> HandleAsync(ListAccountTypesQuery query, CancellationToken ct) =>
        data.ListAccountTypesAsync(ct);
}
