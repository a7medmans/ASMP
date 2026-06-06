using ASMP.Application.Abstractions.Accounting;
using ASMP.Application.Abstractions.Inventory;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Common;
using ASMP.Application.Modules.Purchases.Dtos;
using ASMP.Application.Modules.Sales.Services;
using ASMP.Domain.Customers;
using ASMP.Domain.Inventory;
using ASMP.Domain.Products;
using ASMP.Domain.Purchases;
using ASMP.Domain.Sales;
using ASMP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ASMP.Api;

/// <summary>
/// بيانات تجريبية للمبيعات والمشتريات موزّعة على ~90 يوماً — تُزرع مرة واحدة وتبقى حتى إزالة العلامة يدوياً.
/// تُشغّل تلقائياً عند بدء الـ API بعد البذر الأساسي.
/// </summary>
internal static class DevDemoTransactionalSeeder
{
    /// <summary>علامة في حقل الملاحظات — لا تُكرّر البذر إذا وُجدت.</summary>
    public const string Marker = "DEV_SEED_PERIOD_V1";

    private const int HistoryDays = 84;

    public static async Task SeedAsync(IServiceProvider sp)
    {
        var db = sp.GetRequiredService<AsmpDbContext>();
        if (await db.SalesInvoices.AnyAsync(i => i.Notes != null && i.Notes.Contains(Marker)))
            return;

        var logger = sp.GetService<ILoggerFactory>()?.CreateLogger("DevDemoTransactionalSeeder");
        var branch = await db.Branches.FirstOrDefaultAsync(b => b.Code == "HQ" && b.IsActive)
            ?? await db.Branches.FirstAsync(b => b.IsActive);
        var admin = await db.Users.FirstAsync(u => u.UserName == "admin");

        // Ensure there is an open fiscal period spanning the demo history window so journal posting won't fail.
        var seedFrom = AppDates.Today.AddDays(-(HistoryDays + 7));
        var seedTo = AppDates.Today.AddDays(30);
        await EnsureOpenFiscalPeriodAsync(db, branch.Id, seedFrom, seedTo);
        await EnsureOpenFiscalPeriodAsync(db, null, seedFrom, seedTo);

        var products = await db.Products.Where(p => p.IsActive).OrderBy(p => p.Sku).ToListAsync();
        var customers = await db.Customers.OrderBy(c => c.Id).ToListAsync();
        var suppliers = await db.Suppliers.Where(s => s.IsActive).OrderBy(s => s.Id).ToListAsync();

        if (products.Count == 0 || customers.Count == 0 || suppliers.Count == 0)
        {
            logger?.LogWarning("Dev demo transactional seed skipped: missing products/customers/suppliers.");
            return;
        }

        var uow = sp.GetRequiredService<IUnitOfWork>();
        var inventory = sp.GetRequiredService<IInventoryPostingService>();
        var journal = sp.GetRequiredService<IJournalPostingService>();
        var posData = sp.GetRequiredService<IPosDataAccess>();
        var purchasesData = sp.GetRequiredService<IPurchasesDataAccess>();

        var rng = new Random(20260520);
        var events = BuildSchedule(AppDates.Today);
        var notes = $"{Marker} — بيانات تجريبية للتطوير (مبيعات ومشتريات عبر {HistoryDays} يوماً)";

        logger?.LogInformation("Seeding {Count} dev demo transactions ({Marker})...", events.Count, Marker);

        var saleIndex = 0;
        var purchaseIndex = 0;
        var errors = 0;

        // المشتريات أولاً لضمان توفر المخزون قبل المبيعات التاريخية
        foreach (var ev in events.Where(e => e.Kind == EventKind.Purchase).OrderBy(e => e.Date))
        {
            try
            {
                await SeedPurchaseAsync(
                    uow, inventory, journal, purchasesData, posData,
                    branch.Id, admin.Id, ev.Date, notes,
                    suppliers[purchaseIndex % suppliers.Count],
                    products, rng, purchaseIndex);
                purchaseIndex++;
            }
            catch (Exception ex)
            {
                errors++;
                logger?.LogWarning(ex, "Dev purchase seed skipped for {Date}", ev.Date);
            }
        }

        foreach (var ev in events.Where(e => e.Kind == EventKind.Sale).OrderBy(e => e.Date))
        {
            try
            {
                await SeedSaleAsync(
                    uow, inventory, journal, posData,
                    branch.Id, admin.Id, ev.Date, notes,
                    customers[saleIndex % customers.Count],
                    products, rng, saleIndex);
                saleIndex++;
            }
            catch (Exception ex)
            {
                errors++;
                logger?.LogWarning(ex, "Dev sale seed skipped for {Date}", ev.Date);
            }
        }

        logger?.LogInformation(
            "Dev demo seed complete: {Sales} sales, {Purchases} purchases ({Errors} skipped).",
            saleIndex, purchaseIndex, errors);
    }

    private static async Task EnsureOpenFiscalPeriodAsync(AsmpDbContext db, long? branchId, DateOnly from, DateOnly to)
    {
        var exists = await db.FiscalPeriods.AnyAsync(p =>
            p.BranchId == branchId &&
            p.Status == ASMP.Domain.Accounting.FiscalPeriodStatus.Open &&
            p.StartDate <= from &&
            p.EndDate >= to);

        if (exists) return;

        db.FiscalPeriods.Add(new ASMP.Domain.Accounting.FiscalPeriod
        {
            BranchId = branchId,
            Name = branchId.HasValue ? "Dev Seed Period (Branch)" : "Dev Seed Period (Global)",
            StartDate = from,
            EndDate = to,
            Status = ASMP.Domain.Accounting.FiscalPeriodStatus.Open,
        });
        await db.SaveChangesAsync();
    }

    private enum EventKind { Sale, Purchase }

    private sealed record ScheduledEvent(DateOnly Date, EventKind Kind);

    private static List<ScheduledEvent> BuildSchedule(DateOnly today)
    {
        var list = new List<ScheduledEvent>();
        for (var d = HistoryDays; d >= 0; d--)
        {
            var date = today.AddDays(-d);
            // مشتريات: تقريباً مرتين أسبوعياً
            if (d % 4 == 0 || d % 11 == 3)
                list.Add(new ScheduledEvent(date, EventKind.Purchase));
            // مبيعات: تقريباً 3–4 مرات أسبوعياً
            if (d % 3 != 1 || d % 7 == 0)
                list.Add(new ScheduledEvent(date, EventKind.Sale));
        }
        return list;
    }

    private static async Task SeedSaleAsync(
        IUnitOfWork uow,
        IInventoryPostingService inventory,
        IJournalPostingService journal,
        IPosDataAccess posData,
        long branchId,
        long userId,
        DateOnly invoiceDate,
        string notes,
        Customer customer,
        IReadOnlyList<Product> products,
        Random rng,
        int index)
    {
        var lineCount = 1 + (index % 3);
        var picked = products.OrderBy(_ => rng.Next()).Take(lineCount).ToList();
        var lineCalcs = new List<(decimal Subtotal, decimal TaxAmount)>();
        var lineNum = 1;
        var invoice = new SalesInvoice
        {
            BranchId = branchId,
            InvoiceNumber = await posData.NextPosInvoiceNumberAsync(branchId, CancellationToken.None),
            InvoiceType = InvoiceType.Pos,
            Status = InvoiceStatus.Draft,
            CustomerId = customer.Id,
            InvoiceDate = invoiceDate,
            Notes = notes,
            CreatedAt = invoiceDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            CreatedBy = userId,
        };

        foreach (var p in picked)
        {
            var qty = p.Sku.StartsWith("TIRE", StringComparison.OrdinalIgnoreCase)
                ? 1m
                : p.Sku.Contains("FILTER-AIR", StringComparison.OrdinalIgnoreCase)
                    ? 1m
                    : 1 + (index % 2);
            var unitPrice = p.SellPrice * (0.95m + (decimal)(rng.NextDouble() * 0.1));
            var calc = PosCalculator.CalcLine(qty, unitPrice, 0, p.TaxRate);
            lineCalcs.Add((calc.Subtotal, calc.TaxAmount));
            invoice.Lines.Add(new SalesInvoiceLine
            {
                LineNumber = lineNum++,
                ProductId = p.Id,
                Description = p.NameAr ?? p.Name,
                Quantity = qty,
                UnitPrice = unitPrice,
                TaxRate = p.TaxRate,
                TaxAmount = calc.TaxAmount,
                LineTotal = calc.LineTotal,
            });
        }

        var totals = PosCalculator.CalcInvoice(lineCalcs, 0);
        invoice.Subtotal = totals.Subtotal;
        invoice.TaxAmount = totals.TaxAmount;
        invoice.GrandTotal = totals.GrandTotal;

        await uow.Repository<SalesInvoice>().AddAsync(invoice, CancellationToken.None);
        await uow.SaveChangesAsync(CancellationToken.None);

        foreach (var line in invoice.Lines.Where(l => l.ProductId.HasValue))
        {
            var post = await inventory.PostAsync(new InventoryPostRequest(
                branchId, line.ProductId!.Value, InventoryTransactionType.SaleIssue,
                -line.Quantity, 0, "sales_invoice", invoice.Id, line.Id, null,
                $"dev-seed-sale-{invoice.Id}-line-{line.Id}"), userId, CancellationToken.None);
            if (post.IsFailure) throw new InvalidOperationException(post.Error.Message);
            line.InventoryLedgerId = post.Value!.LedgerId;
            line.CostAmount = post.Value.WacAfter * line.Quantity;
        }

        await uow.SaveChangesAsync(CancellationToken.None);

        var cogs = invoice.Lines.Sum(l => l.CostAmount ?? 0);
        var je = await journal.PostSalesInvoiceAsync(
            branchId, invoice.Id, invoice.InvoiceDate,
            invoice.Subtotal, invoice.TaxAmount, cogs, invoice.CustomerId, userId, CancellationToken.None);
        if (je.IsFailure) throw new InvalidOperationException(je.Error.Message);
        invoice.JournalEntryId = je.Value;

        var paymentPattern = index % 5;
        decimal paid = 0;
        var onAccount = 0m;

        switch (paymentPattern)
        {
            case 0: // نقدي كامل
                paid = await AddCustomerPaymentAsync(
                    uow, journal, posData, branchId, userId, invoice, customer.Id,
                    invoiceDate, 1, invoice.GrandTotal, null, PaymentSettlementKind.ImmediateCash);
                invoice.Status = InvoiceStatus.Paid;
                invoice.PaymentStatus = InvoicePaymentStatus.Paid;
                break;
            case 1: // بطاقة
                paid = await AddCustomerPaymentAsync(
                    uow, journal, posData, branchId, userId, invoice, customer.Id,
                    invoiceDate, 2, invoice.GrandTotal, $"DEV-{invoice.Id}", PaymentSettlementKind.ImmediateBank);
                invoice.Status = InvoiceStatus.Paid;
                invoice.PaymentStatus = InvoicePaymentStatus.Paid;
                break;
            case 2 when customer.CreditLimit > 0: // جزئي نقد + آجل
                var cashPart = Math.Round(invoice.GrandTotal * 0.4m, 2);
                paid = await AddCustomerPaymentAsync(
                    uow, journal, posData, branchId, userId, invoice, customer.Id,
                    invoiceDate, 1, cashPart, null, PaymentSettlementKind.ImmediateCash);
                onAccount = invoice.GrandTotal - cashPart;
                invoice.DueDate = invoiceDate.AddDays(PaymentMethodSettlement.DefaultCreditTermsDays);
                invoice.Status = InvoiceStatus.PartiallyPaid;
                invoice.PaymentStatus = InvoicePaymentStatus.Partial;
                break;
            case 3 when customer.CreditLimit > 0: // آجل كامل
                onAccount = invoice.GrandTotal;
                invoice.DueDate = invoiceDate.AddDays(PaymentMethodSettlement.DefaultCreditTermsDays);
                invoice.Status = InvoiceStatus.Posted;
                invoice.PaymentStatus = InvoicePaymentStatus.Unpaid;
                break;
            default:
                paid = await AddCustomerPaymentAsync(
                    uow, journal, posData, branchId, userId, invoice, customer.Id,
                    invoiceDate, 1, invoice.GrandTotal, null, PaymentSettlementKind.ImmediateCash);
                invoice.Status = InvoiceStatus.Paid;
                invoice.PaymentStatus = InvoicePaymentStatus.Paid;
                break;
        }

        invoice.PaidAmount = paid;
        invoice.PostedAt = invoiceDate.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc);
        uow.Repository<SalesInvoice>().Update(invoice);
        await uow.SaveChangesAsync(CancellationToken.None);

        _ = onAccount;
    }

    private static async Task<decimal> AddCustomerPaymentAsync(
        IUnitOfWork uow,
        IJournalPostingService journal,
        IPosDataAccess posData,
        long branchId,
        long userId,
        SalesInvoice invoice,
        long customerId,
        DateOnly paymentDate,
        byte methodId,
        decimal amount,
        string? reference,
        PaymentSettlementKind settlementKind)
    {
        if (amount <= 0) return 0;

        var payment = new Payment
        {
            BranchId = branchId,
            PaymentNumber = await posData.NextPaymentNumberAsync(branchId, CancellationToken.None),
            PaymentType = PaymentType.CustomerReceipt,
            PaymentMethodId = methodId,
            PaymentDate = paymentDate,
            Amount = amount,
            ReferenceNumber = reference,
            CustomerId = customerId,
            CreatedAt = paymentDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            CreatedBy = userId,
            Allocations =
            [
                new PaymentAllocation
                {
                    DocumentType = "sales_invoice",
                    DocumentId = invoice.Id,
                    AllocatedAmount = amount,
                    CreatedAt = DateTime.UtcNow,
                },
            ],
        };

        await uow.Repository<Payment>().AddAsync(payment, CancellationToken.None);
        await uow.SaveChangesAsync(CancellationToken.None);

        var payJe = await journal.PostCustomerPaymentAsync(
            branchId, payment.Id, payment.PaymentDate, payment.Amount,
            customerId, settlementKind, userId, CancellationToken.None);
        if (payJe.IsSuccess)
        {
            payment.JournalEntryId = payJe.Value;
            uow.Repository<Payment>().Update(payment);
            await uow.SaveChangesAsync(CancellationToken.None);
        }

        return amount;
    }

    private static async Task SeedPurchaseAsync(
        IUnitOfWork uow,
        IInventoryPostingService inventory,
        IJournalPostingService journal,
        IPurchasesDataAccess purchasesData,
        IPosDataAccess posData,
        long branchId,
        long userId,
        DateOnly invoiceDate,
        string notes,
        Supplier supplier,
        IReadOnlyList<Product> products,
        Random rng,
        int index)
    {
        var lineCount = 1 + (index % 2);
        var picked = products.OrderBy(_ => rng.Next()).Take(lineCount).ToList();
        var lines = new List<PurchaseLineRequest>();

        foreach (var p in picked)
        {
            var qty = 8m + (index % 6);
            var cost = p.CostPrice * (0.92m + (decimal)(rng.NextDouble() * 0.08));
            lines.Add(new PurchaseLineRequest(p.Id, qty, cost, p.TaxRate));
        }

        var invoice = new PurchaseInvoice
        {
            BranchId = branchId,
            InvoiceNumber = await purchasesData.NextPurchaseInvoiceNumberAsync(branchId, CancellationToken.None),
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = $"DEV-SUP-{invoiceDate:yyyyMMdd}-{index + 1}",
            InvoiceDate = invoiceDate,
            DueDate = invoiceDate.AddDays(supplier.PaymentTermsDays),
            Notes = notes,
            Status = PurchaseInvoiceStatus.Posted,
            PostedAt = invoiceDate.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc),
            CreatedAt = invoiceDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            CreatedBy = userId,
        };

        decimal subtotal = 0, taxTotal = 0;
        var lineNum = 1;
        foreach (var reqLine in lines)
        {
            var p = picked.First(x => x.Id == reqLine.ProductId);
            var calc = PosCalculator.CalcLine(reqLine.Quantity, reqLine.UnitCost, 0, reqLine.TaxRate ?? p.TaxRate);
            subtotal += calc.Subtotal;
            taxTotal += calc.TaxAmount;
            invoice.Lines.Add(new PurchaseInvoiceLine
            {
                LineNumber = lineNum++,
                ProductId = reqLine.ProductId,
                Quantity = reqLine.Quantity,
                UnitCost = reqLine.UnitCost,
                TaxRate = reqLine.TaxRate ?? p.TaxRate,
                TaxAmount = calc.TaxAmount,
                LineTotal = calc.LineTotal,
            });
        }

        invoice.Subtotal = subtotal;
        invoice.TaxAmount = taxTotal;
        invoice.GrandTotal = subtotal + taxTotal;

        await uow.Repository<PurchaseInvoice>().AddAsync(invoice, CancellationToken.None);
        await uow.SaveChangesAsync(CancellationToken.None);

        foreach (var line in invoice.Lines)
        {
            var post = await inventory.PostAsync(new InventoryPostRequest(
                branchId, line.ProductId, InventoryTransactionType.PurchaseReceipt,
                line.Quantity, line.UnitCost, "purchase_invoice", invoice.Id, line.Id, invoice.Notes,
                $"dev-seed-pur-{invoice.Id}-line-{line.Id}"), userId, CancellationToken.None);
            if (post.IsFailure) throw new InvalidOperationException(post.Error.Message);
            line.InventoryLedgerId = post.Value!.LedgerId;
        }

        uow.Repository<PurchaseInvoice>().Update(invoice);
        await uow.SaveChangesAsync(CancellationToken.None);

        decimal paid = 0;
        if (index % 3 != 2)
        {
            var payAmount = index % 2 == 0
                ? invoice.GrandTotal
                : Math.Round(invoice.GrandTotal * 0.5m, 2);
            var payment = new Payment
            {
                BranchId = branchId,
                PaymentNumber = await posData.NextPaymentNumberAsync(branchId, CancellationToken.None),
                PaymentType = PaymentType.SupplierPayment,
                PaymentMethodId = 1,
                PaymentDate = invoiceDate,
                Amount = payAmount,
                SupplierId = supplier.Id,
                CreatedAt = invoiceDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                CreatedBy = userId,
                Allocations =
                [
                    new PaymentAllocation
                    {
                        DocumentType = "purchase_invoice",
                        DocumentId = invoice.Id,
                        AllocatedAmount = payAmount,
                        CreatedAt = DateTime.UtcNow,
                    },
                ],
            };
            await uow.Repository<Payment>().AddAsync(payment, CancellationToken.None);
            paid = payAmount;
        }

        invoice.PaidAmount = paid;
        invoice.Status = paid >= invoice.GrandTotal - 0.01m
            ? PurchaseInvoiceStatus.Paid
            : paid > 0 ? PurchaseInvoiceStatus.PartiallyPaid : PurchaseInvoiceStatus.Posted;

        var netLiability = invoice.GrandTotal - paid;
        if (Math.Abs(netLiability) > 0.01m)
            await purchasesData.AdjustSupplierBalanceAsync(invoice.SupplierId, branchId, netLiability, CancellationToken.None);

        var je = await journal.PostPurchaseInvoiceAsync(
            branchId, invoice.Id, invoice.InvoiceDate,
            invoice.Subtotal, invoice.TaxAmount, invoice.SupplierId, userId, CancellationToken.None);
        if (je.IsFailure) throw new InvalidOperationException(je.Error.Message);
        invoice.JournalEntryId = je.Value;

        await uow.SaveChangesAsync(CancellationToken.None);

        if (paid > 0)
        {
            var payments = await uow.Repository<Payment>().Query()
                .Where(p => p.Allocations.Any(a => a.DocumentType == "purchase_invoice" && a.DocumentId == invoice.Id))
                .ToListAsync(CancellationToken.None);

            foreach (var payment in payments.Where(p => !p.JournalEntryId.HasValue))
            {
                var jePay = await journal.PostSupplierPaymentAsync(
                    branchId, payment.Id, payment.PaymentDate,
                    payment.Amount, invoice.SupplierId, userId, CancellationToken.None);
                if (jePay.IsSuccess)
                {
                    payment.JournalEntryId = jePay.Value;
                    uow.Repository<Payment>().Update(payment);
                }
            }

            await uow.SaveChangesAsync(CancellationToken.None);
        }
    }
}
