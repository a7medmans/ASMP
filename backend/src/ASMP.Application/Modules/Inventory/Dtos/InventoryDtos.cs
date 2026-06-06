using ASMP.Domain.Inventory;
using ASMP.Domain.Products;

namespace ASMP.Application.Modules.Inventory.Dtos;

public sealed record StockListItemDto(
    long ProductId,
    string Sku,
    string Name,
    string? Barcode,
    string? Brand,
    string? CategoryName,
    ProductType ProductType,
    decimal QuantityOnHand,
    decimal AvailableQuantity,
    decimal WeightedAvgCost,
    decimal MinStockLevel,
    bool IsBelowMin,
    decimal StockValue);

public sealed record LedgerListItemDto(
    long Id,
    long ProductId,
    string ProductName,
    string Sku,
    InventoryTransactionType TransactionType,
    string ReferenceType,
    long ReferenceId,
    decimal QuantityDelta,
    decimal UnitCost,
    decimal QuantityAfter,
    decimal WacAfter,
    DateTime OccurredAt,
    string? Notes);

public sealed record LowStockAlertDto(
    long ProductId,
    string Sku,
    string Name,
    decimal QuantityOnHand,
    decimal MinStockLevel,
    decimal Shortage);

public sealed record ManualMovementRequest(
    long ProductId,
    InventoryTransactionType TransactionType,
    decimal Quantity,
    decimal UnitCost,
    string? Notes);

public sealed record PurchaseReceiptRequest(
    long ProductId,
    decimal Quantity,
    decimal UnitCost,
    string? ReferenceNumber,
    string? Notes);

public sealed record SaleIssueRequest(
    long ProductId,
    decimal Quantity,
    string? ReferenceNumber,
    string? Notes);

public sealed record CreateAdjustmentRequest(
    AdjustmentReason Reason,
    string? Notes,
    IReadOnlyList<AdjustmentLineRequest> Lines);

public sealed record AdjustmentLineRequest(
    long ProductId,
    decimal CountedQuantity);

public sealed record AdjustmentListItemDto(
    long Id,
    Guid PublicId,
    string AdjustmentNumber,
    AdjustmentReason Reason,
    AdjustmentStatus Status,
    string? Notes,
    DateTime CreatedAt,
    DateTime? PostedAt,
    int LineCount,
    decimal TotalDelta);

public sealed record AdjustmentDetailDto(
    long Id,
    Guid PublicId,
    string AdjustmentNumber,
    AdjustmentReason Reason,
    AdjustmentStatus Status,
    string? Notes,
    DateTime CreatedAt,
    DateTime? PostedAt,
    IReadOnlyList<AdjustmentLineDto> Lines);

public sealed record AdjustmentLineDto(
    long Id,
    long ProductId,
    string ProductName,
    decimal SystemQuantity,
    decimal CountedQuantity,
    decimal QuantityDelta);

public sealed record InventoryOverviewDto(
    int TotalSkus,
    decimal TotalQuantity,
    decimal TotalValue,
    int LowStockCount,
    int OutOfStockCount);
