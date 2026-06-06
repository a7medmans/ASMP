using ASMP.Application.Common;
using ASMP.Domain.Common;

namespace ASMP.Application.Abstractions.Accounting;

public sealed record JournalLineDraft(
    long AccountId,
    decimal Debit,
    decimal Credit,
    string? Description = null,
    long? CustomerId = null,
    long? SupplierId = null);

public sealed record PostJournalRequest(
    long BranchId,
    DateOnly EntryDate,
    string Description,
    string ReferenceType,
    long ReferenceId,
    IReadOnlyList<JournalLineDraft> Lines,
    string? IdempotencyKey = null);

public sealed record DocumentPostingLine(
    string LineType,
    decimal Amount,
    long? CustomerId = null,
    long? SupplierId = null);

public interface IJournalPostingService
{
    Task<Result<long>> PostAsync(PostJournalRequest request, long userId, CancellationToken ct = default);

    Task<Result<long>> PostFromRulesAsync(
        long branchId,
        DateOnly entryDate,
        string description,
        string documentType,
        long referenceId,
        IReadOnlyList<DocumentPostingLine> lines,
        string? idempotencyKey,
        long userId,
        CancellationToken ct = default);

    Task<Result<long>> PostSalesInvoiceAsync(
        long branchId,
        long invoiceId,
        DateOnly invoiceDate,
        decimal subtotal,
        decimal taxAmount,
        decimal cogsAmount,
        long? customerId,
        long userId,
        CancellationToken ct = default);

    Task<Result<long>> PostPurchaseInvoiceAsync(
        long branchId,
        long invoiceId,
        DateOnly invoiceDate,
        decimal subtotal,
        decimal taxAmount,
        long supplierId,
        long userId,
        CancellationToken ct = default);

    Task<Result<long>> PostCustomerPaymentAsync(
        long branchId,
        long paymentId,
        DateOnly paymentDate,
        decimal amount,
        long? customerId,
        long userId,
        CancellationToken ct = default);

    Task<Result<long>> PostCustomerPaymentAsync(
        long branchId,
        long paymentId,
        DateOnly paymentDate,
        decimal amount,
        long? customerId,
        PaymentSettlementKind settlementKind,
        long userId,
        CancellationToken ct = default);

    Task<Result<long>> PostSupplierPaymentAsync(
        long branchId,
        long paymentId,
        DateOnly paymentDate,
        decimal amount,
        long supplierId,
        long userId,
        CancellationToken ct = default);

    Task<Result<long>> PostExpenseAsync(
        long branchId,
        long expenseId,
        DateOnly expenseDate,
        decimal amount,
        decimal taxAmount,
        long expenseAccountId,
        long userId,
        CancellationToken ct = default);

    /// <summary>يعكس قيداً مرحّلاً ويُعلّمه ملغى — يُرجع معرّف قيد العكس.</summary>
    Task<Result<long>> VoidJournalEntryAsync(
        long journalEntryId,
        DateOnly reversalDate,
        string description,
        string referenceType,
        long referenceId,
        string idempotencyKey,
        long userId,
        CancellationToken ct = default);

    Task<Result<long>> PostBnplSettlementPayoutAsync(
        long branchId,
        long settlementId,
        DateOnly settlementDate,
        decimal amount,
        long userId,
        CancellationToken ct = default);

    Task<Result<long>> PostPurchaseReturnAsync(
        long branchId,
        long returnId,
        DateOnly returnDate,
        decimal subtotal,
        decimal taxAmount,
        long supplierId,
        long userId,
        CancellationToken ct = default);

    Task<Result<long>> PostSupplierRefundAsync(
        long branchId,
        long paymentId,
        DateOnly paymentDate,
        decimal amount,
        long supplierId,
        byte paymentMethodId,
        long userId,
        CancellationToken ct = default);

    Task<Result<long>> PostSupplierCreditApplicationAsync(
        long branchId,
        long paymentId,
        DateOnly paymentDate,
        decimal amount,
        long supplierId,
        long userId,
        CancellationToken ct = default);
}
