using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Accounting.Dtos;
using ASMP.Application.Modules.Sales.Dtos;
using ASMP.Domain.Accounting;
using ASMP.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ASMP.Application.Modules.Accounting.Queries;

public sealed record ExportIncomeStatementQuery(long? BranchId, DateOnly? From, DateOnly? To)
    : IQuery<Result<AccountingExportFileDto>>;

public sealed record ExportPeriodComparisonQuery(
    long? BranchId,
    DateOnly? From,
    DateOnly? To,
    DateOnly? PriorFrom,
    DateOnly? PriorTo) : IQuery<Result<AccountingExportFileDto>>;

public sealed record ExportFinancialPositionQuery(
    long? BranchId,
    DateOnly? AsOf,
    DateOnly? From,
    DateOnly? To) : IQuery<Result<AccountingExportFileDto>>;

internal sealed class ExportIncomeStatementQueryHandler(
    IAccountingDataAccess data,
    IAccountingExportBuilder exportBuilder,
    IPosDataAccess posData,
    ICurrentUser user,
    IOptions<OrganizationOptions> organizationOptions)
    : IQueryHandler<ExportIncomeStatementQuery, Result<AccountingExportFileDto>>
{
    public async Task<Result<AccountingExportFileDto>> HandleAsync(ExportIncomeStatementQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;

        var (from, to) = AccountingPeriodHelper.DefaultRange(query.From, query.To);
        var branchName = await posData.GetBranchDisplayNameAsync(branch.Value, ct);
        var pl = await data.GetProfitAndLossAsync(branch.Value, from, to, ct);
        var categories = await data.GetExpenseCategoryTotalsAsync(branch.Value, from, to, ct);

        var package = AccountingExportPackageFactory.BuildPackage(
            organizationOptions.Value,
            user.Username,
            "قائمة الدخل",
            branchName,
            from,
            to,
            null,
            pl,
            categories,
            null,
            null);

        var stamp = from.ToString("yyyyMMdd");
        return new AccountingExportFileDto(
            exportBuilder.BuildIncomeStatementWorkbook(package),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"income-statement-{stamp}.xlsx");
    }
}

internal sealed class ExportPeriodComparisonQueryHandler(
    IAccountingDataAccess data,
    IAccountingExportBuilder exportBuilder,
    IPosDataAccess posData,
    ICurrentUser user,
    IOptions<OrganizationOptions> organizationOptions)
    : IQueryHandler<ExportPeriodComparisonQuery, Result<AccountingExportFileDto>>
{
    public async Task<Result<AccountingExportFileDto>> HandleAsync(ExportPeriodComparisonQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;

        var (from, to) = AccountingPeriodHelper.DefaultRange(query.From, query.To);
        var (priorFrom, priorTo) = query.PriorFrom.HasValue && query.PriorTo.HasValue
            ? (query.PriorFrom.Value, query.PriorTo.Value)
            : AccountingPeriodHelper.PreviousPeriod(from, to);

        var branchName = await posData.GetBranchDisplayNameAsync(branch.Value, ct);
        var plCurrent = await data.GetProfitAndLossAsync(branch.Value, from, to, ct);
        var plPrior = await data.GetProfitAndLossAsync(branch.Value, priorFrom, priorTo, ct);

        var package = AccountingExportPackageFactory.BuildPackage(
            organizationOptions.Value,
            user.Username,
            "مقارنة قائمة الدخل",
            branchName,
            from,
            to,
            null,
            plCurrent,
            [],
            null,
            plPrior);

        var stamp = from.ToString("yyyyMMdd");
        return new AccountingExportFileDto(
            exportBuilder.BuildPeriodComparisonWorkbook(package),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"pl-comparison-{stamp}.xlsx");
    }
}

internal sealed class ExportFinancialPositionQueryHandler(
    IAccountingDataAccess data,
    IAccountingExportBuilder exportBuilder,
    IPosDataAccess posData,
    ICurrentUser user,
    IOptions<OrganizationOptions> organizationOptions)
    : IQueryHandler<ExportFinancialPositionQuery, Result<AccountingExportFileDto>>
{
    public async Task<Result<AccountingExportFileDto>> HandleAsync(ExportFinancialPositionQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;

        var (from, to) = AccountingPeriodHelper.DefaultRange(query.From, query.To);
        var asOf = query.AsOf ?? to;

        var branchName = await posData.GetBranchDisplayNameAsync(branch.Value, ct);
        var tb = await data.GetTrialBalanceAsync(branch.Value, asOf, ct);
        var pl = await data.GetProfitAndLossAsync(branch.Value, from, to, ct);

        var package = AccountingExportPackageFactory.BuildPackage(
            organizationOptions.Value,
            user.Username,
            "المركز المالي",
            branchName,
            from,
            to,
            asOf,
            pl,
            [],
            tb,
            null);

        var stamp = asOf.ToString("yyyyMMdd");
        return new AccountingExportFileDto(
            exportBuilder.BuildFinancialPositionWorkbook(package),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"financial-position-{stamp}.xlsx");
    }
}

public sealed record ExportJournalAuditQuery(
    long? BranchId,
    DateOnly? From,
    DateOnly? To,
    byte? Status,
    string? Search) : IQuery<Result<AccountingExportFileDto>>;

public sealed record ExportTrialBalanceQuery(long? BranchId, DateOnly? AsOf)
    : IQuery<Result<AccountingExportFileDto>>;

internal sealed class ExportJournalAuditQueryHandler(
    IUnitOfWork uow,
    IAccountingExportBuilder exportBuilder,
    IPosDataAccess posData,
    ICurrentUser user,
    IOptions<OrganizationOptions> organizationOptions)
    : IQueryHandler<ExportJournalAuditQuery, Result<AccountingExportFileDto>>
{
    private const int MaxEntries = 5000;

    public async Task<Result<AccountingExportFileDto>> HandleAsync(ExportJournalAuditQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;

        var (from, to) = AccountingPeriodHelper.DefaultRange(query.From, query.To);

        var q = uow.Repository<JournalEntry>().QueryNoTracking()
            .Where(j => j.BranchId == branch.Value && j.EntryDate >= from && j.EntryDate <= to);

        if (query.Status.HasValue)
            q = q.Where(j => (byte)j.Status == query.Status);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(j => j.EntryNumber.Contains(s) || j.Description.Contains(s));
        }

        var count = await q.CountAsync(ct);
        if (count > MaxEntries)
            return Error.Validation("Journal.Export.TooMany", $"عدد القيود ({count}) يتجاوز الحد ({MaxEntries}) — ضيّق الفترة أو الفلتر");

        var raw = await q
            .Include(j => j.Lines)
            .ThenInclude(l => l.Account)
            .OrderBy(j => j.EntryDate)
            .ThenBy(j => j.EntryNumber)
            .ToListAsync(ct);

        var entries = raw.Select(j => new JournalAuditExportEntryDto(
            j.Id,
            j.EntryNumber,
            j.EntryDate,
            j.CreatedAt,
            j.PostedAt,
            (byte)j.Status,
            j.ReferenceType,
            j.ReferenceId,
            j.Description,
            j.TotalDebit,
            j.TotalCredit,
            j.Lines.OrderBy(l => l.LineNumber).Select(l => new JournalLineDto(
                l.Id,
                l.LineNumber,
                l.AccountId,
                l.Account.AccountCode,
                AccountDisplay.Name(l.Account.Name, l.Account.NameAr),
                AccountDisplay.LineDescription(l.Description),
                l.DebitAmount,
                l.CreditAmount,
                l.CustomerId,
                l.SupplierId)).ToList()))
            .ToList();

        var statusLabel = query.Status.HasValue
            ? AccountingJournalLabels.Status(query.Status.Value)
            : "جميع الحالات";
        var filtersNote = $"الحالة: {statusLabel}";
        if (!string.IsNullOrWhiteSpace(query.Search))
            filtersNote += $" · بحث: {query.Search.Trim()}";

        var branchName = await posData.GetBranchDisplayNameAsync(branch.Value, ct);
        var org = organizationOptions.Value;
        var package = new JournalAuditExportPackageDto(
            new SalesReportExportContextDto(
                org.NameAr,
                org.LogoUrl,
                "دفتر قيود اليومية — تقرير مراجعة",
                user.Username,
                AppDates.NowLocal),
            branchName,
            from,
            to,
            filtersNote,
            entries);

        var stamp = from.ToString("yyyyMMdd");
        return new AccountingExportFileDto(
            exportBuilder.BuildJournalAuditWorkbook(package),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"journal-audit-{stamp}.xlsx");
    }
}

internal sealed class ExportTrialBalanceQueryHandler(
    IAccountingDataAccess data,
    IAccountingExportBuilder exportBuilder,
    IPosDataAccess posData,
    ICurrentUser user,
    IOptions<OrganizationOptions> organizationOptions)
    : IQueryHandler<ExportTrialBalanceQuery, Result<AccountingExportFileDto>>
{
    public async Task<Result<AccountingExportFileDto>> HandleAsync(ExportTrialBalanceQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;

        var asOf = query.AsOf ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var tb = await data.GetTrialBalanceAsync(branch.Value, asOf, ct);
        var branchName = await posData.GetBranchDisplayNameAsync(branch.Value, ct);
        var org = organizationOptions.Value;

        var package = new TrialBalanceExportPackageDto(
            new SalesReportExportContextDto(
                org.NameAr,
                org.LogoUrl,
                "ميزان المراجعة",
                user.Username,
                AppDates.NowLocal),
            branchName,
            tb);

        return new AccountingExportFileDto(
            exportBuilder.BuildTrialBalanceWorkbook(package),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"trial-balance-{asOf:yyyyMMdd}.xlsx");
    }
}

public sealed record ExportExpenseRegisterQuery(
    long? BranchId,
    DateOnly? From,
    DateOnly? To,
    byte? Status,
    string Format = "xlsx") : IQuery<Result<AccountingExportFileDto>>;

public sealed record ExportGeneralLedgerQuery(
    long? BranchId,
    DateOnly? From,
    DateOnly? To,
    long? AccountId,
    string Format = "xlsx") : IQuery<Result<AccountingExportFileDto>>;

public sealed record ExportChartOfAccountsQuery(
    long? BranchId,
    string Format = "xlsx") : IQuery<Result<AccountingExportFileDto>>;

internal sealed class ExportExpenseRegisterQueryHandler(
    IUnitOfWork uow,
    IAccountingExportBuilder exportBuilder,
    IPosDataAccess posData,
    ICurrentUser user,
    IOptions<OrganizationOptions> organizationOptions)
    : IQueryHandler<ExportExpenseRegisterQuery, Result<AccountingExportFileDto>>
{
    private const int MaxRows = 10_000;

    public async Task<Result<AccountingExportFileDto>> HandleAsync(ExportExpenseRegisterQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;

        var (from, to) = AccountingPeriodHelper.DefaultRange(query.From, query.To);

        var q = uow.Repository<Expense>().QueryNoTracking()
            .Where(e => e.BranchId == branch.Value && e.ExpenseDate >= from && e.ExpenseDate <= to);

        if (query.Status.HasValue)
            q = q.Where(e => (byte)e.Status == query.Status);

        var count = await q.CountAsync(ct);
        if (count > MaxRows)
            return Error.Validation(
                "Expense.Export.TooMany",
                $"عدد المصروفات ({count}) يتجاوز الحد ({MaxRows}) — ضيّق الفترة أو الفلتر");

        var expenses = await q
            .Include(e => e.Category)
            .OrderBy(e => e.ExpenseDate)
            .ThenBy(e => e.ExpenseNumber)
            .ToListAsync(ct);

        var paymentMethods = await posData.ListPaymentMethodsAsync(ct);
        var paymentMethodNames = paymentMethods.ToDictionary(m => m.Id, m => m.NameAr ?? m.Name);

        var lines = expenses.Select(e =>
        {
            string? payName = null;
            if (e.PaymentMethodId.HasValue &&
                paymentMethodNames.TryGetValue(e.PaymentMethodId.Value, out var name))
                payName = name;

            return new ExpenseRegisterExportLineDto(
                e.ExpenseDate,
                e.ExpenseNumber,
                ExpenseCategoryDisplayName.Choose(e.Category.Name, e.Category.NameAr),
                e.Description,
                e.VendorName,
                payName,
                e.Amount,
                e.TaxAmount,
                e.Amount + e.TaxAmount);
        }).ToList();

        var categoryTotals = lines
            .GroupBy(l => l.CategoryName)
            .Select(g => new ExpenseRegisterCategoryTotalDto(
                g.Key,
                g.Sum(x => x.TotalAmount),
                g.Count()))
            .OrderBy(c => c.CategoryName)
            .ToList();

        var grandTotal = lines.Sum(l => l.TotalAmount);
        var statusLabel = query.Status.HasValue
            ? ExpenseStatusLabels.Label(query.Status.Value)
            : "جميع الحالات";
        var filtersNote = $"الحالة: {statusLabel}";

        var branchName = await posData.GetBranchDisplayNameAsync(branch.Value, ct);
        var org = organizationOptions.Value;
        var package = new ExpenseRegisterExportPackageDto(
            new SalesReportExportContextDto(
                org.NameAr,
                org.LogoUrl,
                "سجل المصروفات",
                user.Username,
                AppDates.NowLocal),
            branchName,
            from,
            to,
            filtersNote,
            lines,
            categoryTotals,
            lines.Count,
            grandTotal);

        var stamp = $"{from:yyyyMMdd}-{to:yyyyMMdd}";
        if (string.Equals(query.Format, "pdf", StringComparison.OrdinalIgnoreCase))
        {
            return new AccountingExportFileDto(
                exportBuilder.BuildExpenseRegisterPdfHtml(package),
                "text/html; charset=utf-8",
                $"expense-register-{stamp}.html");
        }

        return new AccountingExportFileDto(
            exportBuilder.BuildExpenseRegisterWorkbook(package),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"expense-register-{stamp}.xlsx");
    }
}

internal static class AccountingExportPackageFactory
{
    internal static AccountingReportExportPackageDto BuildPackage(
        OrganizationOptions org,
        string? username,
        string reportTitle,
        string branchName,
        DateOnly from,
        DateOnly to,
        DateOnly? asOf,
        ProfitAndLossResultDto profitAndLoss,
        IReadOnlyList<ExpenseCategoryPeriodTotalDto> expenseCategories,
        TrialBalanceResultDto? trialBalance,
        ProfitAndLossResultDto? priorProfitAndLoss) =>
        new(
            new SalesReportExportContextDto(
                org.NameAr,
                org.LogoUrl,
                reportTitle,
                username,
                AppDates.NowLocal),
            branchName,
            from,
            to,
            asOf,
            profitAndLoss,
            expenseCategories,
            trialBalance,
            priorProfitAndLoss);
}

internal sealed class ExportGeneralLedgerQueryHandler(
    IAccountingDataAccess data,
    IAccountingExportBuilder exportBuilder,
    IPosDataAccess posData,
    ICurrentUser user,
    IOptions<OrganizationOptions> organizationOptions)
    : IQueryHandler<ExportGeneralLedgerQuery, Result<AccountingExportFileDto>>
{
    public async Task<Result<AccountingExportFileDto>> HandleAsync(ExportGeneralLedgerQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;

        var (from, to) = AccountingPeriodHelper.DefaultRange(query.From, query.To);
        var ledger = await data.GetGeneralLedgerAsync(branch.Value, from, to, query.AccountId, ct);

        var branchName = await posData.GetBranchDisplayNameAsync(branch.Value, ct);
        var org = organizationOptions.Value;

        var filtersNote = query.AccountId.HasValue ? $"حساب: #{query.AccountId.Value}" : "جميع الحسابات ذات حركة في الفترة";
        var package = new GeneralLedgerExportPackageDto(
            new SalesReportExportContextDto(
                org.NameAr,
                org.LogoUrl,
                "دفتر الأستاذ العام — ملخص الحسابات",
                user.Username,
                AppDates.NowLocal),
            branchName,
            from,
            to,
            filtersNote,
            ledger.Accounts);

        var stamp = $"{from:yyyyMMdd}-{to:yyyyMMdd}";
        if (string.Equals(query.Format, "pdf", StringComparison.OrdinalIgnoreCase))
        {
            return new AccountingExportFileDto(
                exportBuilder.BuildGeneralLedgerPdfHtml(package),
                "text/html; charset=utf-8",
                $"general-ledger-{stamp}.html");
        }
        return new AccountingExportFileDto(
            exportBuilder.BuildGeneralLedgerWorkbook(package),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"general-ledger-{stamp}.xlsx");
    }
}

internal sealed class ExportChartOfAccountsQueryHandler(
    IUnitOfWork uow,
    IAccountingExportBuilder exportBuilder,
    IPosDataAccess posData,
    ICurrentUser user,
    IOptions<OrganizationOptions> organizationOptions)
    : IQueryHandler<ExportChartOfAccountsQuery, Result<AccountingExportFileDto>>
{
    public async Task<Result<AccountingExportFileDto>> HandleAsync(ExportChartOfAccountsQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;

        var accounts = await uow.Repository<ChartOfAccount>().QueryNoTracking()
            .Include(a => a.AccountType)
            .OrderBy(a => a.AccountCode)
            .Select(a => new
            {
                a.Id,
                a.PublicId,
                a.AccountCode,
                a.Name,
                a.NameAr,
                a.AccountTypeId,
                AccountTypeName = a.AccountType.Name,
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

        var accountIds = accounts.Select(a => a.Id).ToList();
        var balances = await uow.Repository<JournalEntryLine>().QueryNoTracking()
            .Where(l => accountIds.Contains(l.AccountId) && l.JournalEntry.Status == JournalEntryStatus.Posted)
            .GroupBy(l => l.AccountId)
            .Select(g => new { AccountId = g.Key, Debit = g.Sum(x => x.DebitAmount), Credit = g.Sum(x => x.CreditAmount) })
            .ToDictionaryAsync(x => x.AccountId, x => x.Debit - x.Credit, ct);

        var codeById = accounts.ToDictionary(a => a.Id, a => a.AccountCode);
        var nameById = accounts.ToDictionary(a => a.Id, a => a.NameAr ?? a.Name);

        var lines = accounts.Select(a =>
        {
            var typeName = AccountTypeDisplay.LocalizedName(a.AccountTypeId, a.AccountTypeName);
            var parentCode = a.ParentId.HasValue && codeById.TryGetValue(a.ParentId.Value, out var pc) ? pc : null;
            var parentName = a.ParentId.HasValue && nameById.TryGetValue(a.ParentId.Value, out var pn) ? pn : null;
            var bal = balances.TryGetValue(a.Id, out var b) ? b : 0m;
            return new ChartOfAccountsExportLineDto(
                a.Id,
                a.PublicId,
                a.AccountCode,
                a.Name,
                a.NameAr,
                a.AccountTypeId,
                typeName,
                a.NormalBalance.ToString(),
                a.ParentId,
                parentCode,
                parentName,
                a.Level,
                a.IsPostable,
                a.IsSystem,
                a.IsActive,
                a.Description,
                a.CreatedAt,
                bal);
        }).ToList();

        var branchName = await posData.GetBranchDisplayNameAsync(branch.Value, ct);
        var org = organizationOptions.Value;
        var asOf = AppDates.Today;
        var package = new ChartOfAccountsExportPackageDto(
            new SalesReportExportContextDto(
                org.NameAr,
                org.LogoUrl,
                "دليل الحسابات الكامل",
                user.Username,
                AppDates.NowLocal),
            branchName,
            asOf,
            "كل الحسابات",
            lines);

        var stamp = $"{asOf:yyyyMMdd}";
        if (string.Equals(query.Format, "pdf", StringComparison.OrdinalIgnoreCase))
        {
            return new AccountingExportFileDto(
                exportBuilder.BuildChartOfAccountsPdfHtml(package),
                "text/html; charset=utf-8",
                $"chart-of-accounts-{stamp}.html");
        }

        return new AccountingExportFileDto(
            exportBuilder.BuildChartOfAccountsWorkbook(package),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"chart-of-accounts-{stamp}.xlsx");
    }
}
