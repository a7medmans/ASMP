using ASMP.Application.Modules.Reports.Dtos;

namespace ASMP.Application.Abstractions.Persistence;

public interface IFinancialExportBuilder
{
    byte[] BuildReportsFinancialWorkbook(FinancialReportWorkbookPackageDto package);
    byte[] BuildReportsFinancialPdfHtml(FinancialReportWorkbookPackageDto package);
}
