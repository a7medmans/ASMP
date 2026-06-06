using ASMP.Application.Modules.Reports.Dtos;
using ASMP.Application.Modules.Sales.Dtos;

namespace ASMP.Application.Modules.Purchases.Dtos;

/** حزمة تصدير تقرير المشتريات من شاشة التقارير */
public sealed record PurchaseReportWorkbookPackageDto(
    PurchaseInvoicesExportBundleDto Bundle,
    PurchaseAnalyticsDto Analytics,
    SalesReportExportContextDto Context,
    string? ActiveFilterNote,
    string TrendGroupByLabel);

public sealed record PurchaseInvoicesExportBundleDto(
    DateOnly? DateFrom,
    DateOnly? DateTo,
    string BranchName,
    int ExportedCount,
    long TotalMatched,
    DateTime ExportedAtUtc,
    IReadOnlyList<PurchaseInvoiceExportHeaderDto> Invoices,
    IReadOnlyList<PurchaseInvoiceExportLineDto> Lines,
    IReadOnlyList<PurchaseInvoiceExportPaymentDto> Payments,
    IReadOnlyList<PurchaseInvoiceExportReturnDto> Returns,
    IReadOnlyList<PurchaseInvoiceExportReturnLineDto> ReturnLines,
    IReadOnlyList<PurchaseSupplierSummaryDto> SupplierSummaries,
    IReadOnlyList<PurchaseOpenApInvoiceDto> OpenInvoices,
    IReadOnlyList<ApAgingExportRowDto> ApAging);

public sealed record PurchaseInvoiceExportHeaderDto(
    string InvoiceNumber,
    string? SupplierInvoiceNumber,
    DateOnly InvoiceDate,
    DateOnly? DueDate,
    DateTime? PostedAt,
    DateTime CreatedAt,
    byte Status,
    long SupplierId,
    string SupplierCode,
    string SupplierName,
    string? SupplierPhone,
    string? SupplierTaxNumber,
    string? SupplierContactPerson,
    int PaymentTermsDays,
    decimal Subtotal,
    decimal TaxAmount,
    decimal GrandTotal,
    decimal PaidAmount,
    decimal ReturnsTotal,
    decimal NetAfterReturns,
    decimal BalanceDue,
    int? DaysOverdue,
    string PaymentStatusLabel,
    string? OrderNumber,
    string? GrnNumber,
    long? JournalEntryId,
    string? AttachmentUrl,
    string? PaymentMethodsSummary,
    string? Notes);

public sealed record PurchaseInvoiceExportLineDto(
    string InvoiceNumber,
    DateOnly InvoiceDate,
    string SupplierName,
    string SupplierCode,
    int LineNumber,
    string? Sku,
    string? Barcode,
    string ProductName,
    string? ProductNameAr,
    string UnitOfMeasure,
    decimal Quantity,
    decimal UnitCost,
    decimal LineSubtotal,
    decimal TaxRate,
    decimal TaxAmount,
    decimal LineTotal,
    string? CategoryName = null);

public sealed record PurchaseInvoiceExportPaymentDto(
    string PaymentNumber,
    DateOnly PaymentDate,
    string InvoiceNumber,
    string SupplierName,
    string MethodName,
    decimal Amount,
    string? ReferenceNumber);

public sealed record PurchaseInvoiceExportReturnDto(
    string ReturnNumber,
    DateOnly ReturnDate,
    string InvoiceNumber,
    string SupplierName,
    decimal Subtotal,
    decimal TaxAmount,
    decimal GrandTotal,
    string? Reason,
    long? JournalEntryId);

public sealed record PurchaseInvoiceExportReturnLineDto(
    string ReturnNumber,
    string InvoiceNumber,
    DateOnly ReturnDate,
    string SupplierName,
    int LineNumber,
    string? Sku,
    string ProductName,
    decimal Quantity,
    decimal UnitCost,
    decimal TaxAmount,
    decimal LineTotal);

public sealed record PurchaseSupplierSummaryDto(
    long SupplierId,
    string SupplierCode,
    string SupplierName,
    string? SupplierTaxNumber,
    int InvoiceCount,
    decimal Subtotal,
    decimal TaxAmount,
    decimal GrandTotal,
    decimal PaidAmount,
    decimal ReturnsTotal,
    decimal BalanceDue);

public sealed record PurchaseOpenApInvoiceDto(
    string InvoiceNumber,
    string SupplierName,
    string? SupplierTaxNumber,
    DateOnly InvoiceDate,
    DateOnly? DueDate,
    int? DaysOverdue,
    decimal GrandTotal,
    decimal PaidAmount,
    decimal ReturnsTotal,
    decimal BalanceDue,
    byte Status);

public sealed record ApAgingExportRowDto(
    string BucketLabel,
    int InvoiceCount,
    decimal TotalBalance);

public sealed record PurchaseExportFileDto(
    byte[] Content,
    string ContentType,
    string FileName);
