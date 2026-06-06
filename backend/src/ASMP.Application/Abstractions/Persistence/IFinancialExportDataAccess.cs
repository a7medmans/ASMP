using ASMP.Application.Modules.Reports.Dtos;

namespace ASMP.Application.Abstractions.Persistence;

public interface IFinancialExportDataAccess
{
    Task<FinancialReportExportBundleDto> LoadExportBundleAsync(
        IReadOnlyList<long> branchIds,
        string branchName,
        DateOnly dateFrom,
        DateOnly dateTo,
        CancellationToken ct);

    Task<(decimal AccountsReceivable, decimal AccountsPayable)> GetGlArApBalancesAsync(
        IReadOnlyList<long> branchIds,
        CancellationToken ct);

    Task<decimal> GetOpeningCashBalanceAsync(
        IReadOnlyList<long> branchIds,
        DateOnly beforeDate,
        CancellationToken ct);

    Task<(IReadOnlyList<PaymentGroupBreakdownDto> Groups, decimal Cash, decimal Network, decimal Transfer, decimal Credit, decimal Bnpl)>
        BuildPaymentBreakdownAsync(
            IReadOnlyList<long> branchIds,
            DateOnly dateFrom,
            DateOnly dateTo,
            CancellationToken ct);
}
