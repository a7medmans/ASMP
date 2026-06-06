using ASMP.Application.Modules.Accounting.Dtos;

namespace ASMP.Application.Abstractions.Persistence;

public sealed record ExpenseCategoryInfo(long Id, string Code, string Name, string? NameAr, long? AccountId, bool IsActive);

public interface IAccountingDataAccess
{
    Task<IReadOnlyList<(byte Id, string Code, string Name)>> ListAccountTypesAsync(CancellationToken ct);
    Task<ExpenseCategoryInfo?> GetExpenseCategoryAsync(long id, CancellationToken ct);
    Task<IReadOnlyList<ExpenseCategoryInfo>> ListExpenseCategoriesAsync(CancellationToken ct);
    Task<bool> AccountCodeExistsAsync(string code, long? excludeId, CancellationToken ct);
    Task<long?> GetAccountIdByCodeAsync(string code, CancellationToken ct);
    Task<Dictionary<string, long>> GetAccountIdsByCodesAsync(IEnumerable<string> codes, CancellationToken ct);
    Task<string> NextJournalEntryNumberAsync(long branchId, CancellationToken ct);
    Task<string> NextExpenseNumberAsync(long branchId, CancellationToken ct);
    Task<long?> FindJournalByIdempotencyAsync(string key, CancellationToken ct);
    Task<GeneralLedgerResultDto> GetGeneralLedgerAsync(long branchId, DateOnly from, DateOnly to, long? accountId, CancellationToken ct);
    Task<TrialBalanceResultDto> GetTrialBalanceAsync(long branchId, DateOnly asOf, CancellationToken ct);
    Task<ProfitAndLossResultDto> GetProfitAndLossAsync(long branchId, DateOnly from, DateOnly to, CancellationToken ct);
    Task<IReadOnlyList<ExpenseCategoryPeriodTotalDto>> GetExpenseCategoryTotalsAsync(
        long branchId, DateOnly from, DateOnly to, CancellationToken ct);
    Task<FinancialSummaryDto> GetFinancialSummaryAsync(long branchId, DateOnly asOf, CancellationToken ct);
    Task<DailyProfitTrendResultDto> GetDailyProfitTrendAsync(long branchId, DateOnly from, DateOnly to, CancellationToken ct);
    Task<decimal> GetCustomerBalanceAsync(long customerId, long branchId, CancellationToken ct);
    Task<decimal> GetSupplierBalanceFromGlAsync(long supplierId, long branchId, CancellationToken ct);
    Task<IReadOnlyList<PostingRuleListItemDto>> ListPostingRulesAsync(CancellationToken ct);
    Task<bool> PostingRuleExistsAsync(int id, CancellationToken ct);
    Task UpdatePostingRuleAsync(int id, bool? isActive, long? debitAccountId, long? creditAccountId, string? description, CancellationToken ct);
    Task<IReadOnlyList<FiscalPeriodDto>> ListFiscalPeriodsAsync(long? branchId, CancellationToken ct);
    Task<long> CreateFiscalPeriodAsync(long? branchId, string name, DateOnly start, DateOnly end, CancellationToken ct);
    Task<bool> CloseFiscalPeriodAsync(long id, long userId, CancellationToken ct);
    Task<long?> FindOpenFiscalPeriodIdForDateAsync(long branchId, DateOnly entryDate, CancellationToken ct);
    Task EnsureDefaultFiscalPeriodAsync(long? branchId, CancellationToken ct);
}
