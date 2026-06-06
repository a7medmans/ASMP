using ASMP.Application.Modules.Reports.Dtos;

namespace ASMP.Application.Abstractions.Persistence;

public interface IInventoryExportDataAccess
{
    Task<InventoryReportExportBundleDto> LoadLedgerDetailsAsync(
        long branchId,
        string branchName,
        DateOnly dateFrom,
        DateOnly dateTo,
        int? categoryId,
        bool onlyUncategorized,
        CancellationToken ct);
}
