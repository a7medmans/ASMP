using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Common;
using ASMP.Application.Modules.Sales.Dtos;
using ASMP.Domain.Products;
using ASMP.Domain.Sales;
using ASMP.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Infrastructure.Persistence;

internal sealed class PosDataAccess(AsmpDbContext db) : IPosDataAccess
{
    public async Task<string> NextPosInvoiceNumberAsync(long branchId, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var prefix = $"POS-{today:yyyyMMdd}-";
        var last = await db.Set<SalesInvoice>()
            .Where(i => i.BranchId == branchId && i.InvoiceNumber.StartsWith(prefix))
            .OrderByDescending(i => i.InvoiceNumber)
            .Select(i => i.InvoiceNumber)
            .FirstOrDefaultAsync(ct);

        var seq = 1;
        if (last is not null && last.Length > prefix.Length &&
            int.TryParse(last[prefix.Length..], out var n))
            seq = n + 1;

        return $"{prefix}{seq:D4}";
    }

    public async Task<string> NextPaymentNumberAsync(long branchId, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var prefix = $"PAY-{today:yyyyMMdd}-";
        var last = await db.Set<Payment>()
            .Where(p => p.BranchId == branchId && p.PaymentNumber.StartsWith(prefix))
            .OrderByDescending(p => p.PaymentNumber)
            .Select(p => p.PaymentNumber)
            .FirstOrDefaultAsync(ct);

        var seq = 1;
        if (last is not null && last.Length > prefix.Length &&
            int.TryParse(last[prefix.Length..], out var n))
            seq = n + 1;

        return $"{prefix}{seq:D4}";
    }

    public async Task<string> NextBnplSettlementNumberAsync(long branchId, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var prefix = $"BNPL-{today:yyyyMMdd}-";
        var last = await db.Set<BnplSettlement>()
            .Where(s => s.BranchId == branchId && s.SettlementNumber.StartsWith(prefix))
            .OrderByDescending(s => s.SettlementNumber)
            .Select(s => s.SettlementNumber)
            .FirstOrDefaultAsync(ct);

        var seq = 1;
        if (last is not null && last.Length > prefix.Length &&
            int.TryParse(last[prefix.Length..], out var n))
            seq = n + 1;

        return $"{prefix}{seq:D4}";
    }

    public async Task<IReadOnlyList<PosSuggestionDto>> GetSuggestionsAsync(long branchId, int limit, CancellationToken ct = default)
    {
        limit = limit is < 1 or > 20 ? 8 : limit;
        var rows = await db.Set<SalesInvoiceLine>()
            .Where(l => l.Invoice.BranchId == branchId &&
                        l.Invoice.Status != InvoiceStatus.Draft &&
                        l.ProductId != null)
            .Join(
                db.Set<Product>().AsNoTracking(),
                l => l.ProductId!.Value,
                p => p.Id,
                (l, p) => new
                {
                    ProductId = p.Id,
                    ProductName = p.Name,
                    ProductNameAr = p.NameAr,
                    l.Id,
                    l.UnitPrice,
                    l.TaxRate
                })
            .ToListAsync(ct);

        return rows
            .GroupBy(x => x.ProductId)
            .OrderByDescending(g => g.Count())
            .Take(limit)
            .Select(g =>
            {
                var last = g.OrderByDescending(x => x.Id).First();
                return new PosSuggestionDto(
                    g.Key,
                    ProductDisplayName.Choose(last.ProductName, last.ProductNameAr),
                    last.UnitPrice,
                    last.TaxRate);
            })
            .ToList();
    }

    public async Task<IReadOnlyList<PaymentMethodDto>> ListPaymentMethodsAsync(CancellationToken ct = default)
    {
        var rows = await db.Set<PaymentMethod>()
            .Where(m => m.IsActive && m.Code != "SupplierCredit")
            .OrderBy(m => m.Id)
            .Select(m => new { m.Id, m.Code, m.Name, m.NameAr, m.RequiresReference })
            .ToListAsync(ct);

        return rows
            .Select(m => new PaymentMethodDto(
                m.Id,
                m.Code,
                m.Name,
                m.NameAr,
                m.RequiresReference,
                (byte)PaymentMethodSettlement.Resolve(m.Code)))
            .ToList();
    }

    public async Task<string> GetBranchDisplayNameAsync(long branchId, CancellationToken ct = default)
    {
        var branch = await db.Set<Branch>().AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == branchId, ct);
        return branch?.NameAr ?? branch?.Name ?? "الفرع";
    }
}
