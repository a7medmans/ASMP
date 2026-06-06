using ASMP.Application.Modules.Sales.Dtos;

namespace ASMP.Application.Modules.Reports.Dtos;

public sealed record FinancialReportWorkbookPackageDto(
    FinancialAnalyticsDto Analytics,
    FinancialReportExportBundleDto Bundle,
    SalesReportExportContextDto Context,
    string BranchName,
    string TrendGroupByLabel);

public sealed record FinancialReportExportBundleDto(
    DateOnly From,
    DateOnly To,
    string BranchName,
    decimal OpeningCashBalance,
    IReadOnlyList<FinancialRevenueLineDto> RevenueLines,
    IReadOnlyList<FinancialExpenseLineDto> ExpenseLines,
    IReadOnlyList<FinancialReceivableRowDto> ReceivableRows,
    IReadOnlyList<FinancialPayableRowDto> PayableRows,
    IReadOnlyList<FinancialCashFlowLineDto> CashFlowLines,
    bool PayablesAvailable);

public sealed record FinancialRevenueLineDto(
    DateOnly Date,
    string Reference,
    string? CustomerName,
    string PaymentMethodLabel,
    decimal Amount);

public sealed record FinancialExpenseLineDto(
    DateOnly Date,
    string ExpenseNumber,
    string Description,
    string CategoryName,
    decimal Amount);

public sealed record FinancialReceivableRowDto(
    string CustomerName,
    decimal TotalInvoiced,
    decimal Paid,
    decimal Remaining);

public sealed record FinancialPayableRowDto(
    string SupplierName,
    decimal TotalPurchases,
    decimal Paid,
    decimal Remaining);

public sealed record FinancialCashFlowLineDto(
    DateOnly Date,
    string Description,
    decimal Inflow,
    decimal Outflow,
    decimal RunningBalance);

public sealed record FinancialExportFileDto(
    byte[] Content,
    string ContentType,
    string FileName);
