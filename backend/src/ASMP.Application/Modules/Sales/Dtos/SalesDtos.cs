namespace ASMP.Application.Modules.Sales.Dtos;

public sealed record SalesInvoiceListItemDto(
    long Id,
    Guid PublicId,
    string InvoiceNumber,
    byte InvoiceType,
    byte Status,
    byte PaymentStatus,
    DateOnly InvoiceDate,
    long? CustomerId,
    long? VehicleId,
    string? CustomerName,
    string? VehiclePlate,
    decimal GrandTotal,
    decimal PaidAmount,
    decimal BalanceDue,
    DateOnly? DueDate,
    string? PaymentMethodsSummary,
    DateTime CreatedAt);

public sealed record SalesInvoiceLineDto(
    long Id,
    int LineNumber,
    long? ProductId,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountAmount,
    decimal TaxRate,
    decimal TaxAmount,
    decimal LineTotal,
    decimal ReturnedQuantity,
    decimal ReturnableQuantity);

public sealed record SalesPaymentDto(
    long Id,
    string PaymentNumber,
    string MethodName,
    string? MethodNameAr,
    decimal Amount,
    DateOnly PaymentDate,
    string? ReferenceNumber,
    DateTime CreatedAt);

public sealed record SalesReturnSummaryDto(
    long Id,
    Guid PublicId,
    string ReturnNumber,
    DateOnly ReturnDate,
    decimal GrandTotal,
    string? Reason,
    byte Status);

public sealed record SalesReturnLineDto(
    long Id,
    long OriginalLineId,
    string Description,
    decimal Quantity,
    decimal LineTotal);

public sealed record SalesInvoiceDetailDto(
    long Id,
    Guid PublicId,
    string InvoiceNumber,
    byte InvoiceType,
    byte Status,
    byte PaymentStatus,
    long BranchId,
    long? CustomerId,
    string? CustomerName,
    long? VehicleId,
    string? VehiclePlate,
    DateOnly InvoiceDate,
    DateOnly? DueDate,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal GrandTotal,
    decimal PaidAmount,
    decimal BalanceDue,
    string? Notes,
    DateTime? PostedAt,
    DateTime CreatedAt,
    IReadOnlyList<SalesInvoiceLineDto> Lines,
    IReadOnlyList<SalesPaymentDto> Payments,
    IReadOnlyList<SalesReturnSummaryDto> Returns,
    long? ServiceOrderId);

public sealed record SalesReturnListItemDto(
    long Id,
    string ReturnNumber,
    DateOnly ReturnDate,
    long OriginalInvoiceId,
    string OriginalInvoiceNumber,
    string? CustomerName,
    decimal GrandTotal,
    string? Reason,
    byte Status);

public sealed record ReceivablesAgingBucketDto(
    string Key,
    string Label,
    int InvoiceCount,
    decimal TotalBalance);

public sealed record ReceivablesAgingReportDto(
    IReadOnlyList<ReceivablesAgingBucketDto> Buckets,
    decimal TotalOutstanding,
    int TotalInvoices,
    int OverdueCount);

public sealed record CreateSalesReturnLineRequest(long OriginalLineId, decimal Quantity);

public sealed record CreateSalesReturnRequest(
    long InvoiceId,
    string? Reason,
    IReadOnlyList<CreateSalesReturnLineRequest> Lines);

public sealed record CreateSalesReturnResultDto(
    long ReturnId,
    string ReturnNumber,
    decimal GrandTotal);

public sealed record RecordInvoicePaymentRequest(
    byte PaymentMethodId,
    decimal Amount,
    string? ReferenceNumber);

public sealed record SalesPaymentListItemDto(
    long Id,
    string PaymentNumber,
    string MethodName,
    string? CustomerName,
    decimal Amount,
    DateOnly PaymentDate,
    string? ReferenceNumber,
    long? InvoiceId,
    string? InvoiceNumber,
    DateTime CreatedAt);

public sealed record DailySalesRowDto(
    DateOnly Date,
    int InvoiceCount,
    decimal GrossSales,
    decimal DiscountTotal,
    decimal TaxTotal,
    decimal NetSales,
    int PosCount,
    int ServiceCount,
    decimal CogsTotal,
    decimal ReturnsTotal = 0);

public sealed record DailySalesReportDto(
    DateOnly From,
    DateOnly To,
    long BranchId,
    IReadOnlyList<DailySalesRowDto> Rows,
    int TotalInvoices,
    decimal TotalGross,
    decimal TotalDiscount,
    decimal TotalTax,
    decimal TotalNet,
    decimal TotalReturns,
    decimal TotalCogs);

public sealed record AuditEventDto(
    long Id,
    DateTime OccurredAt,
    long? UserId,
    string Action,
    string? OldValues,
    string? NewValues);

public sealed record BnplSettlementListItemDto(
    long Id,
    string SettlementNumber,
    byte Status,
    byte PaymentMethodId,
    string MethodName,
    string? MethodNameAr,
    string PlatformReference,
    decimal Amount,
    DateOnly ExpectedSettlementDate,
    DateOnly? SettledDate,
    long SalesInvoiceId,
    string InvoiceNumber,
    string? CustomerName,
    DateTime CreatedAt);

public sealed record SettleBnplSettlementRequest(
    DateOnly? SettledDate,
    string? BankReference);
