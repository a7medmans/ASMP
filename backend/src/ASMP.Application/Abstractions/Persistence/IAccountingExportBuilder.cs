using ASMP.Application.Modules.Accounting.Dtos;

namespace ASMP.Application.Abstractions.Persistence;

public interface IAccountingExportBuilder
{
    byte[] BuildIncomeStatementWorkbook(AccountingReportExportPackageDto package);
    byte[] BuildPeriodComparisonWorkbook(AccountingReportExportPackageDto package);
    byte[] BuildFinancialPositionWorkbook(AccountingReportExportPackageDto package);
    byte[] BuildJournalAuditWorkbook(JournalAuditExportPackageDto package);
    byte[] BuildTrialBalanceWorkbook(TrialBalanceExportPackageDto package);
    byte[] BuildExpenseRegisterWorkbook(ExpenseRegisterExportPackageDto package);
    byte[] BuildExpenseRegisterPdfHtml(ExpenseRegisterExportPackageDto package);
    byte[] BuildGeneralLedgerWorkbook(GeneralLedgerExportPackageDto package);
    byte[] BuildGeneralLedgerPdfHtml(GeneralLedgerExportPackageDto package);
    byte[] BuildChartOfAccountsWorkbook(ChartOfAccountsExportPackageDto package);
    byte[] BuildChartOfAccountsPdfHtml(ChartOfAccountsExportPackageDto package);
}
