using ASMP.Application.Modules.Purchases.Dtos;

namespace ASMP.Application.Abstractions.Persistence;

public interface IPurchasesExportDataAccess
{
    Task<PurchaseInvoicesExportBundleDto> LoadFromReportsFiltersAsync(
        IReadOnlyList<long> branchIds,
        string branchName,
        DateOnly dateFrom,
        DateOnly dateTo,
        long? supplierId,
        int? categoryId,
        bool onlyUncategorized,
        CancellationToken ct);
}
