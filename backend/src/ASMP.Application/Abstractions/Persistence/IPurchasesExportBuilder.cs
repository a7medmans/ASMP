using ASMP.Application.Modules.Purchases.Dtos;

namespace ASMP.Application.Abstractions.Persistence;

public interface IPurchasesExportBuilder
{
    byte[] BuildExcel(PurchaseInvoicesExportBundleDto bundle);
    byte[] BuildPdfHtml(PurchaseInvoicesExportBundleDto bundle);
    byte[] BuildReportsPurchasesWorkbook(PurchaseReportWorkbookPackageDto package);
    byte[] BuildReportsPurchasesPdfHtml(PurchaseReportWorkbookPackageDto package);
}
