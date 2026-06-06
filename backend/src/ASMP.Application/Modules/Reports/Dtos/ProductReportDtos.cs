using ASMP.Application.Modules.Sales.Dtos;

namespace ASMP.Application.Modules.Reports.Dtos;

public sealed record ProductPurchaseSummaryDto(
    decimal Quantity,
    decimal GrossSpend,
    decimal Tax,
    decimal NetSpend,
    decimal ReturnsAmount,
    decimal ReturnsQuantity,
    int LineCount,
    int InvoiceCount);

public sealed record ProductStockSnapshotDto(
    decimal QuantityOnHand,
    decimal WeightedAvgCost,
    decimal StockValue,
    decimal MinStockLevel,
    decimal ShortageQuantity,
    string StatusLabel);

public sealed record ProductMovementSummaryDto(
    byte TransactionTypeId,
    string TransactionTypeLabel,
    int Count,
    decimal QuantityDelta);

public sealed record ProductMovementDetailDto(
    long LedgerEntryId,
    DateOnly Date,
    string Time,
    byte TransactionTypeId,
    string TransactionTypeLabel,
    string ReferenceLabel,
    decimal Inbound,
    decimal Outbound,
    decimal QuantityAfter,
    decimal UnitCost,
    decimal TotalCost,
    string? Notes);

public sealed record ProductSalesLineDetailDto(
    DateOnly InvoiceDate,
    string InvoiceNumber,
    string? CustomerName,
    string ChannelLabel,
    int LineNumber,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountAmount,
    decimal LineTotal);

public sealed record ProductPurchaseLineDetailDto(
    DateOnly InvoiceDate,
    string InvoiceNumber,
    string SupplierName,
    int LineNumber,
    decimal Quantity,
    decimal UnitCost,
    decimal TaxAmount,
    decimal LineTotal);

public sealed record ProductTopCustomerDto(
    long? CustomerId,
    string CustomerName,
    decimal Revenue,
    decimal Quantity,
    int InvoiceCount);

public sealed record ProductTopSupplierDto(
    long SupplierId,
    string SupplierName,
    decimal Spend,
    decimal Quantity,
    int InvoiceCount);

public sealed record ProductReportDto(
    long ProductId,
    string Sku,
    string Name,
    string? NameAr,
    int? CategoryId,
    string? CategoryName,
    string UnitOfMeasure,
    string? Barcode,
    decimal MinStockLevel,
    bool IsActive,
    bool IsStockTracked,
    string? BranchName,
    DateOnly From,
    DateOnly To,
    long BranchId,
    ProductSalesSummaryDto Summary,
    ProductPurchaseSummaryDto PurchaseSummary,
    ProductStockSnapshotDto Stock,
    IReadOnlyList<ProductTrendPointDto> Trend,
    IReadOnlyList<PurchaseTrendPointDto> PurchaseTrend,
    IReadOnlyList<PaymentGroupBreakdownDto> PaymentGroups,
    ProductChannelBreakdownDto Channels,
    IReadOnlyList<ProductMovementSummaryDto> MovementSummary,
    IReadOnlyList<ProductMovementDetailDto> MovementDetails,
    IReadOnlyList<ProductSalesLineDetailDto> SalesLines,
    IReadOnlyList<ProductPurchaseLineDetailDto> PurchaseLines,
    IReadOnlyList<ProductTopCustomerDto> TopCustomers,
    IReadOnlyList<ProductTopSupplierDto> TopSuppliers);

public sealed record ProductReportWorkbookPackageDto(
    ProductReportDto Report,
    SalesReportExportContextDto Context,
    string TrendGroupByLabel);

public sealed record ProductExportFileDto(
    byte[] Content,
    string ContentType,
    string FileName);
