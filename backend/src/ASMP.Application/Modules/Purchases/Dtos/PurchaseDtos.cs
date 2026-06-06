namespace ASMP.Application.Modules.Purchases.Dtos;

public sealed record SupplierListItemDto(
    long Id, Guid PublicId, string Code, string Name, string? NameAr,
    string? Phone, bool IsActive, decimal Balance);

public sealed record SupplierDetailDto(
    long Id, Guid PublicId, string Code, string Name, string? NameAr,
    string? ContactPerson, string? Phone, string? Email, string? TaxNumber,
    int PaymentTermsDays, string? Notes, bool IsActive, decimal Balance, decimal CreditLimit,
    DateTime CreatedAt);

public sealed record CreateSupplierRequest(
    string Code, string Name, string? NameAr, string? ContactPerson,
    string? Phone, string? Email, string? TaxNumber, int PaymentTermsDays, string? Notes);

public sealed record UpdateSupplierRequest(
    string Code, string Name, string? NameAr, string? ContactPerson,
    string? Phone, string? Email, string? TaxNumber, int PaymentTermsDays, string? Notes, bool IsActive);

public sealed record SupplierLookupItemDto(long Id, string Code, string Name, string? NameAr, string? Phone);

public sealed record PurchaseLineRequest(
    long ProductId, decimal Quantity, decimal UnitCost, decimal? TaxRate,
    long? PoLineId = null, long? GrnLineId = null);

public sealed record SavePurchaseInvoiceRequest(
    long SupplierId,
    string? SupplierInvoiceNumber,
    DateOnly InvoiceDate,
    DateOnly? DueDate,
    string? AttachmentUrl,
    string? Notes,
    IReadOnlyList<PurchaseLineRequest> Lines,
    long? PurchaseOrderId = null,
    long? GoodsReceiptId = null);

public sealed record PostPurchaseInvoiceRequest(
    long? InvoiceId,
    SavePurchaseInvoiceRequest? Invoice,
    IReadOnlyList<PurchasePaymentInput>? Payments,
    decimal? CreditApplicationAmount = null);

public sealed record PurchasePaymentInput(byte PaymentMethodId, decimal Amount, string? ReferenceNumber);

public sealed record PurchaseInvoiceListItemDto(
    long Id, Guid PublicId, string InvoiceNumber, string? SupplierInvoiceNumber,
    long SupplierId, string SupplierName, DateOnly InvoiceDate, DateOnly? DueDate, byte Status,
    decimal GrandTotal, decimal PaidAmount, decimal BalanceDue, string? AttachmentUrl);

public sealed record PurchaseLineInventoryMovementDto(
    long LedgerId,
    byte TransactionType,
    string ReferenceType,
    long ReferenceId,
    decimal QuantityDelta,
    decimal UnitCost,
    decimal QuantityAfter,
    decimal WacAfter,
    DateTime OccurredAt);

public sealed record PurchaseInvoiceLineDto(
    long Id, int LineNumber, long ProductId, string ProductName, string? Sku,
    decimal Quantity, decimal UnitCost, decimal TaxRate, decimal TaxAmount, decimal LineTotal,
    decimal ReturnableQuantity, long? InventoryLedgerId,
    long? PoLineId, long? GrnLineId,
    PurchaseLineInventoryMovementDto? InventoryMovement);

public sealed record PurchasePaymentDto(
    long Id, string PaymentNumber, string MethodName, decimal Amount,
    DateOnly PaymentDate, string? ReferenceNumber, long? JournalEntryId,
    byte PaymentType);

public sealed record SupplierCreditDto(
    long SupplierId,
    decimal BranchBalance,
    decimal GlBalance,
    decimal AvailableCredit);

public sealed record RecordSupplierRefundRequest(byte PaymentMethodId, decimal Amount, string? ReferenceNumber);

public sealed record RecordSupplierRefundResultDto(
    long PaymentId, string PaymentNumber, decimal Amount, decimal RemainingCredit);

public sealed record ApplySupplierCreditRequest(decimal Amount);

public sealed record PurchaseReturnSummaryDto(
    long Id, string ReturnNumber, DateOnly ReturnDate, decimal GrandTotal, string? Reason,
    long? JournalEntryId);

public sealed record PurchaseInvoiceDetailDto(
    long Id, Guid PublicId, string InvoiceNumber, string? SupplierInvoiceNumber,
    long SupplierId, string SupplierName, long BranchId, byte Status,
    DateOnly InvoiceDate, DateOnly? DueDate,
    decimal Subtotal, decimal TaxAmount, decimal GrandTotal, decimal PaidAmount, decimal BalanceDue,
    decimal SupplierCreditAmount,
    string? AttachmentUrl, string? Notes, DateTime? PostedAt, DateTime CreatedAt,
    long? JournalEntryId,
    long? PurchaseOrderId, string? OrderNumber,
    long? GoodsReceiptId, string? GrnNumber,
    IReadOnlyList<PurchaseInvoiceLineDto> Lines,
    IReadOnlyList<PurchasePaymentDto> Payments,
    IReadOnlyList<PurchaseReturnSummaryDto> Returns,
    ThreeWayMatchReportDto? Match);

public sealed record CreatePurchaseReturnLineRequest(long OriginalLineId, decimal Quantity);

public sealed record CreatePurchaseReturnRequest(
    long InvoiceId,
    string? Reason,
    IReadOnlyList<CreatePurchaseReturnLineRequest> Lines);

public sealed record CreatePurchaseReturnResultDto(long ReturnId, string ReturnNumber, decimal GrandTotal);

public sealed record ApAgingBucketDto(string Key, string Label, int InvoiceCount, decimal TotalBalance);

public sealed record ApAgingReportDto(
    IReadOnlyList<ApAgingBucketDto> Buckets,
    decimal TotalOutstanding,
    int TotalInvoices,
    int OverdueCount);

public sealed record VoidPurchaseInvoiceRequest(string? Reason);

public sealed record RecordPurchasePaymentRequest(byte PaymentMethodId, decimal Amount, string? ReferenceNumber);

public sealed record BulkPaymentAllocationDto(long InvoiceId, decimal Amount);

public sealed record RecordBulkPurchasePaymentRequest(
    long SupplierId,
    byte PaymentMethodId,
    decimal Amount,
    string? ReferenceNumber,
    IReadOnlyList<BulkPaymentAllocationDto> Allocations);

public sealed record BulkPurchasePaymentResultDto(
    long PaymentId, string PaymentNumber, decimal TotalAmount, int InvoiceCount);

public sealed record ReorderSuggestionDto(
    long ProductId, string Sku, string ProductName,
    decimal QuantityOnHand, decimal MinStockLevel, decimal SuggestedQty,
    long? LastSupplierId, string? LastSupplierName, decimal? LastUnitCost);

public sealed record PurchasePriceVarianceDto(
    long ProductId, string ProductName,
    decimal NewCost, decimal BaselineCost, string BaselineSource,
    decimal VariancePercent, bool ExceedsThreshold);

public sealed record PurchaseReportRowDto(DateOnly Date, int InvoiceCount, decimal TotalPurchases, decimal TaxTotal, decimal PaidTotal);

public sealed record SupplierPurchaseTotalDto(long SupplierId, string SupplierName, decimal TotalPurchases);

public sealed record PurchaseReportDto(
    DateOnly From, DateOnly To, long BranchId,
    IReadOnlyList<PurchaseReportRowDto> Rows,
    int TotalInvoices, decimal TotalPurchases, decimal TotalTax, decimal TotalPaid,
    IReadOnlyList<SupplierPurchaseTotalDto> TopSuppliers);

// --- Procurement (PO / GRN / 3-way match) ---

public sealed record SavePurchaseOrderRequest(
    long SupplierId,
    DateOnly OrderDate,
    DateOnly? ExpectedDeliveryDate,
    string? Notes,
    IReadOnlyList<PurchaseLineRequest> Lines);

public sealed record PurchaseOrderListItemDto(
    long Id, Guid PublicId, string OrderNumber, string SupplierName,
    DateOnly OrderDate, byte Status, decimal GrandTotal, decimal ReceivedPercent);

public sealed record PurchaseOrderLineDto(
    long Id, int LineNumber, long ProductId, string ProductName, string? Sku,
    decimal Quantity, decimal UnitCost, decimal TaxRate, decimal TaxAmount, decimal LineTotal,
    decimal ReceivedQuantity, decimal RemainingQuantity);

public sealed record PurchaseOrderDetailDto(
    long Id, Guid PublicId, string OrderNumber, long SupplierId, string SupplierName,
    long BranchId, byte Status, DateOnly OrderDate, DateOnly? ExpectedDeliveryDate,
    decimal Subtotal, decimal TaxAmount, decimal GrandTotal, string? Notes,
    DateTime CreatedAt, DateTime? ApprovedAt,
    IReadOnlyList<PurchaseOrderLineDto> Lines,
    IReadOnlyList<GoodsReceiptSummaryDto> Receipts);

public sealed record GoodsReceiptSummaryDto(
    long Id, string GrnNumber, DateOnly ReceiptDate, byte Status, decimal TotalQuantity);

public sealed record CreateGrnLineRequest(long PoLineId, decimal Quantity);

public sealed record CreateGoodsReceiptRequest(
    long PurchaseOrderId,
    DateOnly? ReceiptDate,
    string? Notes,
    IReadOnlyList<CreateGrnLineRequest> Lines);

public sealed record GoodsReceiptListItemDto(
    long Id, Guid PublicId, string GrnNumber, string OrderNumber, string SupplierName,
    DateOnly ReceiptDate, byte Status, decimal TotalQuantity);

public sealed record GoodsReceiptLineDto(
    long Id, long PoLineId, long ProductId, string ProductName, string? Sku,
    decimal Quantity, decimal UnitCost, decimal PoQuantity, decimal PoUnitCost, long? InventoryLedgerId);

public sealed record GoodsReceiptDetailDto(
    long Id, Guid PublicId, string GrnNumber, long PurchaseOrderId, string OrderNumber,
    long SupplierId, string SupplierName, long BranchId, byte Status,
    DateOnly ReceiptDate, string? Notes, DateTime CreatedAt, DateTime? PostedAt,
    IReadOnlyList<GoodsReceiptLineDto> Lines);

public sealed record ThreeWayMatchLineDto(
    long PoLineId, long? GrnLineId, long? InvoiceLineId,
    string ProductName, string? Sku,
    decimal OrderedQty, decimal ReceivedQty, decimal InvoicedQty,
    decimal PoUnitCost, decimal InvoiceUnitCost,
    bool QtyMismatch, bool PriceMismatch);

public sealed record ThreeWayMatchReportDto(
    long? PurchaseOrderId, string? OrderNumber,
    long? GoodsReceiptId, string? GrnNumber,
    long? InvoiceId, string? InvoiceNumber,
    bool IsFullyMatched,
    IReadOnlyList<ThreeWayMatchLineDto> Lines,
    IReadOnlyList<string> Alerts);
