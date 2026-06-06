namespace ASMP.Application.Modules.Sales.Dtos;

using ASMP.Application.Modules.Reports.Dtos;

public sealed record SalesInvoicesExportBundleDto(
    DateOnly? DateFrom,
    DateOnly? DateTo,
    string BranchName,
    int ExportedCount,
    long TotalMatched,
    IReadOnlyList<SalesInvoiceExportHeaderDto> Invoices,
    IReadOnlyList<SalesInvoiceExportLineDto> Lines,
    IReadOnlyList<SalesInvoiceExportPaymentDto> Payments,
    IReadOnlyList<SalesInvoiceExportReturnDto> Returns);

public sealed record SalesInvoiceExportHeaderDto(
    string InvoiceNumber,
    DateOnly InvoiceDate,
    DateOnly? DueDate,
    DateTime? PostedAt,
    byte InvoiceType,
    byte Status,
    byte PaymentStatus,
    long? CustomerId,
    string? CustomerName,
    string? CustomerPhone,
    string? CustomerTaxNumber,
    long? VehicleId,
    string? VehiclePlate,
    long? ServiceOrderId,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal GrandTotal,
    decimal PaidAmount,
    decimal BalanceDue,
    decimal CogsTotal,
    decimal GrossProfit,
    decimal ReturnsTotal,
    string? PaymentMethodsSummary,
    string? Notes);

public sealed record SalesInvoiceExportLineDto(
    string InvoiceNumber,
    DateOnly InvoiceDate,
    int LineNumber,
    string? Sku,
    string? Barcode,
    string Description,
    string LineKind,
    decimal Quantity,
    string UnitOfMeasure,
    decimal UnitPrice,
    decimal DiscountAmount,
    decimal LineSubtotal,
    decimal TaxRate,
    decimal TaxAmount,
    decimal LineTotal,
    decimal? LineCost,
    decimal? LineProfit,
    string? CustomerName = null,
    string? CategoryName = null);

public sealed record SalesReportExportContextDto(
    string OrganizationName,
    string? LogoUrl,
    string ReportTitle,
    string? ExportedByUsername,
    DateTime ExportedAtLocal);

/** حزمة تصدير تقرير المبيعات من شاشة التقارير — Excel/PDF متعدد الأقسام */
public sealed record SalesReportWorkbookPackageDto(
    SalesInvoicesExportBundleDto Bundle,
    SalesAnalyticsDto Analytics,
    SalesReportExportContextDto Context,
    string? ActiveFilterNote,
    string TrendGroupByLabel);

public sealed record SalesInvoiceExportPaymentDto(
    string PaymentNumber,
    DateOnly PaymentDate,
    string InvoiceNumber,
    string? CustomerName,
    string MethodName,
    decimal Amount,
    string? ReferenceNumber);

public sealed record SalesInvoiceExportReturnDto(
    string ReturnNumber,
    DateOnly ReturnDate,
    string InvoiceNumber,
    string? CustomerName,
    decimal GrandTotal,
    string? Reason,
    byte Status);

public sealed record SalesExportFileDto(
    byte[] Content,
    string ContentType,
    string FileName);
