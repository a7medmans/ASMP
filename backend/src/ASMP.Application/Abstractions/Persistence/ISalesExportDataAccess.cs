using ASMP.Application.Modules.Sales.Dtos;

namespace ASMP.Application.Abstractions.Persistence;

public interface ISalesExportDataAccess
{
    Task<SalesInvoicesExportBundleDto> LoadFromInvoiceListAsync(
        IReadOnlyList<SalesInvoiceListItemDto> headers,
        long totalMatched,
        string branchName,
        DateOnly? dateFrom,
        DateOnly? dateTo,
        CancellationToken ct);

    Task<SalesInvoicesExportBundleDto> LoadFromReportsFiltersAsync(
        IReadOnlyList<long> branchIds,
        string branchName,
        DateOnly dateFrom,
        DateOnly dateTo,
        int? categoryId,
        bool onlyUncategorized,
        CancellationToken ct);
}
