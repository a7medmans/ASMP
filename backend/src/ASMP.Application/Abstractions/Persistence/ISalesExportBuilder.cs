using ASMP.Application.Modules.Sales.Dtos;

namespace ASMP.Application.Abstractions.Persistence;

public interface ISalesExportBuilder
{
    byte[] BuildExcel(SalesInvoicesExportBundleDto bundle);
    byte[] BuildPdfHtml(SalesInvoicesExportBundleDto bundle);
    byte[] BuildReportsSalesWorkbook(SalesReportWorkbookPackageDto package);
    byte[] BuildReportsSalesPdfHtml(SalesReportWorkbookPackageDto package);
}
