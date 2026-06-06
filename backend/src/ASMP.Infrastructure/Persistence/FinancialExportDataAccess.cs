using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Common;
using ASMP.Application.Modules.Reports.Dtos;
using ASMP.Domain.Accounting;
using ASMP.Domain.Customers;
using ASMP.Domain.Purchases;
using ASMP.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Infrastructure.Persistence;

internal sealed class FinancialExportDataAccess(AsmpDbContext db) : IFinancialExportDataAccess
{
    private static readonly InvoiceStatus[] PostedSales =
    [
        InvoiceStatus.Posted, InvoiceStatus.PartiallyPaid, InvoiceStatus.Paid, InvoiceStatus.Returned,
    ];

    private static readonly PurchaseInvoiceStatus[] PostedPurchases =
    [
        PurchaseInvoiceStatus.Posted, PurchaseInvoiceStatus.PartiallyPaid, PurchaseInvoiceStatus.Paid,
    ];

    public async Task<FinancialReportExportBundleDto> LoadExportBundleAsync(
        IReadOnlyList<long> branchIds,
        string branchName,
        DateOnly dateFrom,
        DateOnly dateTo,
        CancellationToken ct)
    {
        var openingCash = await GetOpeningCashBalanceAsync(branchIds, dateFrom, ct);
        var revenueLines = await LoadRevenueLinesAsync(branchIds, dateFrom, dateTo, ct);
        var expenseLines = await LoadExpenseLinesAsync(branchIds, dateFrom, dateTo, ct);
        var receivableRows = await LoadReceivableRowsAsync(branchIds, dateFrom, dateTo, ct);
        var payableRows = await LoadPayableRowsAsync(branchIds, dateFrom, dateTo, ct);
        var payablesAvailable = payableRows.Count > 0 || await db.PurchaseInvoices.AsNoTracking()
            .AnyAsync(i => branchIds.Contains(i.BranchId) && PostedPurchases.Contains(i.Status), ct);
        var cashFlowLines = BuildCashFlowLines(openingCash, dateFrom, dateTo,
            await LoadCashInflowsAsync(branchIds, dateFrom, dateTo, ct),
            await LoadCashOutflowsAsync(branchIds, dateFrom, dateTo, ct));

        return new FinancialReportExportBundleDto(
            dateFrom,
            dateTo,
            branchName,
            openingCash,
            revenueLines,
            expenseLines,
            receivableRows,
            payableRows,
            cashFlowLines,
            payablesAvailable);
    }

    public async Task<(decimal AccountsReceivable, decimal AccountsPayable)> GetGlArApBalancesAsync(
        IReadOnlyList<long> branchIds,
        CancellationToken ct)
    {
        var arAccount = await db.ChartOfAccounts.AsNoTracking()
            .Where(a => a.AccountCode == "1200").Select(a => a.Id).FirstOrDefaultAsync(ct);
        var apAccount = await db.ChartOfAccounts.AsNoTracking()
            .Where(a => a.AccountCode == "2100").Select(a => a.Id).FirstOrDefaultAsync(ct);

        decimal ar = 0, ap = 0;
        if (arAccount > 0)
        {
            ar = await db.JournalEntryLines.AsNoTracking()
                .Where(l => l.AccountId == arAccount && branchIds.Contains(l.JournalEntry.BranchId)
                            && l.JournalEntry.Status == JournalEntryStatus.Posted)
                .SumAsync(l => l.DebitAmount - l.CreditAmount, ct);
        }

        if (apAccount > 0)
        {
            ap = await db.JournalEntryLines.AsNoTracking()
                .Where(l => l.AccountId == apAccount && branchIds.Contains(l.JournalEntry.BranchId)
                            && l.JournalEntry.Status == JournalEntryStatus.Posted)
                .SumAsync(l => l.CreditAmount - l.DebitAmount, ct);
        }

        return (ar, ap);
    }

    public async Task<decimal> GetOpeningCashBalanceAsync(
        IReadOnlyList<long> branchIds,
        DateOnly beforeDate,
        CancellationToken ct)
    {
        var cashAccountIds = await db.ChartOfAccounts.AsNoTracking()
            .Where(a => a.AccountCode == "1110" || a.AccountCode == "1120")
            .Select(a => a.Id)
            .ToListAsync(ct);

        if (cashAccountIds.Count == 0)
            return 0;

        return await db.JournalEntryLines.AsNoTracking()
            .Where(l => cashAccountIds.Contains(l.AccountId)
                        && branchIds.Contains(l.JournalEntry.BranchId)
                        && l.JournalEntry.Status == JournalEntryStatus.Posted
                        && l.JournalEntry.EntryDate < beforeDate)
            .SumAsync(l => l.DebitAmount - l.CreditAmount, ct);
    }

    public async Task<(IReadOnlyList<PaymentGroupBreakdownDto> Groups, decimal Cash, decimal Network, decimal Transfer, decimal Credit, decimal Bnpl)>
        BuildPaymentBreakdownAsync(
            IReadOnlyList<long> branchIds,
            DateOnly dateFrom,
            DateOnly dateTo,
            CancellationToken ct)
    {
        var immediatePayments = await (
            from p in db.Payments.AsNoTracking()
            join a in db.Set<PaymentAllocation>().AsNoTracking() on p.Id equals a.PaymentId
            join i in db.SalesInvoices.AsNoTracking() on a.DocumentId equals i.Id
            join m in db.PaymentMethods.AsNoTracking() on p.PaymentMethodId equals m.Id
            where p.PaymentType == PaymentType.CustomerReceipt
                  && a.DocumentType == "sales_invoice"
                  && branchIds.Contains(i.BranchId)
                  && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo
                  && PostedSales.Contains(i.Status)
                  && p.PaymentDate == i.InvoiceDate
                  && p.Status == PaymentRecordStatus.Completed
            group new { p, m, a } by new { p.PaymentMethodId, m.Name, m.NameAr, m.Code } into g
            select new
            {
                MethodId = g.Key.PaymentMethodId,
                MethodName = g.Key.NameAr ?? g.Key.Name,
                Code = g.Key.Code,
                Amount = g.Sum(x => x.a.AllocatedAmount),
                Count = g.Count(),
            }
        ).ToListAsync(ct);

        var creditAmount = await db.SalesInvoices.AsNoTracking()
            .Where(i => branchIds.Contains(i.BranchId)
                        && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo
                        && PostedSales.Contains(i.Status))
            .SumAsync(i => i.GrandTotal - i.PaidAmount, ct);

        var paymentGroups = immediatePayments
            .GroupBy(x => PaymentMethodSettlement.Resolve(x.Code))
            .Select(g => new PaymentGroupBreakdownDto(
                (byte)g.Key,
                g.Key.ToString(),
                PaymentGroupNameAr(g.Key),
                g.Sum(x => x.Amount),
                g.Sum(x => x.Count)))
            .ToList();

        if (creditAmount > 0.01m)
        {
            paymentGroups.Add(new PaymentGroupBreakdownDto(
                (byte)PaymentSettlementKind.OnAccount,
                PaymentSettlementKind.OnAccount.ToString(),
                PaymentGroupNameAr(PaymentSettlementKind.OnAccount),
                creditAmount,
                0));
        }

        paymentGroups = paymentGroups.OrderBy(x => x.Kind).ToList();

        decimal cash = 0, network = 0, transfer = 0, credit = creditAmount, bnpl = 0;
        foreach (var p in immediatePayments)
        {
            var channel = FinancialPaymentCategory.FromPaymentMethodCode(p.Code);
            switch (channel)
            {
                case FinancialRevenueChannel.Cash: cash += p.Amount; break;
                case FinancialRevenueChannel.Network: network += p.Amount; break;
                case FinancialRevenueChannel.Transfer: transfer += p.Amount; break;
                case FinancialRevenueChannel.Bnpl: bnpl += p.Amount; break;
                case FinancialRevenueChannel.Credit: credit += p.Amount; break;
            }
        }

        return (paymentGroups, cash, network, transfer, credit, bnpl);
    }

    private async Task<IReadOnlyList<FinancialRevenueLineDto>> LoadRevenueLinesAsync(
        IReadOnlyList<long> branchIds,
        DateOnly dateFrom,
        DateOnly dateTo,
        CancellationToken ct)
    {
        var paymentRows = await (
            from p in db.Payments.AsNoTracking()
            join a in db.Set<PaymentAllocation>().AsNoTracking() on p.Id equals a.PaymentId
            join i in db.SalesInvoices.AsNoTracking() on a.DocumentId equals i.Id
            join m in db.PaymentMethods.AsNoTracking() on p.PaymentMethodId equals m.Id
            join c in db.Customers.AsNoTracking() on i.CustomerId equals c.Id into cj
            from c in cj.DefaultIfEmpty()
            where p.PaymentType == PaymentType.CustomerReceipt
                  && a.DocumentType == "sales_invoice"
                  && branchIds.Contains(i.BranchId)
                  && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo
                  && PostedSales.Contains(i.Status)
                  && p.PaymentDate == i.InvoiceDate
                  && p.Status == PaymentRecordStatus.Completed
            orderby i.InvoiceDate, i.InvoiceNumber
            select new
            {
                i.InvoiceDate,
                i.InvoiceNumber,
                CustDisplayName = c != null ? c.DisplayName : null,
                CustDisplayNameAr = c != null ? c.DisplayNameAr : null,
                m.Code,
                Amount = a.AllocatedAmount,
            }
        ).ToListAsync(ct);

        var creditRows = await (
            from i in db.SalesInvoices.AsNoTracking()
            join c in db.Customers.AsNoTracking() on i.CustomerId equals c.Id into cj
            from c in cj.DefaultIfEmpty()
            where branchIds.Contains(i.BranchId)
                  && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo
                  && PostedSales.Contains(i.Status)
                  && i.GrandTotal - i.PaidAmount > 0.01m
            orderby i.InvoiceDate, i.InvoiceNumber
            select new
            {
                i.InvoiceDate,
                i.InvoiceNumber,
                CustDisplayName = c != null ? c.DisplayName : null,
                CustDisplayNameAr = c != null ? c.DisplayNameAr : null,
                Amount = i.GrandTotal - i.PaidAmount,
            }
        ).ToListAsync(ct);

        var lines = paymentRows.Select(r => new FinancialRevenueLineDto(
            r.InvoiceDate,
            r.InvoiceNumber,
            r.CustDisplayName != null || r.CustDisplayNameAr != null
                ? CustomerDisplayName.Choose(r.CustDisplayName, r.CustDisplayNameAr)
                : null,
            FinancialPaymentCategory.Label(FinancialPaymentCategory.FromPaymentMethodCode(r.Code)),
            r.Amount)).ToList();

        lines.AddRange(creditRows.Select(r => new FinancialRevenueLineDto(
            r.InvoiceDate,
            r.InvoiceNumber,
            r.CustDisplayName != null || r.CustDisplayNameAr != null
                ? CustomerDisplayName.Choose(r.CustDisplayName, r.CustDisplayNameAr)
                : null,
            FinancialPaymentCategory.Label(FinancialRevenueChannel.Credit),
            r.Amount)));

        return lines.OrderBy(l => l.Date).ThenBy(l => l.Reference).ToList();
    }

    private async Task<IReadOnlyList<FinancialExpenseLineDto>> LoadExpenseLinesAsync(
        IReadOnlyList<long> branchIds,
        DateOnly dateFrom,
        DateOnly dateTo,
        CancellationToken ct)
    {
        return await (
            from e in db.Expenses.AsNoTracking()
            join c in db.ExpenseCategories.AsNoTracking() on e.CategoryId equals c.Id
            where branchIds.Contains(e.BranchId)
                  && e.ExpenseDate >= dateFrom && e.ExpenseDate <= dateTo
                  && e.Status == ExpenseStatus.Posted
            orderby e.ExpenseDate, e.ExpenseNumber
            select new FinancialExpenseLineDto(
                e.ExpenseDate,
                e.ExpenseNumber,
                e.Description,
                c.NameAr ?? c.Name,
                e.Amount + e.TaxAmount)
        ).ToListAsync(ct);
    }

    private async Task<IReadOnlyList<FinancialReceivableRowDto>> LoadReceivableRowsAsync(
        IReadOnlyList<long> branchIds,
        DateOnly dateFrom,
        DateOnly dateTo,
        CancellationToken ct)
    {
        var invoiceRows = await (
            from i in db.SalesInvoices.AsNoTracking()
            join c in db.Customers.AsNoTracking() on i.CustomerId equals c.Id into cj
            from c in cj.DefaultIfEmpty()
            where branchIds.Contains(i.BranchId)
                  && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo
                  && PostedSales.Contains(i.Status)
            select new
            {
                i.CustomerId,
                CustDisplayName = c != null ? c.DisplayName : null,
                CustDisplayNameAr = c != null ? c.DisplayNameAr : null,
                i.GrandTotal,
                i.PaidAmount,
            }
        ).ToListAsync(ct);

        var rows = invoiceRows
            .GroupBy(r => new
            {
                r.CustomerId,
                Name = r.CustomerId.HasValue
                    ? CustomerDisplayName.Choose(r.CustDisplayName, r.CustDisplayNameAr)
                    : "عميل نقدي",
            })
            .Select(g => new
            {
                g.Key.Name,
                TotalInvoiced = g.Sum(x => x.GrandTotal),
                Paid = g.Sum(x => x.PaidAmount),
            })
            .ToList();

        return rows
            .Select(r => new FinancialReceivableRowDto(
                r.Name,
                r.TotalInvoiced,
                r.Paid,
                r.TotalInvoiced - r.Paid))
            .Where(r => r.TotalInvoiced > 0)
            .OrderByDescending(r => r.Remaining)
            .ThenByDescending(r => r.TotalInvoiced)
            .ToList();
    }

    private async Task<IReadOnlyList<FinancialPayableRowDto>> LoadPayableRowsAsync(
        IReadOnlyList<long> branchIds,
        DateOnly dateFrom,
        DateOnly dateTo,
        CancellationToken ct)
    {
        var rows = await (
            from i in db.PurchaseInvoices.AsNoTracking()
            join s in db.Suppliers.AsNoTracking() on i.SupplierId equals s.Id
            where branchIds.Contains(i.BranchId)
                  && i.InvoiceDate >= dateFrom && i.InvoiceDate <= dateTo
                  && PostedPurchases.Contains(i.Status)
            group i by new { i.SupplierId, Name = s.NameAr ?? s.Name } into g
            select new
            {
                g.Key.Name,
                TotalPurchases = g.Sum(x => x.GrandTotal),
                Paid = g.Sum(x => x.PaidAmount),
            }
        ).ToListAsync(ct);

        return rows
            .Select(r => new FinancialPayableRowDto(
                r.Name,
                r.TotalPurchases,
                r.Paid,
                r.TotalPurchases - r.Paid))
            .Where(r => r.TotalPurchases > 0)
            .OrderByDescending(r => r.Remaining)
            .ThenByDescending(r => r.TotalPurchases)
            .ToList();
    }

    private async Task<IReadOnlyList<(DateOnly Date, string Description, decimal Amount)>> LoadCashInflowsAsync(
        IReadOnlyList<long> branchIds,
        DateOnly dateFrom,
        DateOnly dateTo,
        CancellationToken ct)
    {
        return await db.Payments.AsNoTracking()
            .Where(p => branchIds.Contains(p.BranchId)
                        && p.PaymentType == PaymentType.CustomerReceipt
                        && p.PaymentDate >= dateFrom && p.PaymentDate <= dateTo
                        && p.Status == PaymentRecordStatus.Completed)
            .OrderBy(p => p.PaymentDate).ThenBy(p => p.PaymentNumber)
            .Select(p => new ValueTuple<DateOnly, string, decimal>(
                p.PaymentDate,
                "تحصيل — " + p.PaymentNumber,
                p.Amount))
            .ToListAsync(ct);
    }

    private async Task<IReadOnlyList<(DateOnly Date, string Description, decimal Amount)>> LoadCashOutflowsAsync(
        IReadOnlyList<long> branchIds,
        DateOnly dateFrom,
        DateOnly dateTo,
        CancellationToken ct)
    {
        var payments = await db.Payments.AsNoTracking()
            .Where(p => branchIds.Contains(p.BranchId)
                        && p.PaymentType == PaymentType.SupplierPayment
                        && p.PaymentDate >= dateFrom && p.PaymentDate <= dateTo
                        && p.Status == PaymentRecordStatus.Completed)
            .OrderBy(p => p.PaymentDate).ThenBy(p => p.PaymentNumber)
            .Select(p => new ValueTuple<DateOnly, string, decimal>(
                p.PaymentDate,
                "دفع مورد — " + p.PaymentNumber,
                p.Amount))
            .ToListAsync(ct);

        var expenses = await db.Expenses.AsNoTracking()
            .Where(e => branchIds.Contains(e.BranchId)
                        && e.ExpenseDate >= dateFrom && e.ExpenseDate <= dateTo
                        && e.Status == ExpenseStatus.Posted)
            .OrderBy(e => e.ExpenseDate).ThenBy(e => e.ExpenseNumber)
            .Select(e => new ValueTuple<DateOnly, string, decimal>(
                e.ExpenseDate,
                "مصروف — " + e.ExpenseNumber,
                e.Amount + e.TaxAmount))
            .ToListAsync(ct);

        return payments.Concat(expenses).OrderBy(x => x.Item1).ThenBy(x => x.Item2).ToList();
    }

    private static IReadOnlyList<FinancialCashFlowLineDto> BuildCashFlowLines(
        decimal openingBalance,
        DateOnly dateFrom,
        DateOnly dateTo,
        IReadOnlyList<(DateOnly Date, string Description, decimal Amount)> inflows,
        IReadOnlyList<(DateOnly Date, string Description, decimal Amount)> outflows)
    {
        var events = new List<(DateOnly Date, string Description, decimal Inflow, decimal Outflow)>();
        events.AddRange(inflows.Select(i => (i.Date, i.Description, i.Amount, 0m)));
        events.AddRange(outflows.Select(o => (o.Date, o.Description, 0m, o.Amount)));

        var ordered = events.OrderBy(e => e.Date).ThenBy(e => e.Description).ToList();
        var balance = openingBalance;
        var lines = new List<FinancialCashFlowLineDto>
        {
            new(dateFrom.AddDays(-1), "رصيد افتتاحي نقدي", 0, 0, openingBalance),
        };

        foreach (var e in ordered)
        {
            balance += e.Inflow - e.Outflow;
            lines.Add(new FinancialCashFlowLineDto(e.Date, e.Description, e.Inflow, e.Outflow, balance));
        }

        if (lines.Count == 1)
            lines.Add(new FinancialCashFlowLineDto(dateTo, "لا حركة نقدية في الفترة", 0, 0, openingBalance));

        return lines;
    }

    private static string PaymentGroupNameAr(PaymentSettlementKind kind) =>
        kind switch
        {
            PaymentSettlementKind.ImmediateCash => "كاش",
            PaymentSettlementKind.ImmediateBank => "بنك",
            PaymentSettlementKind.OnAccount => "آجل",
            PaymentSettlementKind.BnplPlatform => "تابي/تمارا",
            _ => "بنك",
        };
}
