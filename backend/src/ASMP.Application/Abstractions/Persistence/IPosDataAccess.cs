using ASMP.Application.Modules.Sales.Dtos;

namespace ASMP.Application.Abstractions.Persistence;

public interface IPosDataAccess
{
    Task<string> NextPosInvoiceNumberAsync(long branchId, CancellationToken ct = default);
    Task<string> NextPaymentNumberAsync(long branchId, CancellationToken ct = default);
    Task<string> NextBnplSettlementNumberAsync(long branchId, CancellationToken ct = default);
    Task<IReadOnlyList<PosSuggestionDto>> GetSuggestionsAsync(long branchId, int limit, CancellationToken ct = default);
    Task<IReadOnlyList<PaymentMethodDto>> ListPaymentMethodsAsync(CancellationToken ct = default);
    Task<string> GetBranchDisplayNameAsync(long branchId, CancellationToken ct = default);
}
