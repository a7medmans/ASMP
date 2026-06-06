using ASMP.Application.Modules.Sales.Dtos;

namespace ASMP.Application.Modules.Reports.Dtos;

public sealed record InventoryReportWorkbookPackageDto(
    InventoryAnalyticsDto Analytics,
    InventoryReportExportBundleDto LedgerBundle,
    SalesReportExportContextDto Context,
    string? ActiveFilterNote,
    string TrendGroupByLabel);

public sealed record InventoryReportExportBundleDto(
    DateOnly MovementPeriodFrom,
    DateOnly MovementPeriodTo,
    string BranchName,
    long TotalLedgerMatched,
    int ExportedLedgerCount,
    IReadOnlyList<InventoryLedgerExportLineDto> LedgerLines);

public sealed record InventoryLedgerExportLineDto(
    DateOnly Date,
    string Time,
    byte TransactionTypeId,
    string TransactionTypeLabel,
    string ProductName,
    string? Sku,
    string? CategoryName,
    string ReferenceLabel,
    decimal QuantityDelta,
    decimal UnitCost,
    decimal TotalCost,
    decimal QuantityAfter,
    string? Notes);

public sealed record InventoryExportFileDto(
    byte[] Content,
    string ContentType,
    string FileName);
