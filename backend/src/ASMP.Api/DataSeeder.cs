using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Domain.Auth;
using ASMP.Application.Modules.Products;
using ASMP.Application.Modules.Vehicles;
using ASMP.Application.Abstractions.Inventory;
using ASMP.Domain.Accounting;
using ASMP.Domain.Customers;
using ASMP.Domain.Inventory;
using ASMP.Domain.Products;
using ASMP.Domain.Purchases;
using ASMP.Domain.Sales;
using ASMP.Domain.Vehicles;
using ASMP.Domain.Workshop;
using ASMP.Domain.Notifications;
using ASMP.Infrastructure.Identity;
using ASMP.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Api;

internal static class DataSeeder
{
    public static async Task SeedAsync(IServiceProvider sp)
    {
        var db = sp.GetRequiredService<AsmpDbContext>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = sp.GetRequiredService<RoleManager<ApplicationRole>>();

        await SeedRolesAsync(roleManager);
        await SeedPermissionsAsync(db);
        await EnsureRolePermissionsAsync(db);
        await SeedBranchesAsync(db);
        await SeedUsersAsync(db, userManager);
        await SeedCustomersAsync(db);
        await EnsureVehicleCatalogAsync(db);
        await SeedVehiclesAsync(db);
        await SeedInventoryAsync(sp, db);
        await EnsureProductCategoriesAsync(db);
        await EnsureProductBrandsAsync(db);
        await SeedPaymentMethodsAsync(db);
        await EnsureBankPaymentPostingRuleAsync(db);
        await SeedSuppliersAsync(db);
        await SeedAccountingAsync(db);
        await EnsureFiscalPeriodsAsync(sp);
        await EnsurePurchaseReturnPostingRulesAsync(db);
        await EnsureSupplierCreditFeaturesAsync(db);
        await EnsurePurchaseReturnStatusesAsync(db);
        await EnsureBnplSetupAsync(db);
        await SeedWorkshopAsync(db);
        await EnsureTiresCatalogAsync(sp, db);
        await SeedNotificationsAsync(db);
        await DevDemoTransactionalSeeder.SeedAsync(sp);
    }

    private static async Task SeedNotificationsAsync(AsmpDbContext db)
    {
        if (!await db.NotificationTemplates.AnyAsync())
        {
            var templates = new List<NotificationTemplate>();
            void Add(string code, string name, string nameAr, NotificationType type, NotificationChannel ch, string? subj, string body, int sort) =>
                templates.Add(new NotificationTemplate
                {
                    Code = code, Name = name, NameAr = nameAr, NotificationType = type, Channel = ch,
                    SubjectTemplate = subj, BodyTemplate = body, IsActive = true, SortOrder = sort,
                });

            Add("low_stock", "Low stock", "مخزون منخفض", NotificationType.LowStock, NotificationChannel.InApp,
                "مخزون منخفض: {{productName}}", "{{productName}} ({{sku}}) — المتاح {{quantity}} والحد الأدنى {{minLevel}}", 1);
            Add("low_stock", "Low stock email", "بريد مخزون", NotificationType.LowStock, NotificationChannel.Email,
                "تنبيه مخزون: {{productName}}", "المنتج {{productName}} وصل للحد الأدنى. الكمية: {{quantity}}", 2);

            Add("oil_change_due", "Oil change due", "موعد زيت", NotificationType.OilChangeDue, NotificationChannel.InApp,
                "موعد تغيير زيت", "المركبة {{plate}}: {{message}}", 10);
            Add("oil_change_due", "Oil WhatsApp", "واتساب زيت", NotificationType.OilChangeDue, NotificationChannel.WhatsApp,
                null, "مرحباً {{customerName}}، موعد تغيير زيت لمركبتك {{plate}}. {{message}}", 11);
            Add("oil_change_overdue", "Oil overdue", "زيت متأخر", NotificationType.OilChangeDue, NotificationChannel.WhatsApp,
                null, "تنبيه: تغيير الزيت متأخر للوحة {{plate}}. يرجى الحجز.", 12);

            Add("service_due", "Service due", "صيانة مستحقة", NotificationType.ServiceDue, NotificationChannel.InApp,
                "تذكير صيانة", "المركبة {{plate}} — {{message}}", 20);
            Add("service_due", "Service WhatsApp", "واتساب صيانة", NotificationType.ServiceDue, NotificationChannel.WhatsApp,
                null, "مرحباً، نذكّركم بموعد الصيانة للمركبة {{plate}}.", 21);

            Add("workshop_promised", "Promised delivery", "موعد تسليم", NotificationType.WorkshopPromised, NotificationChannel.InApp,
                "موعد تسليم", "أمر {{orderNumber}} للوحة {{plate}} — الموعد {{promisedAt}}", 30);
            Add("workshop_promised", "Promised WhatsApp", "واتساب تسليم", NotificationType.WorkshopPromised, NotificationChannel.WhatsApp,
                null, "مرحباً {{customerName}}، مركبتكم {{plate}} جاهزة للاستلام تقريباً الساعة {{promisedAt}} ({{orderNumber}}).", 31);

            Add("ap_due_soon", "AP due soon", "مستحقات قريبة", NotificationType.ApDueSoon, NotificationChannel.InApp,
                "فاتورة شراء مستحقة", "فاتورة {{invoiceNumber}} — {{supplierName}} — {{amount}} — الاستحقاق {{dueDate}}", 50);
            Add("ap_overdue", "AP overdue", "مستحقات متأخرة", NotificationType.ApOverdue, NotificationChannel.InApp,
                "فاتورة شراء متأخرة", "فاتورة {{invoiceNumber}} — {{supplierName}} — {{amount}} — متأخرة من {{dueDate}}", 51);

            Add("service_order_completed", "SO completed", "اكتمال أمر", NotificationType.System, NotificationChannel.InApp,
                "اكتمال خدمة", "تم إكمال أمر الخدمة {{orderNumber}} للوحة {{plate}}", 40);

            db.NotificationTemplates.AddRange(templates);
            await db.SaveChangesAsync();
        }

        if (!await db.NotificationScheduledJobs.AnyAsync())
        {
            var now = DateTime.UtcNow;
            db.NotificationScheduledJobs.AddRange(
                new NotificationScheduledJob { JobCode = nameof(ScheduledJobCode.LowStockScan), Name = "Low stock scan", NameAr = "فحص مخزون منخفض", IntervalMinutes = 360, IsEnabled = true, NextRunAt = now.AddMinutes(5) },
                new NotificationScheduledJob { JobCode = nameof(ScheduledJobCode.OilChangeScan), Name = "Oil change scan", NameAr = "فحص مواعيد الزيت", IntervalMinutes = 1440, IsEnabled = true, NextRunAt = now.AddMinutes(10) },
                new NotificationScheduledJob { JobCode = nameof(ScheduledJobCode.ServiceDueScan), Name = "Service due scan", NameAr = "تذكير صيانة", IntervalMinutes = 1440, IsEnabled = true, NextRunAt = now.AddMinutes(15) },
                new NotificationScheduledJob { JobCode = nameof(ScheduledJobCode.WorkshopPromisedScan), Name = "Promised orders", NameAr = "مواعيد التسليم", IntervalMinutes = 60, IsEnabled = true, NextRunAt = now.AddMinutes(2) });
            await db.SaveChangesAsync();
        }

        if (!await db.NotificationScheduledJobs.AnyAsync(j => j.JobCode == nameof(ScheduledJobCode.ApDueScan)))
        {
            db.NotificationScheduledJobs.Add(new NotificationScheduledJob
            {
                JobCode = nameof(ScheduledJobCode.ApDueScan),
                Name = "AP due scan",
                NameAr = "فحص مستحقات الموردين",
                IntervalMinutes = 1440,
                IsEnabled = true,
                NextRunAt = DateTime.UtcNow.AddMinutes(20),
            });
            await db.SaveChangesAsync();
        }

        if (!await db.NotificationTemplates.AnyAsync(t => t.Code == "ap_due_soon"))
        {
            db.NotificationTemplates.AddRange(
                new NotificationTemplate
                {
                    Code = "ap_due_soon", Name = "AP due soon", NameAr = "مستحقات قريبة",
                    NotificationType = NotificationType.ApDueSoon, Channel = NotificationChannel.InApp,
                    SubjectTemplate = "فاتورة شراء مستحقة",
                    BodyTemplate = "فاتورة {{invoiceNumber}} — {{supplierName}} — {{amount}} — الاستحقاق {{dueDate}}",
                    IsActive = true, SortOrder = 50,
                },
                new NotificationTemplate
                {
                    Code = "ap_overdue", Name = "AP overdue", NameAr = "مستحقات متأخرة",
                    NotificationType = NotificationType.ApOverdue, Channel = NotificationChannel.InApp,
                    SubjectTemplate = "فاتورة شراء متأخرة",
                    BodyTemplate = "فاتورة {{invoiceNumber}} — {{supplierName}} — {{amount}} — متأخرة من {{dueDate}}",
                    IsActive = true, SortOrder = 51,
                });
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedWorkshopAsync(AsmpDbContext db)
    {
        var branchId = await db.Branches.Where(b => b.IsActive).Select(b => b.Id).FirstOrDefaultAsync();
        if (branchId == 0) return;

        if (!await db.WorkshopBays.AnyAsync())
        {
            db.WorkshopBays.AddRange(
                new WorkshopBay { BranchId = branchId, BayNumber = 1, Name = "رافعة 1", BayType = BayType.General, SortOrder = 1 },
                new WorkshopBay { BranchId = branchId, BayNumber = 2, Name = "رافعة 2", BayType = BayType.General, SortOrder = 2 },
                new WorkshopBay { BranchId = branchId, BayNumber = 3, Name = "فحص سريع", BayType = BayType.QuickLube, SortOrder = 3 },
                new WorkshopBay { BranchId = branchId, BayNumber = 4, Name = "تشخيص", BayType = BayType.Diagnostic, SortOrder = 4 });
            await db.SaveChangesAsync();
        }

        if (!await db.WorkshopServices.AnyAsync())
        {
            db.WorkshopServices.AddRange(
                new WorkshopServiceCatalog { Code = "OIL-CHANGE", Name = "Oil Change", NameAr = "تغيير زيت", DefaultHours = 0.5m, DefaultPrice = 80, TaxRate = 15, SortOrder = 1 },
                new WorkshopServiceCatalog { Code = "BRAKE-FRONT", Name = "Front Brake Service", NameAr = "فرامل أمامية", DefaultHours = 2, DefaultPrice = 350, TaxRate = 15, SortOrder = 2 },
                new WorkshopServiceCatalog { Code = "AC-SERVICE", Name = "A/C Service", NameAr = "خدمة مكيف", DefaultHours = 1.5m, DefaultPrice = 200, TaxRate = 15, SortOrder = 3 },
                new WorkshopServiceCatalog { Code = "DIAG", Name = "Computer Diagnostics", NameAr = "فحص كمبيوتر", DefaultHours = 1, DefaultPrice = 150, TaxRate = 15, SortOrder = 4 },
                new WorkshopServiceCatalog { Code = "TIRE-CHANGE", Name = "Tire Change", NameAr = "تبديل كفرات", DefaultHours = 1, DefaultPrice = 120, TaxRate = 15, SortOrder = 5 });
            await db.SaveChangesAsync();
        }

        if (!await db.InspectionTemplates.AnyAsync())
        {
            var template = new InspectionTemplate
            {
                Name = "Standard Vehicle Inspection",
                NameAr = "فحص مركبة قياسي",
                IsActive = true,
                SortOrder = 1,
                Items =
                [
                    new InspectionTemplateItem { Category = "Engine", ItemName = "Oil level", ItemNameAr = "مستوى الزيت", SortOrder = 1 },
                    new InspectionTemplateItem { Category = "Engine", ItemName = "Coolant level", ItemNameAr = "مستوى الرديتر", SortOrder = 2 },
                    new InspectionTemplateItem { Category = "Brakes", ItemName = "Brake pads", ItemNameAr = "فحمات الفرامل", SortOrder = 3 },
                    new InspectionTemplateItem { Category = "Tires", ItemName = "Tire tread", ItemNameAr = "مداس الإطارات", SortOrder = 4 },
                    new InspectionTemplateItem { Category = "Lights", ItemName = "Headlights", ItemNameAr = "الإضاءة الأمامية", SortOrder = 5 },
                    new InspectionTemplateItem { Category = "Battery", ItemName = "Battery condition", ItemNameAr = "حالة البطارية", SortOrder = 6 },
                ],
            };
            db.InspectionTemplates.Add(template);
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedAccountingAsync(AsmpDbContext db)
    {
        if (!await db.AccountTypes.AnyAsync())
        {
            db.AccountTypes.AddRange(
                new AccountType { Id = 1, Code = "Asset", Name = "أصول", NormalBalance = 'D', SortOrder = 1 },
                new AccountType { Id = 2, Code = "Liability", Name = "خصوم", NormalBalance = 'C', SortOrder = 2 },
                new AccountType { Id = 3, Code = "Equity", Name = "حقوق ملكية", NormalBalance = 'C', SortOrder = 3 },
                new AccountType { Id = 4, Code = "Revenue", Name = "إيرادات", NormalBalance = 'C', SortOrder = 4 },
                new AccountType { Id = 5, Code = "Expense", Name = "مصروفات", NormalBalance = 'D', SortOrder = 5 },
                new AccountType { Id = 6, Code = "COGS", Name = "تكلفة البضاعة المباعة", NormalBalance = 'D', SortOrder = 6 });
            await db.SaveChangesAsync();
        }

        if (!await db.ChartOfAccounts.AnyAsync())
        {
            var now = DateTime.UtcNow;
            var accounts = new (string Code, string Name, string NameAr, byte Type, bool Postable, bool System)[]
            {
                ("1000", "Assets", "الأصول", 1, false, true),
                ("1100", "Cash & Bank", "النقد والبنوك", 1, false, true),
                ("1110", "Cash on Hand", "الصندوق", 1, true, true),
                ("1120", "Bank Account", "الحساب البنكي", 1, true, true),
                ("1200", "Accounts Receivable", "ذمم العملاء", 1, true, true),
                ("1210", "BNPL Receivable", "ذمم تابي/تمارا", 1, true, true),
                ("1300", "Inventory", "المخزون", 1, true, true),
                ("1400", "VAT Receivable", "ض.ق.م مدينة", 1, true, true),
                ("2000", "Liabilities", "الخصوم", 2, false, true),
                ("2100", "Accounts Payable", "ذمم الموردين", 2, true, true),
                ("2200", "VAT Payable", "ض.ق.م دائنة", 2, true, true),
                ("3000", "Equity", "حقوق الملكية", 3, false, true),
                ("3100", "Retained Earnings", "أرباح محتجزة", 3, true, true),
                ("4000", "Revenue", "الإيرادات", 4, false, true),
                ("4100", "Sales Revenue", "إيرادات المبيعات", 4, true, true),
                ("4200", "Service Revenue", "إيرادات الخدمات", 4, true, true),
                ("5000", "Cost of Goods Sold", "تكلفة البضاعة", 6, true, true),
                ("6000", "Operating Expenses", "مصروفات تشغيل", 5, false, true),
                ("6100", "General Expenses", "مصروفات عامة", 5, true, true),
            };
            foreach (var a in accounts)
            {
                db.ChartOfAccounts.Add(new ChartOfAccount
                {
                    AccountCode = a.Code,
                    Name = a.Name,
                    NameAr = a.NameAr,
                    AccountTypeId = a.Type,
                    IsPostable = a.Postable,
                    IsSystem = a.System,
                    IsActive = true,
                    CreatedAt = now,
                });
            }
            await db.SaveChangesAsync();
        }

        if (!await db.PostingRules.AnyAsync())
        {
            var codes = await db.ChartOfAccounts.ToDictionaryAsync(a => a.AccountCode, a => a.Id);
            long A(string c) => codes[c];
            db.PostingRules.AddRange(
                new PostingRule { DocumentType = "sales_invoice", LineType = "subtotal", DebitAccountId = A("1200"), CreditAccountId = A("4100"), Description = "إيرادات المبيعات", IsActive = true },
                new PostingRule { DocumentType = "sales_invoice", LineType = "tax", DebitAccountId = A("1200"), CreditAccountId = A("2200"), Description = "ضريبة المبيعات", IsActive = true },
                new PostingRule { DocumentType = "sales_invoice", LineType = "cogs", DebitAccountId = A("5000"), CreditAccountId = A("1300"), Description = "تكلفة البضاعة المباعة", IsActive = true },
                new PostingRule { DocumentType = "purchase_invoice", LineType = "subtotal", DebitAccountId = A("1300"), CreditAccountId = A("2100"), Description = "مشتريات مخزون", IsActive = true },
                new PostingRule { DocumentType = "purchase_invoice", LineType = "tax", DebitAccountId = A("1400"), CreditAccountId = A("2100"), Description = "ضريبة المشتريات", IsActive = true },
                new PostingRule { DocumentType = "customer_payment", LineType = "amount", DebitAccountId = A("1110"), CreditAccountId = A("1200"), Description = "تحصيل عميل — نقدي", IsActive = true },
                new PostingRule { DocumentType = "customer_payment_bank", LineType = "amount", DebitAccountId = A("1120"), CreditAccountId = A("1200"), Description = "تحصيل عميل — بنك", IsActive = true },
                new PostingRule { DocumentType = "customer_payment_bnpl", LineType = "amount", DebitAccountId = A("1210"), CreditAccountId = A("1200"), Description = "تحصيل عميل — تابي/تمارا", IsActive = true },
                new PostingRule { DocumentType = "bnpl_settlement_payout", LineType = "amount", DebitAccountId = A("1120"), CreditAccountId = A("1210"), Description = "تسوية تابي/تمارا — بنك", IsActive = true },
                new PostingRule { DocumentType = "supplier_payment", LineType = "amount", DebitAccountId = A("2100"), CreditAccountId = A("1110"), Description = "دفع مورد", IsActive = true },
                new PostingRule { DocumentType = "supplier_refund", LineType = "amount", DebitAccountId = A("1110"), CreditAccountId = A("2100"), Description = "استرداد من مورد — نقدي", IsActive = true },
                new PostingRule { DocumentType = "supplier_refund_bank", LineType = "amount", DebitAccountId = A("1120"), CreditAccountId = A("2100"), Description = "استرداد من مورد — بنك", IsActive = true },
                new PostingRule { DocumentType = "purchase_return", LineType = "subtotal", DebitAccountId = A("2100"), CreditAccountId = A("1300"), Description = "مرتجع مشتريات — مخزون", IsActive = true },
                new PostingRule { DocumentType = "purchase_return", LineType = "tax", DebitAccountId = A("2100"), CreditAccountId = A("1400"), Description = "مرتجع مشتريات — ضريبة", IsActive = true });
            await db.SaveChangesAsync();
        }

        if (!await db.ExpenseCategories.AnyAsync())
        {
            var generalId = await db.ChartOfAccounts.Where(a => a.AccountCode == "6100").Select(a => a.Id).FirstAsync();
            db.ExpenseCategories.AddRange(
                new ExpenseCategory { Code = "RENT", Name = "Rent", NameAr = "إيجار", AccountId = generalId, IsActive = true },
                new ExpenseCategory { Code = "UTIL", Name = "Utilities", NameAr = "مرافق", AccountId = generalId, IsActive = true },
                new ExpenseCategory { Code = "MAINT", Name = "Maintenance", NameAr = "صيانة", AccountId = generalId, IsActive = true });
            await db.SaveChangesAsync();
        }
    }

    private static async Task EnsureFiscalPeriodsAsync(IServiceProvider sp)
    {
        var data = sp.GetRequiredService<IAccountingDataAccess>();
        var db = sp.GetRequiredService<AsmpDbContext>();
        var branchId = await db.Branches.Select(b => b.Id).FirstOrDefaultAsync();
        if (branchId > 0)
            await data.EnsureDefaultFiscalPeriodAsync(branchId, default);
        await data.EnsureDefaultFiscalPeriodAsync(null, default);
    }

    private static async Task SeedSuppliersAsync(AsmpDbContext db)
    {
        if (await db.Suppliers.AnyAsync()) return;
        db.Suppliers.AddRange(
            new Supplier { Code = "SUP-CASTROL", Name = "Castrol Distributor", NameAr = "موزّع كاسترول", Phone = "0501111001", PaymentTermsDays = 30, IsActive = true, CreatedAt = DateTime.UtcNow },
            new Supplier { Code = "SUP-TOYOTA", Name = "Toyota Parts Co.", NameAr = "قطع تويوتا", Phone = "0501111002", PaymentTermsDays = 45, IsActive = true, CreatedAt = DateTime.UtcNow },
            new Supplier { Code = "SUP-OILS", Name = "Gulf Oils Wholesale", NameAr = "جملة زيوت الخليج", Phone = "0501111003", PaymentTermsDays = 15, IsActive = true, CreatedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();
    }

    private static async Task SeedPaymentMethodsAsync(AsmpDbContext db)
    {
        if (await db.PaymentMethods.AnyAsync()) return;
        db.PaymentMethods.AddRange(
            new PaymentMethod { Id = 1, Code = "Cash", Name = "Cash", NameAr = "نقدي", RequiresReference = false },
            new PaymentMethod { Id = 2, Code = "Card", Name = "Credit/Debit Card", NameAr = "بطاقة", RequiresReference = true },
            new PaymentMethod { Id = 3, Code = "BankTransfer", Name = "Bank Transfer", NameAr = "تحويل بنكي", RequiresReference = true },
            new PaymentMethod { Id = 4, Code = "Cheque", Name = "Cheque", NameAr = "شيك", RequiresReference = true },
            new PaymentMethod { Id = 5, Code = "Credit", Name = "On Account", NameAr = "آجل", RequiresReference = false },
            new PaymentMethod { Id = 6, Code = "Mada", Name = "Mada", NameAr = "مدى", RequiresReference = true },
            new PaymentMethod { Id = 7, Code = "Tabby", Name = "Tabby", NameAr = "تابي", RequiresReference = true },
            new PaymentMethod { Id = 8, Code = "Tamara", Name = "Tamara", NameAr = "تمارا", RequiresReference = true },
            new PaymentMethod { Id = 9, Code = "SupplierCredit", Name = "Supplier Credit", NameAr = "رصيد مسترد مورد", RequiresReference = false });
        await db.SaveChangesAsync();
    }

    private static async Task EnsurePurchaseReturnStatusesAsync(AsmpDbContext db)
    {
        var returnedByInvoice = await db.PurchaseReturns
            .GroupBy(r => r.OriginalInvoiceId)
            .Select(g => new { InvoiceId = g.Key, Total = g.Sum(x => x.GrandTotal) })
            .ToListAsync();

        if (returnedByInvoice.Count == 0) return;

        var invoiceIds = returnedByInvoice.Select(x => x.InvoiceId).ToList();
        var invoices = await db.PurchaseInvoices
            .Where(i => invoiceIds.Contains(i.Id) && i.Status != PurchaseInvoiceStatus.Returned)
            .ToListAsync();

        var returnedLookup = returnedByInvoice.ToDictionary(x => x.InvoiceId, x => x.Total);
        var changed = false;
        foreach (var invoice in invoices)
        {
            if (!returnedLookup.TryGetValue(invoice.Id, out var returnedTotal)) continue;
            if (returnedTotal < invoice.GrandTotal - 0.01m) continue;
            invoice.Status = PurchaseInvoiceStatus.Returned;
            changed = true;
        }

        if (changed)
            await db.SaveChangesAsync();
    }

    private static async Task EnsureSupplierCreditFeaturesAsync(AsmpDbContext db)
    {
        if (!await db.PaymentMethods.AnyAsync(m => m.Id == 9))
        {
            db.PaymentMethods.Add(new PaymentMethod
            {
                Id = 9,
                Code = "SupplierCredit",
                Name = "Supplier Credit",
                NameAr = "رصيد مسترد مورد",
                RequiresReference = false,
            });
            await db.SaveChangesAsync();
        }

        var codes = await db.ChartOfAccounts.ToDictionaryAsync(a => a.AccountCode, a => a.Id);
        if (!codes.TryGetValue("1110", out var cash) || !codes.TryGetValue("1120", out var bank) || !codes.TryGetValue("2100", out var ap))
            return;

        if (!await db.PostingRules.AnyAsync(r => r.DocumentType == "supplier_refund"))
        {
            db.PostingRules.Add(new PostingRule
            {
                DocumentType = "supplier_refund",
                LineType = "amount",
                DebitAccountId = cash,
                CreditAccountId = ap,
                Description = "استرداد من مورد — نقدي",
                IsActive = true,
            });
        }

        if (!await db.PostingRules.AnyAsync(r => r.DocumentType == "supplier_refund_bank"))
        {
            db.PostingRules.Add(new PostingRule
            {
                DocumentType = "supplier_refund_bank",
                LineType = "amount",
                DebitAccountId = bank,
                CreditAccountId = ap,
                Description = "استرداد من مورد — بنك",
                IsActive = true,
            });
        }

        await db.SaveChangesAsync();
    }

    private static async Task EnsurePurchaseReturnPostingRulesAsync(AsmpDbContext db)
    {
        if (await db.PostingRules.AnyAsync(r => r.DocumentType == "purchase_return"))
            return;

        var codes = await db.ChartOfAccounts.ToDictionaryAsync(a => a.AccountCode, a => a.Id);
        if (!codes.TryGetValue("2100", out var ap) || !codes.TryGetValue("1300", out var inv) || !codes.TryGetValue("1400", out var vat))
            return;

        db.PostingRules.AddRange(
            new PostingRule { DocumentType = "purchase_return", LineType = "subtotal", DebitAccountId = ap, CreditAccountId = inv, Description = "مرتجع مشتريات — مخزون", IsActive = true },
            new PostingRule { DocumentType = "purchase_return", LineType = "tax", DebitAccountId = ap, CreditAccountId = vat, Description = "مرتجع مشتريات — ضريبة", IsActive = true });
        await db.SaveChangesAsync();
    }

    private static async Task EnsureBankPaymentPostingRuleAsync(AsmpDbContext db)
    {
        if (await db.PostingRules.AnyAsync(r => r.DocumentType == "customer_payment_bank"))
            return;

        var bankId = await db.ChartOfAccounts.Where(a => a.AccountCode == "1120").Select(a => a.Id).FirstOrDefaultAsync();
        var arId = await db.ChartOfAccounts.Where(a => a.AccountCode == "1200").Select(a => a.Id).FirstOrDefaultAsync();
        if (bankId == 0 || arId == 0) return;

        db.PostingRules.Add(new PostingRule
        {
            DocumentType = "customer_payment_bank",
            LineType = "amount",
            DebitAccountId = bankId,
            CreditAccountId = arId,
            Description = "تحصيل عميل — بنك",
            IsActive = true,
        });
        await db.SaveChangesAsync();
    }

    private static async Task EnsureBnplSetupAsync(AsmpDbContext db)
    {
        if (!await db.PaymentMethods.AnyAsync(m => m.Code == "Tabby"))
        {
            db.PaymentMethods.Add(new PaymentMethod
            {
                Id = 7, Code = "Tabby", Name = "Tabby", NameAr = "تابي", RequiresReference = true,
            });
        }

        if (!await db.PaymentMethods.AnyAsync(m => m.Code == "Tamara"))
        {
            db.PaymentMethods.Add(new PaymentMethod
            {
                Id = 8, Code = "Tamara", Name = "Tamara", NameAr = "تمارا", RequiresReference = true,
            });
        }

        if (!await db.ChartOfAccounts.AnyAsync(a => a.AccountCode == "1210"))
        {
            db.ChartOfAccounts.Add(new ChartOfAccount
            {
                AccountCode = "1210",
                Name = "BNPL Receivable",
                NameAr = "ذمم تابي/تمارا",
                AccountTypeId = 1,
                IsPostable = true,
                IsSystem = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        var bnplId = await db.ChartOfAccounts.Where(a => a.AccountCode == "1210").Select(a => a.Id).FirstOrDefaultAsync();
        var bankId = await db.ChartOfAccounts.Where(a => a.AccountCode == "1120").Select(a => a.Id).FirstOrDefaultAsync();
        var arId = await db.ChartOfAccounts.Where(a => a.AccountCode == "1200").Select(a => a.Id).FirstOrDefaultAsync();
        if (bnplId == 0 || bankId == 0 || arId == 0) return;

        if (!await db.PostingRules.AnyAsync(r => r.DocumentType == "customer_payment_bnpl"))
        {
            db.PostingRules.Add(new PostingRule
            {
                DocumentType = "customer_payment_bnpl",
                LineType = "amount",
                DebitAccountId = bnplId,
                CreditAccountId = arId,
                Description = "تحصيل عميل — تابي/تمارا",
                IsActive = true,
            });
        }

        if (!await db.PostingRules.AnyAsync(r => r.DocumentType == "bnpl_settlement_payout"))
        {
            db.PostingRules.Add(new PostingRule
            {
                DocumentType = "bnpl_settlement_payout",
                LineType = "amount",
                DebitAccountId = bankId,
                CreditAccountId = bnplId,
                Description = "تسوية تابي/تمارا — بنك",
                IsActive = true,
            });
        }

        await db.SaveChangesAsync();
    }

    private static async Task SeedRolesAsync(RoleManager<ApplicationRole> roleManager)
    {
        var roles = new (string Name, string NameAr, string? Description)[]
        {
            (SystemRoles.Admin, "مدير النظام", "صلاحيات كاملة"),
            (SystemRoles.Manager, "مدير", "إدارة الفرع والعمليات"),
            (SystemRoles.Cashier, "أمين صندوق", "المبيعات والعملاء"),
            (SystemRoles.Technician, "فني", "مركز الخدمة"),
            (SystemRoles.Viewer, "مشاهد", "قراءة فقط"),
        };

        foreach (var (name, nameAr, desc) in roles)
        {
            if (await roleManager.RoleExistsAsync(name)) continue;
            await roleManager.CreateAsync(new ApplicationRole
            {
                Name = name,
                NameAr = nameAr,
                Description = desc,
                IsSystem = true,
                NormalizedName = name.ToUpperInvariant(),
            });
        }
    }

    private static async Task SeedPermissionsAsync(AsmpDbContext db)
    {
        if (await db.Permissions.AnyAsync()) return;

        var modules = Permissions.All.Select(code =>
        {
            var parts = code.Split(':');
            return new Permission
            {
                Code = code,
                Module = parts[0],
                Name = code,
                NameAr = code,
            };
        });
        db.Permissions.AddRange(modules);
        await db.SaveChangesAsync();

        foreach (var roleName in SystemRoles.All)
        {
            if (!Permissions.RolePermissions.TryGetValue(roleName, out var perms)) continue;
            var role = await db.Roles.FirstAsync(r => r.Name == roleName);
            var permIds = await db.Permissions
                .Where(p => perms.Contains(p.Code))
                .Select(p => p.Id)
                .ToListAsync();

            foreach (var permId in permIds)
            {
                db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = permId });
            }
        }
        await db.SaveChangesAsync();
    }

    private static async Task EnsureRolePermissionsAsync(AsmpDbContext db)
    {
        if (!await db.Permissions.AnyAsync()) return;

        foreach (var roleName in SystemRoles.All)
        {
            if (!Permissions.RolePermissions.TryGetValue(roleName, out var expected)) continue;
            var role = await db.Roles.FirstOrDefaultAsync(r => r.Name == roleName);
            if (role is null) continue;

            var expectedIds = await db.Permissions
                .Where(p => expected.Contains(p.Code))
                .Select(p => p.Id)
                .ToListAsync();

            var currentIds = await db.RolePermissions
                .Where(rp => rp.RoleId == role.Id)
                .Select(rp => rp.PermissionId)
                .ToListAsync();

            foreach (var permId in expectedIds.Except(currentIds))
                db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = permId });
        }

        await db.SaveChangesAsync();
    }

    private static async Task SeedBranchesAsync(AsmpDbContext db)
    {
        if (await db.Branches.AnyAsync()) return;

        db.Branches.Add(new Branch
        {
            Code = "HQ",
            Name = "Head Office",
            NameAr = "المقر الرئيسي",
            IsHeadOffice = true,
            IsActive = true,
        });
        db.Branches.Add(new Branch
        {
            Code = "BR01",
            Name = "Branch 1",
            NameAr = "الفرع الأول",
            IsActive = true,
        });
        await db.SaveChangesAsync();
    }

    private static async Task SeedUsersAsync(AsmpDbContext db, UserManager<ApplicationUser> userManager)
    {
        if (await userManager.Users.AnyAsync()) return;

        var hqBranch = await db.Branches.FirstAsync(b => b.Code == "HQ");

        var admin = new ApplicationUser
        {
            UserName = "admin",
            Email = "admin@asmp.local",
            FullName = "مدير النظام",
            FullNameAr = "مدير النظام",
            IsGlobalAdmin = true,
            IsActive = true,
            EmailConfirmed = true,
            DefaultBranchId = hqBranch.Id,
        };
        await userManager.CreateAsync(admin, "Admin@123");
        await userManager.AddToRoleAsync(admin, SystemRoles.Admin);
        db.UserBranches.Add(new UserBranch { UserId = admin.Id, BranchId = hqBranch.Id, IsDefault = true });

        var cashier = new ApplicationUser
        {
            UserName = "cashier",
            Email = "cashier@asmp.local",
            FullName = "أمين الصندوق",
            FullNameAr = "أمين الصندوق",
            IsActive = true,
            EmailConfirmed = true,
            DefaultBranchId = hqBranch.Id,
        };
        await userManager.CreateAsync(cashier, "Cashier@123");
        await userManager.AddToRoleAsync(cashier, SystemRoles.Cashier);
        db.UserBranches.Add(new UserBranch { UserId = cashier.Id, BranchId = hqBranch.Id, IsDefault = true });

        await db.SaveChangesAsync();
    }

    private static async Task SeedCustomersAsync(AsmpDbContext db)
    {
        if (await db.Customers.AnyAsync()) return;

        var samples = new[]
        {
            Customer.Create(CustomerType.Individual, "أحمد محمد", "Ahmed Mohammed",
                "ahmed@example.com", "0555123456", null, "عميل مميز", 5000m),
            Customer.Create(CustomerType.Individual, "خالد عبدالله", "Khalid Abdullah",
                "khalid@example.com", "0501234567", null, null, 0m),
            Customer.Create(CustomerType.Company, "شركة النور للنقل", "Al-Noor Transport Co.",
                "info@alnoor.sa", "0112345678", "300123456700003", "شركة كبيرة", 50000m),
            Customer.Create(CustomerType.Individual, "سارة أحمد", "Sarah Ahmed",
                "sarah@example.com", "0533334444", null, null, 1000m),
            Customer.Create(CustomerType.Company, "مؤسسة الفجر التجارية", "Al-Fajr Trading Est.",
                null, "0114567890", "300999888700003", null, 25000m),
        };

        foreach (var r in samples)
            if (r.IsSuccess) db.Customers.Add(r.Value!);

        await db.SaveChangesAsync();
    }

    private static async Task EnsureVehicleCatalogAsync(AsmpDbContext db)
    {
        foreach (var entry in VehicleMakeModelCatalog.Makes)
        {
            var make = await db.VehicleMakes
                .FirstOrDefaultAsync(m => m.Name.ToUpper() == entry.Name.ToUpper());

            if (make is null)
            {
                make = new VehicleMake
                {
                    Name = entry.Name,
                    NameAr = VehicleMakeModelCatalog.SanitizeNameAr(entry.NameAr),
                    IsActive = true,
                };
                db.VehicleMakes.Add(make);
                await db.SaveChangesAsync();
            }
            else
            {
                make.Name = entry.Name;
                make.NameAr = VehicleMakeModelCatalog.SanitizeNameAr(entry.NameAr) ?? make.NameAr;
                make.IsActive = true;
            }

            foreach (var modelEntry in entry.Models)
            {
                var model = await db.VehicleModels.FirstOrDefaultAsync(m =>
                    m.MakeId == make.Id && m.Name.ToUpper() == modelEntry.Name.ToUpper());

                if (model is null)
                {
                    db.VehicleModels.Add(new VehicleModel
                    {
                        MakeId = make.Id,
                        Name = modelEntry.Name,
                        NameAr = VehicleMakeModelCatalog.SanitizeNameAr(modelEntry.NameAr),
                        IsActive = true,
                    });
                }
                else
                {
                    model.Name = modelEntry.Name;
                    model.NameAr = VehicleMakeModelCatalog.SanitizeNameAr(modelEntry.NameAr) ?? model.NameAr;
                    model.IsActive = true;
                }
            }
        }

        await db.SaveChangesAsync();
    }

    private static async Task SeedVehiclesAsync(AsmpDbContext db)
    {
        if (await db.Vehicles.AnyAsync()) return;

        var customers = await db.Customers.OrderBy(c => c.Id).Take(3).ToListAsync();
        if (customers.Count == 0) return;

        var camry = await db.VehicleModels.FirstOrDefaultAsync(m => m.Name == "Camry");
        var elantra = await db.VehicleModels.FirstOrDefaultAsync(m => m.Name == "Elantra");

        var samples = new List<Vehicle>();
        if (customers.Count > 0)
        {
            var v1 = Vehicle.Create(
                customers[0].Id, "أ ب ج 1234", "الرياض",
                camry?.MakeId, camry?.Id, "Toyota", "Camry", 2022,
                "1HGBH41JXMN109186", "أبيض", FuelType.Gasoline, TransmissionType.Automatic,
                45000, 40000, 40000, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-120)),
                5000, 180, "مركبة العميل الرئيسية");
            if (v1.IsSuccess) samples.Add(v1.Value!);
        }
        if (customers.Count > 1)
        {
            var v2 = Vehicle.Create(
                customers[1].Id, "د هـ و 5678", "جدة",
                elantra?.MakeId, elantra?.Id, "Hyundai", "Elantra", 2020,
                null, "أسود", FuelType.Gasoline, TransmissionType.Automatic,
                82000, 75000, 75000, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-200)),
                5000, 180, null);
            if (v2.IsSuccess) samples.Add(v2.Value!);
        }
        if (customers.Count > 2)
        {
            var v3 = Vehicle.Create(
                customers[2].Id, "XYZ 999", null,
                null, null, "Mercedes", "Actros", 2019,
                "WDB9634031L123456", null, FuelType.Diesel, TransmissionType.Manual,
                210000, 205000, 205000, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-30)),
                10000, 90, "شاحنة نقل");
            if (v3.IsSuccess) samples.Add(v3.Value!);
        }

        db.Vehicles.AddRange(samples);
        await db.SaveChangesAsync();
    }

    private static async Task SeedInventoryAsync(IServiceProvider sp, AsmpDbContext db)
    {
        if (await db.Products.AnyAsync()) return;

        var branch = await db.Branches.FirstAsync(b => b.Code == "HQ");
        var admin = await db.Users.FirstAsync(u => u.UserName == "admin");

        var catParts = Category.Create("PARTS", "Parts", "قطع غيار", null, 1);
        var catOil = Category.Create("OILS", "Oils & Fluids", "زيوت وسوائل", null, 2);
        var catFilters = Category.Create("FILTERS", "Filters", "فلاتر", null, 3);
        var catTires = Category.Create("TIRES", "Tires", "كفرات وإطارات", null, 4);
        db.Categories.AddRange(catParts, catOil, catFilters, catTires);
        await db.SaveChangesAsync();

        var products = new[]
        {
            Product.Create("OIL-5W30-4L", "زيت محرك 5W30 — 4 لتر", "Engine Oil 5W30 4L", catOil.Id,
                ProductType.Consumable, "PCS", 45, 75, 15, 10, 100, "628100000001", "Castrol", null),
            Product.Create("FILTER-OIL-TOY", "فلتر زيت تويوتا", "Toyota Oil Filter", catFilters.Id,
                ProductType.Part, "PCS", 12, 28, 15, 5, 50, "04152-YZZA1", "Toyota", null),
            Product.Create("FILTER-AIR-UNI", "فلتر هواء عام", "Universal Air Filter", catFilters.Id,
                ProductType.Part, "PCS", 18, 35, 15, 3, 30, "17801-28010", null, null),
            Product.Create("BRAKE-PAD-F", "فحمات فرامل أمامية", "Front Brake Pads", catParts.Id,
                ProductType.Part, "PCS", 85, 150, 15, 4, 20, "BP-FRONT-001", "Brembo", null),
            Product.Create("COOLANT-1L", "سائل تبريد 1 لتر", "Coolant 1L", catOil.Id,
                ProductType.Consumable, "PCS", 8, 18, 15, 20, 200, "COOL-1L-RED", null, null),
            Product.Create("TIRE-205-55-R16", "كفر 205/55 R16", "Tire 205/55 R16", catTires.Id,
                ProductType.Part, "PCS", 220, 380, 15, 4, 40, "TIRE-205-55-R16", "Michelin", null),
        };

        foreach (var r in products)
            if (r.IsSuccess) db.Products.Add(r.Value!);
        await db.SaveChangesAsync();

        var posting = sp.GetRequiredService<IInventoryPostingService>();
        var stockData = new (string sku, decimal qty, decimal cost)[]
        {
            ("OIL-5W30-4L", 48, 45),
            ("FILTER-OIL-TOY", 25, 12),
            ("FILTER-AIR-UNI", 2, 18),
            ("BRAKE-PAD-F", 8, 85),
            ("COOLANT-1L", 120, 8),
            ("TIRE-205-55-R16", 16, 220),
        };

        foreach (var (sku, qty, cost) in stockData)
        {
            var product = await db.Products.FirstAsync(p => p.Sku == sku);
            await posting.PostAsync(new InventoryPostRequest(
                branch.Id, product.Id, InventoryTransactionType.PurchaseReceipt,
                qty, cost, "seed", 1, null, "رصيد افتتاحي",
                $"seed-{product.Id}"), admin.Id);
        }
    }

    private static async Task EnsureTiresCatalogAsync(IServiceProvider sp, AsmpDbContext db)
    {
        if (!await db.Categories.AnyAsync(c => c.Code == "TIRES"))
        {
            db.Categories.Add(Category.Create("TIRES", "Tires", "كفرات وإطارات", null, 4));
            await db.SaveChangesAsync();
        }

        if (!await db.WorkshopServices.AnyAsync(s => s.Code == "TIRE-CHANGE"))
        {
            db.WorkshopServices.Add(new WorkshopServiceCatalog
            {
                Code = "TIRE-CHANGE",
                Name = "Tire Change",
                NameAr = "تبديل كفرات",
                DefaultHours = 1,
                DefaultPrice = 120,
                TaxRate = 15,
                SortOrder = 5,
            });
            await db.SaveChangesAsync();
        }

        if (await db.Products.AnyAsync(p => p.Sku == "TIRE-205-55-R16"))
            return;

        var catTires = await db.Categories.FirstOrDefaultAsync(c => c.Code == "TIRES");
        if (catTires is null)
            return;

        var created = Product.Create(
            "TIRE-205-55-R16", "كفر 205/55 R16", "Tire 205/55 R16", catTires.Id,
            ProductType.Part, "PCS", 220, 380, 15, 4, 40, "TIRE-205-55-R16", "Michelin", null);
        if (created.IsFailure)
            return;

        db.Products.Add(created.Value!);
        await db.SaveChangesAsync();

        var branch = await db.Branches.FirstOrDefaultAsync(b => b.IsActive);
        var admin = await db.Users.FirstOrDefaultAsync(u => u.UserName == "admin");
        if (branch is null || admin is null)
            return;

        var posting = sp.GetRequiredService<IInventoryPostingService>();
        await posting.PostAsync(new InventoryPostRequest(
            branch.Id, created.Value!.Id, InventoryTransactionType.PurchaseReceipt,
            16, 220, "seed", 1, null, "رصيد كفرات افتتاحي",
            $"seed-tire-{created.Value.Id}"), admin.Id);
    }

    /// <summary>فئات المنتجات القياسية — تُضاف الناقصة وتُصحّح التسميات العربية للبيانات القديمة.</summary>
    private static async Task EnsureProductCategoriesAsync(AsmpDbContext db)
    {
        var catalog = new (string Code, string NameEn, string NameAr, int Sort)[]
        {
            ("PARTS", "Parts", "قطع غيار", 1),
            ("OILS", "Oils & Fluids", "زيوت وسوائل", 2),
            ("FILTERS", "Filters", "فلاتر", 3),
            ("TIRES", "Tires", "كفرات وإطارات", 4),
            ("BRAKES", "Brakes", "فرامل", 5),
            ("BATTERY", "Batteries", "بطاريات", 6),
            ("ELECTRICAL", "Electrical", "كهرباء وإضاءة", 7),
            ("SUSPENSION", "Suspension", "تعليق ومساعدات", 8),
            ("ENGINE", "Engine", "محرك", 9),
            ("TRANSMISSION", "Transmission", "ناقل حركة", 10),
            ("COOLING", "Cooling", "تبريد", 11),
            ("AC", "AC & Climate", "تكييف", 12),
            ("BODY", "Body Parts", "هيكل وصدامات", 13),
            ("ACCESSORIES", "Accessories", "إكسسوارات", 14),
            ("TOOLS", "Tools & Equipment", "أدوات ومعدات", 15),
            ("CONSUMABLES", "Workshop Consumables", "مستهلكات مركز الخدمة", 16),
        };

        foreach (var (code, nameEn, nameAr, sort) in catalog)
        {
            var existing = await db.Categories.FirstOrDefaultAsync(c => c.Code == code);
            if (existing is null)
            {
                db.Categories.Add(Category.Create(code, nameEn, nameAr, null, sort));
                continue;
            }

            existing.Name = nameEn;
            existing.NameAr = nameAr;
            existing.SortOrder = sort;
            existing.IsActive = true;
        }

        await db.SaveChangesAsync();
    }

    private static async Task EnsureProductBrandsAsync(AsmpDbContext db)
    {
        foreach (var (name, nameAr, sort) in ProductBrandCatalog.Items)
            await UpsertBrandAsync(db, name, ProductBrandCatalog.SanitizeNameAr(nameAr), sort);

        var fromProducts = await db.Products.AsNoTracking()
            .Where(p => p.Brand != null && p.Brand != "")
            .Select(p => p.Brand!)
            .Distinct()
            .ToListAsync();

        var sortBase = 500;
        foreach (var name in fromProducts)
        {
            if (await db.ProductBrands.AnyAsync(b => b.Name.ToUpper() == name.ToUpper()))
                continue;
            await UpsertBrandAsync(db, name, null, sortBase++);
        }

        await SanitizeExistingBrandNamesAsync(db);
    }

    private static async Task SanitizeExistingBrandNamesAsync(AsmpDbContext db)
    {
        var catalogMap = ProductBrandCatalog.Items.ToDictionary(
            x => x.Name.ToUpperInvariant(),
            x => ProductBrandCatalog.SanitizeNameAr(x.NameAr));

        var brands = await db.ProductBrands.ToListAsync();
        foreach (var brand in brands)
        {
            if (catalogMap.TryGetValue(brand.Name.ToUpperInvariant(), out var catalogAr))
                brand.NameAr = catalogAr;
            else
                brand.NameAr = ProductBrandCatalog.SanitizeNameAr(brand.NameAr);
        }

        await db.SaveChangesAsync();
    }

    private static async Task UpsertBrandAsync(AsmpDbContext db, string name, string? nameAr, int sort)
    {
        var existing = await db.ProductBrands.FirstOrDefaultAsync(b => b.Name.ToUpper() == name.ToUpper());
        if (existing is not null)
        {
            existing.Name = name;
            existing.NameAr = ProductBrandCatalog.SanitizeNameAr(nameAr);
            existing.SortOrder = sort;
            existing.IsActive = true;
            await db.SaveChangesAsync();
            return;
        }

        var code = await NextUniqueBrandCodeAsync(db, name, sort);
        db.ProductBrands.Add(ProductBrand.Create(code, name, ProductBrandCatalog.SanitizeNameAr(nameAr), sort));
        await db.SaveChangesAsync();
    }

    private static async Task<string> NextUniqueBrandCodeAsync(AsmpDbContext db, string name, int sort)
    {
        var baseCode = new string(name.ToUpperInvariant().Where(char.IsLetterOrDigit).Take(20).ToArray());
        if (baseCode.Length < 2) baseCode = $"BR{sort:D3}";

        var code = baseCode;
        var suffix = 1;
        while (await db.ProductBrands.AnyAsync(b => b.Code == code))
        {
            var trimmed = baseCode.Length > 18 ? baseCode[..18] : baseCode;
            code = $"{trimmed}{suffix++}";
        }

        return code;
    }
}
