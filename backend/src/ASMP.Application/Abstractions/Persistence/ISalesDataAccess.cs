using ASMP.Application.Modules.Sales.Dtos;

namespace ASMP.Application.Abstractions.Persistence;

public interface ISalesDataAccess
{
    Task<string> NextReturnNumberAsync(long branchId, CancellationToken ct = default);
    Task<DailySalesReportDto> GetDailySalesReportAsync(
        long branchId, DateOnly from, DateOnly to, CancellationToken ct = default);
    Task<Dictionary<long, decimal>> GetReturnedQuantitiesByLineAsync(
        long invoiceId, CancellationToken ct = default);
    Task<IReadOnlyList<AuditEventDto>> ListAuditForInvoiceAsync(
        long invoiceId, CancellationToken ct = default);
}
