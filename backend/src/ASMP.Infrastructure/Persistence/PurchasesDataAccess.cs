using System.Security.Cryptography;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Modules.Purchases.Dtos;
using ASMP.Application.Common;
using ASMP.Domain.Purchases;
using ASMP.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Infrastructure.Persistence;

internal sealed class PurchasesDataAccess(AsmpDbContext db) : IPurchasesDataAccess
{
    public async Task<string> NextPurchaseInvoiceNumberAsync(long branchId, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var prefix = $"PUR-{today:yyyyMMdd}-";
        var last = await db.PurchaseInvoices
            .Where(i => i.BranchId == branchId && i.InvoiceNumber.StartsWith(prefix))
            .OrderByDescending(i => i.InvoiceNumber)
            .Select(i => i.InvoiceNumber)
            .FirstOrDefaultAsync(ct);

        var seq = 1;
        if (last is not null && last.Length > prefix.Length && int.TryParse(last[prefix.Length..], out var n))
            seq = n + 1;

        return $"{prefix}{seq:D4}";
    }

    public async Task<string> NextSupplierInvoiceReferenceAsync(long branchId, CancellationToken ct = default)
    {
        for (var attempt = 0; attempt < 25; attempt++)
        {
            var suffix = Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToUpperInvariant();
            var candidate = $"SREF-{suffix}";
            if (!await SupplierInvoiceNumberExistsAsync(branchId, candidate, null, ct))
                return candidate;
        }

        var fallback = $"SREF-{DateTime.UtcNow:yyyyMMddHHmmss}";
        if (!await SupplierInvoiceNumberExistsAsync(branchId, fallback, null, ct))
            return fallback;

        return $"SREF-{Guid.NewGuid():N}"[..13].ToUpperInvariant();
    }

    public Task<bool> SupplierInvoiceNumberExistsAsync(
        long branchId, string number, long? excludeInvoiceId, CancellationToken ct = default)
    {
        var trimmed = number.Trim();
        if (trimmed.Length == 0) return Task.FromResult(false);

        return db.PurchaseInvoices.AnyAsync(
            i => i.BranchId == branchId
                 && i.SupplierInvoiceNumber == trimmed
                 && (excludeInvoiceId == null || i.Id != excludeInvoiceId),
            ct);
    }

    public Task<bool> SupplierCodeExistsAsync(string code, long? excludeId, CancellationToken ct = default) =>
        db.Suppliers.AnyAsync(s => s.Code == code && !s.IsDeleted && (excludeId == null || s.Id != excludeId), ct);

    private async Task<SupplierBranchAccount> EnsureSupplierAccountAsync(long supplierId, long branchId, CancellationToken ct = default)
    {
        var account = await db.SupplierBranchAccounts
            .FirstOrDefaultAsync(a => a.SupplierId == supplierId && a.BranchId == branchId, ct);
        if (account is not null) return account;

        account = new SupplierBranchAccount
        {
            SupplierId = supplierId,
            BranchId = branchId,
            Balance = 0,
            CreditLimit = 0,
        };
        db.SupplierBranchAccounts.Add(account);
        await db.SaveChangesAsync(ct);
        return account;
    }

    public async Task AdjustSupplierBalanceAsync(long supplierId, long branchId, decimal delta, CancellationToken ct = default)
    {
        var account = await EnsureSupplierAccountAsync(supplierId, branchId, ct);
        account.Balance += delta;
        await db.SaveChangesAsync(ct);
    }

    public async Task<decimal> GetSupplierBalanceAsync(long supplierId, long branchId, CancellationToken ct = default)
    {
        var account = await db.SupplierBranchAccounts.AsNoTracking()
            .FirstOrDefaultAsync(a => a.SupplierId == supplierId && a.BranchId == branchId, ct);
        return account?.Balance ?? 0;
    }

    public async Task<decimal> GetSupplierApplicableCreditAsync(long supplierId, long branchId, CancellationToken ct = default)
    {
        var branchBalance = await GetSupplierBalanceAsync(supplierId, branchId, ct);
        var fromNegative = SupplierCredit.AvailableCredit(branchBalance);

        var openStatuses = new[]
        {
            PurchaseInvoiceStatus.Posted,
            PurchaseInvoiceStatus.PartiallyPaid,
            PurchaseInvoiceStatus.Paid,
        };

        var invoices = await db.PurchaseInvoices.AsNoTracking()
            .Where(i => i.SupplierId == supplierId && i.BranchId == branchId && openStatuses.Contains(i.Status))
            .Select(i => new { i.Id, i.GrandTotal, i.PaidAmount })
            .ToListAsync(ct);

        decimal openDueTotal = 0;
        foreach (var inv in invoices)
        {
            var returned = await GetReturnedTotalByInvoiceAsync(inv.Id, ct);
            var due = inv.GrandTotal - inv.PaidAmount - returned;
            if (due > 0.01m) openDueTotal += due;
        }

        var creditApplied = await db.Payments.AsNoTracking()
            .Where(p => p.SupplierId == supplierId && p.BranchId == branchId
                && p.PaymentType == PaymentType.SupplierCreditApplication)
            .SumAsync(p => p.Amount, ct);

        var fromNetting = Math.Max(0, openDueTotal - branchBalance - creditApplied);
        return Math.Max(fromNegative, fromNetting);
    }

    public async Task<PurchaseReportDto> GetPurchaseReportAsync(
        long branchId, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var postedStatuses = new[]
        {
            PurchaseInvoiceStatus.Posted,
            PurchaseInvoiceStatus.PartiallyPaid,
            PurchaseInvoiceStatus.Paid,
        };

        var invoices = await db.PurchaseInvoices
            .AsNoTracking()
            .Include(i => i.Supplier)
            .Where(i => i.BranchId == branchId &&
                        i.InvoiceDate >= from &&
                        i.InvoiceDate <= to &&
                        postedStatuses.Contains(i.Status))
            .Select(i => new
            {
                i.InvoiceDate,
                i.SupplierId,
                SupplierName = i.Supplier.NameAr ?? i.Supplier.Name,
                i.GrandTotal,
                i.TaxAmount,
                i.PaidAmount,
            })
            .ToListAsync(ct);

        var rows = invoices
            .GroupBy(i => i.InvoiceDate)
            .Select(g => new PurchaseReportRowDto(
                g.Key,
                g.Count(),
                g.Sum(x => x.GrandTotal),
                g.Sum(x => x.TaxAmount),
                g.Sum(x => x.PaidAmount)))
            .OrderBy(r => r.Date)
            .ToList();

        var supplierDtos = invoices
            .GroupBy(i => i.SupplierId)
            .Select(g => new SupplierPurchaseTotalDto(
                g.Key,
                g.First().SupplierName,
                g.Sum(x => x.GrandTotal)))
            .OrderByDescending(x => x.TotalPurchases)
            .Take(10)
            .ToList();

        return new PurchaseReportDto(
            from, to, branchId, rows,
            rows.Sum(r => r.InvoiceCount),
            rows.Sum(r => r.TotalPurchases),
            rows.Sum(r => r.TaxTotal),
            rows.Sum(r => r.PaidTotal),
            supplierDtos);
    }

    public async Task<string> NextPurchaseReturnNumberAsync(long branchId, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var prefix = $"PRET-{today:yyyyMMdd}-";
        var last = await db.PurchaseReturns
            .Where(r => r.BranchId == branchId && r.ReturnNumber.StartsWith(prefix))
            .OrderByDescending(r => r.ReturnNumber)
            .Select(r => r.ReturnNumber)
            .FirstOrDefaultAsync(ct);

        var seq = 1;
        if (last is not null && last.Length > prefix.Length && int.TryParse(last[prefix.Length..], out var n))
            seq = n + 1;

        return $"{prefix}{seq:D4}";
    }

    public async Task<Dictionary<long, decimal>> GetReturnedQuantitiesByLineAsync(long invoiceId, CancellationToken ct = default)
    {
        return await db.PurchaseReturnLines
            .Where(l => l.Return.OriginalInvoiceId == invoiceId)
            .GroupBy(l => l.OriginalLineId)
            .Select(g => new { LineId = g.Key, Qty = g.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.LineId, x => x.Qty, ct);
    }

    public Task<decimal> GetReturnedTotalByInvoiceAsync(long invoiceId, CancellationToken ct = default) =>
        db.PurchaseReturns
            .Where(r => r.OriginalInvoiceId == invoiceId)
            .SumAsync(r => r.GrandTotal, ct);

    public async Task<string> NextPurchaseOrderNumberAsync(long branchId, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var prefix = $"PO-{today:yyyyMMdd}-";
        var last = await db.PurchaseOrders
            .Where(o => o.BranchId == branchId && o.OrderNumber.StartsWith(prefix))
            .OrderByDescending(o => o.OrderNumber)
            .Select(o => o.OrderNumber)
            .FirstOrDefaultAsync(ct);

        var seq = 1;
        if (last is not null && last.Length > prefix.Length && int.TryParse(last[prefix.Length..], out var n))
            seq = n + 1;

        return $"{prefix}{seq:D4}";
    }

    public async Task<string> NextGrnNumberAsync(long branchId, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var prefix = $"GRN-{today:yyyyMMdd}-";
        var last = await db.GoodsReceiptNotes
            .Where(g => g.BranchId == branchId && g.GrnNumber.StartsWith(prefix))
            .OrderByDescending(g => g.GrnNumber)
            .Select(g => g.GrnNumber)
            .FirstOrDefaultAsync(ct);

        var seq = 1;
        if (last is not null && last.Length > prefix.Length && int.TryParse(last[prefix.Length..], out var n))
            seq = n + 1;

        return $"{prefix}{seq:D4}";
    }

    public async Task<Dictionary<long, decimal>> GetReceivedQuantitiesByPoLineAsync(long orderId, CancellationToken ct = default)
    {
        return await db.GoodsReceiptLines
            .Where(l => l.Grn.PurchaseOrderId == orderId && l.Grn.Status == GoodsReceiptStatus.Posted)
            .GroupBy(l => l.PoLineId)
            .Select(g => new { PoLineId = g.Key, Qty = g.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.PoLineId, x => x.Qty, ct);
    }

    public async Task<Dictionary<long, decimal>> GetInvoicedQuantitiesByGrnLineAsync(long grnId, CancellationToken ct = default)
    {
        return await db.PurchaseInvoiceLines
            .Where(l => l.GrnLineId != null && l.Invoice.GoodsReceiptId == grnId &&
                l.Invoice.Status != PurchaseInvoiceStatus.Void && l.Invoice.Status != PurchaseInvoiceStatus.Draft)
            .GroupBy(l => l.GrnLineId!.Value)
            .Select(g => new { GrnLineId = g.Key, Qty = g.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.GrnLineId, x => x.Qty, ct);
    }

    public async Task UpdatePurchaseOrderReceiptStatusAsync(long orderId, CancellationToken ct = default)
    {
        var order = await db.PurchaseOrders.Include(o => o.Lines).FirstOrDefaultAsync(o => o.Id == orderId, ct);
        if (order is null || order.Status is PurchaseOrderStatus.Draft or PurchaseOrderStatus.Cancelled) return;

        var received = await GetReceivedQuantitiesByPoLineAsync(orderId, ct);
        var allReceived = order.Lines.All(l =>
        {
            received.TryGetValue(l.Id, out var qty);
            return qty >= l.Quantity - 0.0001m;
        });
        var anyReceived = order.Lines.Any(l =>
        {
            received.TryGetValue(l.Id, out var qty);
            return qty > 0;
        });

        order.Status = allReceived
            ? PurchaseOrderStatus.FullyReceived
            : anyReceived
                ? PurchaseOrderStatus.PartiallyReceived
                : PurchaseOrderStatus.Approved;

        await db.SaveChangesAsync(ct);
    }
}
