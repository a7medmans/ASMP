namespace ASMP.Application.Modules.Reports.Dtos;

public sealed record ReportsFilter(DateOnly From, DateOnly To, long? BranchId, string GroupBy = "day");

public sealed record DashboardKpisDto(
    long? BranchId,
    string? BranchName,
    DateOnly PeriodFrom,
    DateOnly PeriodTo,
    decimal TodaySales,
    decimal PeriodSales,
    int PeriodInvoiceCount,
    decimal PeriodPurchases,
    decimal InventoryValue,
    int LowStockCount,
    int CustomerCount,
    decimal PeriodReturns,
    decimal PeriodGrossProfitEstimate,
    decimal AccountsReceivable,
    decimal AccountsPayable);

public sealed record SalesAnalyticsDto(
    DateOnly From,
    DateOnly To,
    long BranchId,
    IReadOnlyList<SalesTrendPointDto> Trend,
    IReadOnlyList<TopProductSalesDto> TopProducts,
    IReadOnlyList<PaymentMethodBreakdownDto> PaymentMethods,
    decimal TotalNet,
    decimal TotalReturns,
    int TotalInvoices,
    IReadOnlyList<PaymentGroupBreakdownDto>? PaymentGroups = null,
    IReadOnlyList<CategorySalesBreakdownDto>? SalesByCategory = null,
    int? AppliedCategoryId = null,
    bool AppliedUncategorizedOnly = false);

public sealed record CategorySalesBreakdownDto(
    int? CategoryId,
    string CategoryCode,
    string CategoryName,
    decimal Revenue,
    decimal Quantity,
    int LineCount);

public sealed record ProductCategoryCoverageDto(
    int TotalActiveProducts,
    int UncategorizedProducts,
    int CategorizedProducts);

public sealed record SalesTrendPointDto(
    DateOnly Date,
    decimal NetSales,
    decimal Returns,
    int InvoiceCount,
    int PosCount);

public sealed record TopProductSalesDto(long? ProductId, string Name, decimal Quantity, decimal Revenue);

public sealed record PaymentMethodBreakdownDto(byte MethodId, string MethodName, decimal Amount, int Count);

public sealed record PaymentGroupBreakdownDto(
    byte Kind,
    string Name,
    string NameAr,
    decimal Amount,
    int Count);

public sealed record PurchaseAnalyticsDto(
    DateOnly From,
    DateOnly To,
    long BranchId,
    IReadOnlyList<PurchaseTrendPointDto> Trend,
    IReadOnlyList<TopProductPurchaseDto> TopProducts,
    IReadOnlyList<TopSupplierPurchaseDto> TopSuppliers,
    IReadOnlyList<PaymentMethodBreakdownDto> PaymentMethods,
    decimal TotalNet,
    decimal TotalReturns,
    int TotalInvoices,
    IReadOnlyList<CategoryPurchaseBreakdownDto>? PurchasesByCategory = null,
    long? AppliedSupplierId = null,
    int? AppliedCategoryId = null,
    bool AppliedUncategorizedOnly = false);

public sealed record PurchaseTrendPointDto(
    DateOnly Date,
    decimal NetPurchases,
    decimal Returns,
    int InvoiceCount);

public sealed record TopProductPurchaseDto(long? ProductId, string Name, decimal Quantity, decimal Spend);

public sealed record TopSupplierPurchaseDto(long SupplierId, string Name, decimal Spend, int InvoiceCount);

public sealed record CategoryPurchaseBreakdownDto(
    int? CategoryId,
    string CategoryCode,
    string CategoryName,
    decimal Spend,
    decimal Quantity,
    int LineCount);

public sealed record InventoryAnalyticsDto(
    DateOnly MovementPeriodFrom,
    DateOnly MovementPeriodTo,
    long BranchId,
    int ProductCount,
    decimal TotalQuantity,
    decimal TotalValue,
    int LowStockCount,
    int OutOfStockCount,
    int PeriodMovementCount,
    decimal PeriodNetQuantity,
    decimal PeriodInboundQuantity,
    decimal PeriodOutboundQuantity,
    IReadOnlyList<InventoryMovementSummaryDto> Movements,
    IReadOnlyList<InventoryMovementTrendPointDto> MovementTrend,
    IReadOnlyList<InventoryStockRowDto> StockRows,
    IReadOnlyList<InventoryStockRowDto> LowStockRows,
    IReadOnlyList<CategoryInventoryValuationDto> ValuationByCategory,
    IReadOnlyList<TopStockValueDto> TopByValue,
    int? AppliedCategoryId = null,
    bool AppliedUncategorizedOnly = false);

public sealed record InventoryMovementSummaryDto(
    byte TransactionTypeId,
    string TransactionTypeLabel,
    int Count,
    decimal QuantityDelta);

public sealed record InventoryMovementTrendPointDto(
    DateOnly Date,
    decimal NetQuantity,
    decimal Inbound,
    decimal Outbound,
    int MovementCount);

public sealed record InventoryStockRowDto(
    long ProductId,
    string Sku,
    string ProductName,
    string? CategoryName,
    string UnitOfMeasure,
    decimal QuantityOnHand,
    decimal WeightedAvgCost,
    decimal StockValue,
    decimal MinStockLevel,
    decimal ShortageQuantity,
    string StatusLabel);

public sealed record CategoryInventoryValuationDto(
    int? CategoryId,
    string CategoryCode,
    string CategoryName,
    decimal TotalQuantity,
    decimal TotalValue,
    int ProductCount);

public sealed record TopStockValueDto(long ProductId, string Sku, string Name, decimal Quantity, decimal Value);

public sealed record FinancialAnalyticsDto(
    DateOnly From,
    DateOnly To,
    long BranchId,
    decimal SalesRevenue,
    decimal SalesReturns,
    decimal PurchaseSpend,
    decimal OperatingExpenses,
    decimal GrossProfit,
    decimal NetProfit,
    IReadOnlyList<FinancialTrendPointDto> Trend,
    IReadOnlyList<PaymentGroupBreakdownDto>? PaymentGroups = null,
    decimal CashRevenue = 0,
    decimal NetworkRevenue = 0,
    decimal TransferRevenue = 0,
    decimal CreditRevenue = 0,
    decimal BnplRevenue = 0,
    decimal AccountsReceivable = 0,
    decimal AccountsPayable = 0,
    decimal CostOfGoodsSold = 0);

public sealed record FinancialTrendPointDto(
    DateOnly Date,
    decimal Revenue,
    decimal Purchases,
    decimal Expenses);

public sealed record TechnicianPerformanceDto(
    DateOnly From,
    DateOnly To,
    IReadOnlyList<TechnicianPerformanceRowDto> Technicians);

public sealed record TechnicianPerformanceRowDto(
    long UserId,
    string Name,
    int InvoiceCount,
    decimal SalesTotal,
    decimal AverageTicket,
    int Rank);

public sealed record BranchAnalyticsDto(
    DateOnly From,
    DateOnly To,
    IReadOnlyList<BranchComparisonRowDto> Branches);

public sealed record BranchComparisonRowDto(
    long BranchId,
    string BranchName,
    decimal Sales,
    decimal Purchases,
    decimal InventoryValue,
    int InvoiceCount);

public sealed record ProductSalesSummaryDto(
    decimal Quantity,
    decimal GrossRevenue,
    decimal Discount,
    decimal Tax,
    decimal NetRevenue,
    decimal CostOfGoodsSold,
    decimal GrossProfit,
    decimal ReturnsAmount,
    decimal ReturnsQuantity,
    int LineCount,
    int InvoiceCount);

public sealed record ProductTrendPointDto(
    DateOnly Date,
    decimal Revenue,
    decimal Quantity,
    decimal Returns,
    int InvoiceCount,
    int PosCount);

public sealed record ProductChannelBreakdownDto(
    decimal PosRevenue,
    decimal PosQuantity,
    int PosLineCount,
    decimal ServiceOrderRevenue,
    decimal ServiceOrderQuantity,
    int ServiceOrderLineCount,
    decimal StandardRevenue,
    decimal StandardQuantity,
    int StandardLineCount);
