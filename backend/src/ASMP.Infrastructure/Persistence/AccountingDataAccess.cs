using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Modules.Accounting.Dtos;
using ASMP.Domain.Accounting;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Infrastructure.Persistence;

internal sealed class AccountingDataAccess(AsmpDbContext db) : IAccountingDataAccess
{
    public async Task<ExpenseCategoryInfo?> GetExpenseCategoryAsync(long id, CancellationToken ct) =>
        await db.ExpenseCategories.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new ExpenseCategoryInfo(c.Id, c.Code, c.Name, c.NameAr, c.AccountId, c.IsActive))
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<ExpenseCategoryInfo>> ListExpenseCategoriesAsync(CancellationToken ct) =>
        await db.ExpenseCategories.AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Code)
            .Select(c => new ExpenseCategoryInfo(c.Id, c.Code, c.Name, c.NameAr, c.AccountId, c.IsActive))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<(byte Id, string Code, string Name)>> ListAccountTypesAsync(CancellationToken ct)
    {
        var rows = await db.AccountTypes.AsNoTracking()
            .OrderBy(t => t.SortOrder)
            .Select(t => new { t.Id, t.Code, t.Name })
            .ToListAsync(ct);
        return rows
            .Select(t => (t.Id, t.Code, Application.Modules.Accounting.AccountTypeDisplay.LocalizedName(t.Id, t.Name)))
            .ToList();
    }

    public Task<bool> AccountCodeExistsAsync(string code, long? excludeId, CancellationToken ct) =>
        db.ChartOfAccounts.AnyAsync(a => a.AccountCode == code && (!excludeId.HasValue || a.Id != excludeId), ct);

    public Task<long?> GetAccountIdByCodeAsync(string code, CancellationToken ct) =>
        db.ChartOfAccounts.Where(a => a.AccountCode == code).Select(a => (long?)a.Id).FirstOrDefaultAsync(ct);

    public async Task<Dictionary<string, long>> GetAccountIdsByCodesAsync(IEnumerable<string> codes, CancellationToken ct)
    {
        var list = codes.ToList();
        return await db.ChartOfAccounts.AsNoTracking()
            .Where(a => list.Contains(a.AccountCode))
            .ToDictionaryAsync(a => a.AccountCode, a => a.Id, ct);
    }

    public async Task<string> NextJournalEntryNumberAsync(long branchId, CancellationToken ct)
    {
        var prefix = $"JE-{branchId}-";
        var last = await db.JournalEntries.AsNoTracking()
            .Where(j => j.BranchId == branchId && j.EntryNumber.StartsWith(prefix))
            .OrderByDescending(j => j.EntryNumber)
            .Select(j => j.EntryNumber)
            .FirstOrDefaultAsync(ct);
        var seq = 1;
        if (last is not null && int.TryParse(last[(prefix.Length)..], out var n))
            seq = n + 1;
        return $"{prefix}{seq:D6}";
    }

    public async Task<string> NextExpenseNumberAsync(long branchId, CancellationToken ct)
    {
        var prefix = $"EXP-{branchId}-";
        var last = await db.Expenses.AsNoTracking()
            .Where(e => e.BranchId == branchId && e.ExpenseNumber.StartsWith(prefix))
            .OrderByDescending(e => e.ExpenseNumber)
            .Select(e => e.ExpenseNumber)
            .FirstOrDefaultAsync(ct);
        var seq = 1;
        if (last is not null && int.TryParse(last[(prefix.Length)..], out var n))
            seq = n + 1;
        return $"{prefix}{seq:D6}";
    }

    public Task<long?> FindJournalByIdempotencyAsync(string key, CancellationToken ct) =>
        db.JournalEntries.AsNoTracking()
            .Where(j => j.IdempotencyKey == key && j.Status == JournalEntryStatus.Posted)
            .Select(j => (long?)j.Id)
            .FirstOrDefaultAsync(ct);

    public async Task<GeneralLedgerResultDto> GetGeneralLedgerAsync(
        long branchId, DateOnly from, DateOnly to, long? accountId, CancellationToken ct)
    {
        var query = db.JournalEntryLines.AsNoTracking()
            .Where(l => l.JournalEntry.BranchId == branchId
                && l.JournalEntry.Status == JournalEntryStatus.Posted
                && l.JournalEntry.EntryDate >= from
                && l.JournalEntry.EntryDate <= to);

        if (accountId.HasValue)
            query = query.Where(l => l.AccountId == accountId.Value);

        // تجميع في SQL ثم تسمية عربية في الذاكرة — تجنّب تعبير NameAr داخل Select (لا يترجم في EF)
        var rows = await query
            .GroupBy(l => new
            {
                l.AccountId,
                l.Account.AccountCode,
                l.Account.Name,
                l.Account.NameAr,
                l.Account.AccountTypeId,
            })
            .Select(g => new
            {
                g.Key.AccountId,
                g.Key.AccountCode,
                g.Key.Name,
                g.Key.NameAr,
                g.Key.AccountTypeId,
                PeriodDebit = g.Sum(x => x.DebitAmount),
                PeriodCredit = g.Sum(x => x.CreditAmount),
            })
            .OrderBy(x => x.AccountCode)
            .ToListAsync(ct);

        var grouped = rows.Select(x =>
        {
            var periodDebit = x.PeriodDebit;
            var periodCredit = x.PeriodCredit;
            return new GlAccountMovementDto(
                x.AccountId,
                x.AccountCode,
                !string.IsNullOrWhiteSpace(x.NameAr) ? x.NameAr : x.Name,
                x.AccountTypeId,
                0,
                0,
                periodDebit,
                periodCredit,
                periodDebit,
                periodCredit,
                periodDebit - periodCredit);
        }).ToList();

        return new GeneralLedgerResultDto(from, to, grouped);
    }

    public async Task<TrialBalanceResultDto> GetTrialBalanceAsync(long branchId, DateOnly asOf, CancellationToken ct)
    {
        var lines = await db.JournalEntryLines.AsNoTracking()
            .Where(l => l.JournalEntry.BranchId == branchId
                && l.JournalEntry.Status == JournalEntryStatus.Posted
                && l.JournalEntry.EntryDate <= asOf
                && l.Account.IsPostable && l.Account.IsActive)
            .GroupBy(l => new { l.AccountId, l.Account.AccountCode, l.Account.Name, l.Account.NameAr, l.Account.AccountTypeId })
            .Select(g => new
            {
                g.Key.AccountId,
                g.Key.AccountCode,
                Name = g.Key.NameAr != null && g.Key.NameAr != "" ? g.Key.NameAr : g.Key.Name,
                g.Key.AccountTypeId,
                Debit = g.Sum(x => x.DebitAmount),
                Credit = g.Sum(x => x.CreditAmount),
            })
            .OrderBy(x => x.AccountCode)
            .ToListAsync(ct);

        var result = lines.Select(x => new TrialBalanceLineDto(
            x.AccountId, x.AccountCode, x.Name, x.AccountTypeId,
            x.Debit, x.Credit, x.Debit - x.Credit)).ToList();

        return new TrialBalanceResultDto(asOf, result);
    }

    public async Task<ProfitAndLossResultDto> GetProfitAndLossAsync(
        long branchId, DateOnly from, DateOnly to, CancellationToken ct)
    {
        var typeIds = new[] { (byte)4, (byte)5, (byte)6 };
        var lines = await db.JournalEntryLines.AsNoTracking()
            .Where(l => l.JournalEntry.BranchId == branchId
                && l.JournalEntry.Status == JournalEntryStatus.Posted
                && l.JournalEntry.EntryDate >= from
                && l.JournalEntry.EntryDate <= to
                && typeIds.Contains(l.Account.AccountTypeId)
                && l.Account.IsPostable)
            .GroupBy(l => new { l.AccountId, l.Account.AccountCode, l.Account.Name, l.Account.NameAr, l.Account.AccountTypeId })
            .Select(g => new
            {
                g.Key.AccountId,
                g.Key.AccountCode,
                Name = g.Key.NameAr != null && g.Key.NameAr != "" ? g.Key.NameAr : g.Key.Name,
                g.Key.AccountTypeId,
                Debit = g.Sum(x => x.DebitAmount),
                Credit = g.Sum(x => x.CreditAmount),
            })
            .ToListAsync(ct);

        var plLines = new List<ProfitAndLossLineDto>();
        decimal revenue = 0, expenses = 0;

        foreach (var row in lines.OrderBy(x => x.AccountCode))
        {
            decimal amount = row.AccountTypeId switch
            {
                4 => row.Credit - row.Debit,
                5 or 6 => row.Debit - row.Credit,
                _ => 0,
            };
            var section = row.AccountTypeId switch
            {
                4 => "الإيرادات",
                5 => "المصروفات",
                6 => "تكلفة البضاعة",
                _ => "أخرى",
            };
            plLines.Add(new(section, row.AccountId, row.AccountCode, row.Name, amount));
            if (row.AccountTypeId == 4) revenue += amount;
            else expenses += amount;
        }

        return new ProfitAndLossResultDto(from, to, revenue, expenses, revenue - expenses, plLines);
    }

    public async Task<IReadOnlyList<ExpenseCategoryPeriodTotalDto>> GetExpenseCategoryTotalsAsync(
        long branchId, DateOnly dateFrom, DateOnly dateTo, CancellationToken ct)
    {
        return await (
            from e in db.Expenses.AsNoTracking()
            join c in db.ExpenseCategories.AsNoTracking() on e.CategoryId equals c.Id
            where e.BranchId == branchId
                  && e.ExpenseDate >= dateFrom
                  && e.ExpenseDate <= dateTo
                  && e.Status == ExpenseStatus.Posted
            group e by new { c.Id, c.Code, c.Name, c.NameAr } into g
            orderby g.Key.Code
            select new ExpenseCategoryPeriodTotalDto(
                g.Key.Id,
                g.Key.Code,
                g.Key.NameAr != null && g.Key.NameAr != "" ? g.Key.NameAr : g.Key.Name,
                g.Sum(x => x.Amount + x.TaxAmount),
                g.Count()))
            .ToListAsync(ct);
    }

    public async Task<FinancialSummaryDto> GetFinancialSummaryAsync(long branchId, DateOnly asOf, CancellationToken ct)
    {
        var tb = await GetTrialBalanceAsync(branchId, asOf, ct);
        decimal assets = 0, liabilities = 0, equity = 0;
        decimal ar = 0, ap = 0, cash = 0;

        foreach (var l in tb.Lines)
        {
            switch (l.AccountTypeId)
            {
                case 1: assets += l.Balance; break;
                case 2: liabilities += l.Balance; break;
                case 3: equity += l.Balance; break;
            }

            switch (l.AccountCode)
            {
                case "1200": ar = l.Balance; break;
                case "2100": ap = l.Balance; break;
                case "1110":
                case "1120": cash += l.Balance; break;
            }
        }

        return new FinancialSummaryDto(asOf, assets, liabilities, equity, ar, ap, cash);
    }

    public async Task<DailyProfitTrendResultDto> GetDailyProfitTrendAsync(
        long branchId, DateOnly from, DateOnly to, CancellationToken ct)
    {
        var typeIds = new[] { (byte)4, (byte)5, (byte)6 };
        var lines = await db.JournalEntryLines.AsNoTracking()
            .Where(l => l.JournalEntry.BranchId == branchId
                && l.JournalEntry.Status == JournalEntryStatus.Posted
                && l.JournalEntry.EntryDate >= from
                && l.JournalEntry.EntryDate <= to
                && typeIds.Contains(l.Account.AccountTypeId)
                && l.Account.IsPostable)
            .Select(l => new
            {
                l.JournalEntry.EntryDate,
                l.Account.AccountTypeId,
                l.DebitAmount,
                l.CreditAmount,
            })
            .ToListAsync(ct);

        var byDate = new Dictionary<DateOnly, (decimal Revenue, decimal Expenses)>();
        foreach (var line in lines)
        {
            if (!byDate.TryGetValue(line.EntryDate, out var totals))
                totals = (0m, 0m);

            if (line.AccountTypeId == 4)
                totals.Revenue += line.CreditAmount - line.DebitAmount;
            else if (line.AccountTypeId is 5 or 6)
                totals.Expenses += line.DebitAmount - line.CreditAmount;

            byDate[line.EntryDate] = totals;
        }

        var points = new List<DailyProfitTrendPointDto>();
        for (var d = from; d <= to; d = d.AddDays(1))
        {
            byDate.TryGetValue(d, out var t);
            points.Add(new DailyProfitTrendPointDto(d, t.Revenue, t.Expenses, t.Revenue - t.Expenses));
        }

        return new DailyProfitTrendResultDto(from, to, points);
    }

    public async Task<decimal> GetCustomerBalanceAsync(long customerId, long branchId, CancellationToken ct)
    {
        var arId = await GetAccountIdByCodeAsync("1200", ct);
        if (!arId.HasValue) return 0;

        var debit = await db.JournalEntryLines.AsNoTracking()
            .Where(l => l.CustomerId == customerId && l.AccountId == arId
                && l.JournalEntry.BranchId == branchId
                && l.JournalEntry.Status == JournalEntryStatus.Posted)
            .SumAsync(l => l.DebitAmount, ct);
        var credit = await db.JournalEntryLines.AsNoTracking()
            .Where(l => l.CustomerId == customerId && l.AccountId == arId
                && l.JournalEntry.BranchId == branchId
                && l.JournalEntry.Status == JournalEntryStatus.Posted)
            .SumAsync(l => l.CreditAmount, ct);
        return debit - credit;
    }

    public async Task<decimal> GetSupplierBalanceFromGlAsync(long supplierId, long branchId, CancellationToken ct)
    {
        var apId = await GetAccountIdByCodeAsync("2100", ct);
        if (!apId.HasValue) return 0;

        var credit = await db.JournalEntryLines.AsNoTracking()
            .Where(l => l.SupplierId == supplierId && l.AccountId == apId
                && l.JournalEntry.BranchId == branchId
                && l.JournalEntry.Status == JournalEntryStatus.Posted)
            .SumAsync(l => l.CreditAmount, ct);
        var debit = await db.JournalEntryLines.AsNoTracking()
            .Where(l => l.SupplierId == supplierId && l.AccountId == apId
                && l.JournalEntry.BranchId == branchId
                && l.JournalEntry.Status == JournalEntryStatus.Posted)
            .SumAsync(l => l.DebitAmount, ct);
        return credit - debit;
    }

    public async Task<IReadOnlyList<PostingRuleListItemDto>> ListPostingRulesAsync(CancellationToken ct)
    {
        var rules = await db.PostingRules.AsNoTracking()
            .OrderBy(r => r.DocumentType)
            .ThenBy(r => r.LineType)
            .ToListAsync(ct);

        var accountIds = rules
            .SelectMany(r => new[] { r.DebitAccountId, r.CreditAccountId })
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        var accounts = await db.ChartOfAccounts.AsNoTracking()
            .Where(a => accountIds.Contains(a.Id))
            .Select(a => new { a.Id, a.AccountCode, Name = a.NameAr != null && a.NameAr != "" ? a.NameAr : a.Name })
            .ToDictionaryAsync(a => a.Id, ct);

        string? Acc(long? id) => id.HasValue && accounts.TryGetValue(id.Value, out var a)
            ? $"{a.AccountCode} — {a.Name}"
            : null;

        return rules.Select(r => new PostingRuleListItemDto(
            r.Id,
            r.DocumentType,
            r.LineType,
            r.DebitAccountId,
            r.DebitAccountId is { } dId && accounts.TryGetValue(dId, out var d) ? d.AccountCode : null,
            r.DebitAccountId is { } dId2 && accounts.TryGetValue(dId2, out var d2) ? d2.Name : null,
            r.CreditAccountId,
            r.CreditAccountId is { } cId && accounts.TryGetValue(cId, out var c) ? c.AccountCode : null,
            r.CreditAccountId is { } cId2 && accounts.TryGetValue(cId2, out var c2) ? c2.Name : null,
            r.Description,
            r.IsActive)).ToList();
    }

    public Task<bool> PostingRuleExistsAsync(int id, CancellationToken ct) =>
        db.PostingRules.AnyAsync(r => r.Id == id, ct);

    public async Task UpdatePostingRuleAsync(
        int id, bool? isActive, long? debitAccountId, long? creditAccountId, string? description, CancellationToken ct)
    {
        var rule = await db.PostingRules.FirstAsync(r => r.Id == id, ct);
        if (isActive.HasValue) rule.IsActive = isActive.Value;
        if (debitAccountId.HasValue) rule.DebitAccountId = debitAccountId;
        if (creditAccountId.HasValue) rule.CreditAccountId = creditAccountId;
        if (description is not null) rule.Description = description.Trim();
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<FiscalPeriodDto>> ListFiscalPeriodsAsync(long? branchId, CancellationToken ct)
    {
        var q = db.FiscalPeriods.AsNoTracking().AsQueryable();
        if (branchId.HasValue)
            q = q.Where(p => p.BranchId == null || p.BranchId == branchId);

        return await q
            .OrderByDescending(p => p.StartDate)
            .Select(p => new FiscalPeriodDto(
                p.Id, p.Name, p.StartDate, p.EndDate, (byte)p.Status, p.BranchId, p.ClosedAt))
            .ToListAsync(ct);
    }

    public async Task<long> CreateFiscalPeriodAsync(
        long? branchId, string name, DateOnly start, DateOnly end, CancellationToken ct)
    {
        var period = new FiscalPeriod
        {
            BranchId = branchId,
            Name = name.Trim(),
            StartDate = start,
            EndDate = end,
            Status = FiscalPeriodStatus.Open,
        };
        db.FiscalPeriods.Add(period);
        await db.SaveChangesAsync(ct);
        return period.Id;
    }

    public async Task<bool> CloseFiscalPeriodAsync(long id, long userId, CancellationToken ct)
    {
        var period = await db.FiscalPeriods.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (period is null || period.Status != FiscalPeriodStatus.Open) return false;

        period.Status = FiscalPeriodStatus.Closed;
        period.ClosedAt = DateTime.UtcNow;
        period.ClosedBy = userId;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<long?> FindOpenFiscalPeriodIdForDateAsync(long branchId, DateOnly entryDate, CancellationToken ct) =>
        await db.FiscalPeriods.AsNoTracking()
            .Where(p => p.Status == FiscalPeriodStatus.Open
                && p.StartDate <= entryDate
                && p.EndDate >= entryDate
                && (p.BranchId == null || p.BranchId == branchId))
            .OrderBy(p => p.BranchId == null ? 1 : 0)
            .Select(p => (long?)p.Id)
            .FirstOrDefaultAsync(ct);

    public async Task EnsureDefaultFiscalPeriodAsync(long? branchId, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var start = new DateOnly(today.Year, today.Month, 1);
        var end = start.AddMonths(1).AddDays(-1);

        var exists = await db.FiscalPeriods.AnyAsync(p =>
            p.Status == FiscalPeriodStatus.Open
            && p.StartDate <= today
            && p.EndDate >= today
            && (p.BranchId == null || p.BranchId == branchId), ct);

        if (exists) return;

        await CreateFiscalPeriodAsync(branchId, $"فترة {start:yyyy-MM}", start, end, ct);
    }
}
