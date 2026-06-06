using ASMP.Application.Abstractions.Accounting;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Common;
using ASMP.Domain.Common;using ASMP.Domain.Accounting;
using ASMP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Infrastructure.Accounting;

internal sealed class JournalPostingService(AsmpDbContext db, IAccountingDataAccess data) : IJournalPostingService
{
    private static readonly string[] StandardCodes =
    [
        "1110", "1200", "1300", "1400", "2100", "2200", "4100", "5000", "6100",
    ];

    public async Task<Result<long>> PostAsync(PostJournalRequest request, long userId, CancellationToken ct = default)
    {
        if (request.Lines.Count < 2)
            return Error.Validation("Journal.MinLines", "يجب أن يحتوي القيد على سطرين على الأقل");

        if (!string.IsNullOrEmpty(request.IdempotencyKey))
        {
            var existing = await data.FindJournalByIdempotencyAsync(request.IdempotencyKey, ct);
            if (existing.HasValue) return existing.Value;
        }

        var totalDebit = request.Lines.Sum(l => l.Debit);
        var totalCredit = request.Lines.Sum(l => l.Credit);
        if (Math.Abs(totalDebit - totalCredit) > 0.01m)
            return Error.Validation("Journal.Unbalanced", "القيد غير متوازن (مدين ≠ دائن)");
        if (totalDebit <= 0)
            return Error.Validation("Journal.Zero", "مبالغ القيد يجب أن تكون أكبر من صفر");

        var accountIds = request.Lines.Select(l => l.AccountId).Distinct().ToList();
        var accounts = await db.ChartOfAccounts.AsNoTracking()
            .Where(a => accountIds.Contains(a.Id) && a.IsActive && a.IsPostable)
            .ToDictionaryAsync(a => a.Id, ct);
        if (accounts.Count != accountIds.Count)
            return Error.Validation("Journal.InvalidAccount", "حساب غير صالح أو غير قابل للترحيل");

        var fiscalPeriodId = await data.FindOpenFiscalPeriodIdForDateAsync(request.BranchId, request.EntryDate, ct);
        if (!fiscalPeriodId.HasValue)
            return Error.Validation(
                "FiscalPeriod.Closed",
                "لا توجد فترة مالية مفتوحة لتاريخ القيد — أنشئ فترة أو اختر تاريخاً ضمن فترة مفتوحة");

        int? fiscalId = fiscalPeriodId.Value <= int.MaxValue ? (int)fiscalPeriodId.Value : null;

        var entry = new JournalEntry
        {
            BranchId = request.BranchId,
            EntryNumber = await data.NextJournalEntryNumberAsync(request.BranchId, ct),
            EntryDate = request.EntryDate,
            FiscalPeriodId = fiscalId,
            Description = request.Description.Trim(),
            ReferenceType = request.ReferenceType,
            ReferenceId = request.ReferenceId,
            Status = JournalEntryStatus.Posted,
            TotalDebit = totalDebit,
            TotalCredit = totalCredit,
            PostedAt = DateTime.UtcNow,
            PostedBy = userId,
            IdempotencyKey = request.IdempotencyKey,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId,
        };

        var lineNum = 1;
        foreach (var draft in request.Lines)
        {
            if (draft.Debit > 0 && draft.Credit > 0)
                return Error.Validation("Journal.InvalidLine", "السطر يجب أن يكون مديناً أو دائناً فقط");
            if (draft.Debit <= 0 && draft.Credit <= 0)
                return Error.Validation("Journal.InvalidLine", "مبلغ السطر مطلوب");

            entry.Lines.Add(new JournalEntryLine
            {
                LineNumber = lineNum++,
                AccountId = draft.AccountId,
                Description = draft.Description,
                DebitAmount = draft.Debit,
                CreditAmount = draft.Credit,
                CustomerId = draft.CustomerId,
                SupplierId = draft.SupplierId,
            });
        }

        db.JournalEntries.Add(entry);
        await db.SaveChangesAsync(ct);
        return entry.Id;
    }

    public async Task<Result<long>> PostFromRulesAsync(
        long branchId, DateOnly entryDate, string description, string documentType,
        long referenceId, IReadOnlyList<DocumentPostingLine> lines, string? idempotencyKey,
        long userId, CancellationToken ct = default)
    {
        var rules = await db.PostingRules.AsNoTracking()
            .Where(r => r.IsActive && r.DocumentType == documentType)
            .OrderBy(r => r.Priority)
            .ToListAsync(ct);

        if (rules.Count == 0)
            return Error.NotFound("PostingRules.NotFound", $"لا توجد قواعد ترحيل لـ {documentType}");

        var drafts = new List<JournalLineDraft>();
        foreach (var line in lines.Where(l => l.Amount > 0))
        {
            var rule = rules.FirstOrDefault(r =>
                string.Equals(r.LineType, line.LineType, StringComparison.OrdinalIgnoreCase));
            if (rule is null)
                return Error.NotFound("PostingRules.LineMissing", $"قاعدة ترحيل مفقودة: {line.LineType}");

            if (rule.DebitAccountId.HasValue)
                drafts.Add(new JournalLineDraft(rule.DebitAccountId.Value, line.Amount, 0,
                    rule.Description, line.CustomerId, line.SupplierId));
            if (rule.CreditAccountId.HasValue)
                drafts.Add(new JournalLineDraft(rule.CreditAccountId.Value, 0, line.Amount,
                    rule.Description, line.CustomerId, line.SupplierId));
        }

        return await PostAsync(new PostJournalRequest(
            branchId, entryDate, description, documentType, referenceId, drafts, idempotencyKey), userId, ct);
    }

    public async Task<Result<long>> PostSalesInvoiceAsync(
        long branchId, long invoiceId, DateOnly invoiceDate, decimal subtotal, decimal taxAmount,
        decimal cogsAmount, long? customerId, long userId, CancellationToken ct = default)
    {
        var codes = await data.GetAccountIdsByCodesAsync(StandardCodes, ct);
        var lines = new List<DocumentPostingLine>();
        var netRevenue = subtotal;
        if (netRevenue > 0)
            lines.Add(new("subtotal", netRevenue, customerId, null));
        if (taxAmount > 0)
            lines.Add(new("tax", taxAmount, customerId, null));
        if (cogsAmount > 0)
            lines.Add(new("cogs", cogsAmount, null, null));

        if (lines.Count == 0)
            return Error.Validation("Journal.NoAmount", "لا يوجد مبلغ للترحيل");

        return await PostFromRulesAsync(branchId, invoiceDate,
            $"ترحيل فاتورة مبيعات #{invoiceId}", "sales_invoice", invoiceId, lines,
            $"sales_invoice-{invoiceId}", userId, ct);
    }

    public async Task<Result<long>> PostPurchaseInvoiceAsync(
        long branchId, long invoiceId, DateOnly invoiceDate, decimal subtotal, decimal taxAmount,
        long supplierId, long userId, CancellationToken ct = default)
    {
        var lines = new List<DocumentPostingLine>();
        if (subtotal > 0) lines.Add(new("subtotal", subtotal, null, supplierId));
        if (taxAmount > 0) lines.Add(new("tax", taxAmount, null, supplierId));
        if (lines.Count == 0)
            return Error.Validation("Journal.NoAmount", "لا يوجد مبلغ للترحيل");

        return await PostFromRulesAsync(branchId, invoiceDate,
            $"ترحيل فاتورة شراء #{invoiceId}", "purchase_invoice", invoiceId, lines,
            $"purchase_invoice-{invoiceId}", userId, ct);
    }

    public Task<Result<long>> PostCustomerPaymentAsync(
        long branchId, long paymentId, DateOnly paymentDate, decimal amount, long? customerId,
        long userId, CancellationToken ct = default) =>
        PostCustomerPaymentAsync(branchId, paymentId, paymentDate, amount, customerId,
            PaymentSettlementKind.ImmediateCash, userId, ct);

    public Task<Result<long>> PostCustomerPaymentAsync(
        long branchId, long paymentId, DateOnly paymentDate, decimal amount, long? customerId,
        PaymentSettlementKind settlementKind, long userId, CancellationToken ct = default)
    {
        var docType = PaymentMethodSettlement.CustomerPaymentDocumentType(settlementKind);
        return PostFromRulesAsync(branchId, paymentDate, $"تحصيل #{paymentId}", docType,
            paymentId, [new("amount", amount, customerId, null)],
            $"customer_payment-{paymentId}", userId, ct);
    }

    public Task<Result<long>> PostSupplierPaymentAsync(
        long branchId, long paymentId, DateOnly paymentDate, decimal amount, long supplierId,
        long userId, CancellationToken ct = default) =>
        PostFromRulesAsync(branchId, paymentDate, $"دفع مورد #{paymentId}", "supplier_payment",
            paymentId, [new("amount", amount, null, supplierId)],
            $"supplier_payment-{paymentId}", userId, ct);

    public async Task<Result<long>> PostExpenseAsync(
        long branchId, long expenseId, DateOnly expenseDate, decimal amount, decimal taxAmount,
        long expenseAccountId, long userId, CancellationToken ct = default)
    {
        var total = amount + taxAmount;
        if (total <= 0) return Error.Validation("Journal.NoAmount", "لا يوجد مبلغ للترحيل");

        var cashId = await data.GetAccountIdByCodeAsync("1110", ct);
        if (!cashId.HasValue) return Error.NotFound("Account.NotFound", "حساب الصندوق غير موجود");

        var drafts = new List<JournalLineDraft>
        {
            new(expenseAccountId, total, 0, "مصروف"),
            new(cashId.Value, 0, total, "صرف نقدي"),
        };

        return await PostAsync(new PostJournalRequest(
            branchId, expenseDate, $"ترحيل مصروف #{expenseId}", "expense", expenseId, drafts,
            $"expense-{expenseId}"), userId, ct);
    }

    public async Task<Result<long>> VoidJournalEntryAsync(
        long journalEntryId,
        DateOnly reversalDate,
        string description,
        string referenceType,
        long referenceId,
        string idempotencyKey,
        long userId,
        CancellationToken ct = default)
    {
        var existingReversal = await data.FindJournalByIdempotencyAsync(idempotencyKey, ct);
        if (existingReversal.HasValue)
            return existingReversal.Value;

        var original = await db.JournalEntries
            .Include(e => e.Lines)
            .FirstOrDefaultAsync(e => e.Id == journalEntryId, ct);
        if (original is null)
            return Error.NotFound("Journal.NotFound", "قيد اليومية غير موجود");
        if (original.Status != JournalEntryStatus.Posted)
            return Error.Validation("Journal.NotVoidable", "لا يمكن إلغاء قيد غير مرحّل أو ملغى مسبقاً");
        if (original.Lines.Count < 2)
            return Error.Validation("Journal.Invalid", "قيد اليومية غير صالح للإلغاء");

        var reversalLines = original.Lines
            .OrderBy(l => l.LineNumber)
            .Select(l => new JournalLineDraft(
                l.AccountId,
                l.CreditAmount,
                l.DebitAmount,
                l.Description,
                l.CustomerId,
                l.SupplierId))
            .ToList();

        var reversalResult = await PostAsync(
            new PostJournalRequest(
                original.BranchId,
                reversalDate,
                description,
                referenceType,
                referenceId,
                reversalLines,
                idempotencyKey),
            userId,
            ct);
        if (reversalResult.IsFailure) return reversalResult.Error;

        original.Status = JournalEntryStatus.Void;
        await db.SaveChangesAsync(ct);
        return reversalResult.Value;
    }

    public Task<Result<long>> PostBnplSettlementPayoutAsync(
        long branchId, long settlementId, DateOnly settlementDate, decimal amount,
        long userId, CancellationToken ct = default) =>
        PostFromRulesAsync(branchId, settlementDate, $"تسوية تابي/تمارا #{settlementId}",
            "bnpl_settlement_payout", settlementId, [new("amount", amount, null, null)],
            $"bnpl_settlement-{settlementId}", userId, ct);

    public Task<Result<long>> PostPurchaseReturnAsync(
        long branchId, long returnId, DateOnly returnDate, decimal subtotal, decimal taxAmount,
        long supplierId, long userId, CancellationToken ct = default)
    {
        var lines = new List<DocumentPostingLine>();
        if (subtotal > 0) lines.Add(new("subtotal", subtotal, null, supplierId));
        if (taxAmount > 0) lines.Add(new("tax", taxAmount, null, supplierId));
        if (lines.Count == 0)
            return Task.FromResult<Result<long>>(Error.Validation("Journal.NoAmount", "لا يوجد مبلغ للترحيل"));

        return PostFromRulesAsync(branchId, returnDate,
            $"مرتجع مشتريات #{returnId}", "purchase_return", returnId, lines,
            $"purchase_return-{returnId}", userId, ct);
    }

    public async Task<Result<long>> PostSupplierRefundAsync(
        long branchId, long paymentId, DateOnly paymentDate, decimal amount, long supplierId,
        byte paymentMethodId, long userId, CancellationToken ct = default)
    {
        var method = await db.PaymentMethods.AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == paymentMethodId, ct);
        var kind = method is not null
            ? PaymentMethodSettlement.Resolve(method.Code)
            : PaymentSettlementKind.ImmediateCash;
        var docType = PaymentMethodSettlement.SupplierRefundDocumentType(kind);
        return await PostFromRulesAsync(branchId, paymentDate, $"استرداد من مورد #{paymentId}", docType,
            paymentId, [new("amount", amount, null, supplierId)],
            $"supplier_refund-{paymentId}", userId, ct);
    }

    public async Task<Result<long>> PostSupplierCreditApplicationAsync(
        long branchId, long paymentId, DateOnly paymentDate, decimal amount, long supplierId,
        long userId, CancellationToken ct = default)
    {
        var apId = await data.GetAccountIdByCodeAsync("2100", ct);
        if (!apId.HasValue)
            return Error.NotFound("Account.NotFound", "حساب ذمم الموردين غير موجود");

        return await PostAsync(new PostJournalRequest(
            branchId, paymentDate, $"تطبيق رصيد مسترد #{paymentId}", "supplier_credit_application", paymentId,
            [
                new JournalLineDraft(apId.Value, amount, 0, "تسوية فاتورة", null, supplierId),
                new JournalLineDraft(apId.Value, 0, amount, "استخدام رصيد مسترد", null, supplierId),
            ],
            $"supplier_credit_application-{paymentId}"), userId, ct);
    }
}
