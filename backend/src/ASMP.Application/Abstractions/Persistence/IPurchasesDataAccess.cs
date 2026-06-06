using ASMP.Application.Modules.Purchases.Dtos;

namespace ASMP.Application.Abstractions.Persistence;

public interface IPurchasesDataAccess
{
    Task<string> NextPurchaseInvoiceNumberAsync(long branchId, CancellationToken ct = default);
    Task<string> NextSupplierInvoiceReferenceAsync(long branchId, CancellationToken ct = default);
    Task<bool> SupplierInvoiceNumberExistsAsync(long branchId, string number, long? excludeInvoiceId, CancellationToken ct = default);
    Task<bool> SupplierCodeExistsAsync(string code, long? excludeId, CancellationToken ct = default);
    Task AdjustSupplierBalanceAsync(long supplierId, long branchId, decimal delta, CancellationToken ct = default);
    Task<decimal> GetSupplierBalanceAsync(long supplierId, long branchId, CancellationToken ct = default);
    Task<decimal> GetSupplierApplicableCreditAsync(long supplierId, long branchId, CancellationToken ct = default);
    Task<PurchaseReportDto> GetPurchaseReportAsync(long branchId, DateOnly from, DateOnly to, CancellationToken ct = default);
    Task<string> NextPurchaseReturnNumberAsync(long branchId, CancellationToken ct = default);
    Task<Dictionary<long, decimal>> GetReturnedQuantitiesByLineAsync(long invoiceId, CancellationToken ct = default);
    Task<decimal> GetReturnedTotalByInvoiceAsync(long invoiceId, CancellationToken ct = default);
    Task<string> NextPurchaseOrderNumberAsync(long branchId, CancellationToken ct = default);
    Task<string> NextGrnNumberAsync(long branchId, CancellationToken ct = default);
    Task<Dictionary<long, decimal>> GetReceivedQuantitiesByPoLineAsync(long orderId, CancellationToken ct = default);
    Task<Dictionary<long, decimal>> GetInvoicedQuantitiesByGrnLineAsync(long grnId, CancellationToken ct = default);
    Task UpdatePurchaseOrderReceiptStatusAsync(long orderId, CancellationToken ct = default);
}
