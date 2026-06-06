using ASMP.Application.Modules.Reports.Dtos;

namespace ASMP.Application.Abstractions.Persistence;

public interface IProductExportBuilder
{
    byte[] BuildReportsProductWorkbook(ProductReportWorkbookPackageDto package);
    byte[] BuildReportsProductPdfHtml(ProductReportWorkbookPackageDto package);
}
