using ASMP.Application.Modules.Reports.Dtos;

namespace ASMP.Application.Abstractions.Persistence;

public interface IInventoryExportBuilder
{
    byte[] BuildReportsInventoryWorkbook(InventoryReportWorkbookPackageDto package);
    byte[] BuildReportsInventoryPdfHtml(InventoryReportWorkbookPackageDto package);
}
