using ASMP.Domain.Auth;
using ASMP.Domain.Common;
using ASMP.Domain.Customers;
using ASMP.Domain.Inventory;
using ASMP.Domain.Products;
using ASMP.Domain.Accounting;
using ASMP.Domain.Audit;
using ASMP.Domain.Purchases;
using ASMP.Domain.Sales;
using ASMP.Domain.Vehicles;
using ASMP.Domain.Workshop;
using ASMP.Domain.Notifications;
using ASMP.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Infrastructure.Persistence;

public sealed class AsmpDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, long,
    IdentityUserClaim<long>, IdentityUserRole<long>, IdentityUserLogin<long>,
    IdentityRoleClaim<long>, IdentityUserToken<long>>
{
    public AsmpDbContext(DbContextOptions<AsmpDbContext> options) : base(options) { }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerNote> CustomerNotes => Set<CustomerNote>();
    public DbSet<CustomerActivity> CustomerActivities => Set<CustomerActivity>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<VehicleMake> VehicleMakes => Set<VehicleMake>();
    public DbSet<VehicleModel> VehicleModels => Set<VehicleModel>();
    public DbSet<MileageLog> MileageLogs => Set<MileageLog>();
    public DbSet<VehicleActivity> VehicleActivities => Set<VehicleActivity>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserBranch> UserBranches => Set<UserBranch>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<ProductBrand> ProductBrands => Set<ProductBrand>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductBarcode> ProductBarcodes => Set<ProductBarcode>();
    public DbSet<InventoryLedgerEntry> InventoryLedger => Set<InventoryLedgerEntry>();
    public DbSet<InventoryStock> InventoryStocks => Set<InventoryStock>();
    public DbSet<StockAdjustment> StockAdjustments => Set<StockAdjustment>();
    public DbSet<StockAdjustmentLine> StockAdjustmentLines => Set<StockAdjustmentLine>();
    public DbSet<SalesInvoice> SalesInvoices => Set<SalesInvoice>();
    public DbSet<SalesInvoiceLine> SalesInvoiceLines => Set<SalesInvoiceLine>();
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PaymentAllocation> PaymentAllocations => Set<PaymentAllocation>();
    public DbSet<BnplSettlement> BnplSettlements => Set<BnplSettlement>();
    public DbSet<SalesReturn> SalesReturns => Set<SalesReturn>();
    public DbSet<SalesReturnLine> SalesReturnLines => Set<SalesReturnLine>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<SupplierBranchAccount> SupplierBranchAccounts => Set<SupplierBranchAccount>();
    public DbSet<PurchaseInvoice> PurchaseInvoices => Set<PurchaseInvoice>();
    public DbSet<PurchaseInvoiceLine> PurchaseInvoiceLines => Set<PurchaseInvoiceLine>();
    public DbSet<PurchaseReturn> PurchaseReturns => Set<PurchaseReturn>();
    public DbSet<PurchaseReturnLine> PurchaseReturnLines => Set<PurchaseReturnLine>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderLine> PurchaseOrderLines => Set<PurchaseOrderLine>();
    public DbSet<GoodsReceiptNote> GoodsReceiptNotes => Set<GoodsReceiptNote>();
    public DbSet<GoodsReceiptLine> GoodsReceiptLines => Set<GoodsReceiptLine>();
    public DbSet<AccountType> AccountTypes => Set<AccountType>();
    public DbSet<ChartOfAccount> ChartOfAccounts => Set<ChartOfAccount>();
    public DbSet<FiscalPeriod> FiscalPeriods => Set<FiscalPeriod>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalEntryLine> JournalEntryLines => Set<JournalEntryLine>();
    public DbSet<PostingRule> PostingRules => Set<PostingRule>();
    public DbSet<ExpenseCategory> ExpenseCategories => Set<ExpenseCategory>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<WorkshopBay> WorkshopBays => Set<WorkshopBay>();
    public DbSet<WorkshopServiceCatalog> WorkshopServices => Set<WorkshopServiceCatalog>();
    public DbSet<Visit> Visits => Set<Visit>();
    public DbSet<ServiceOrder> ServiceOrders => Set<ServiceOrder>();
    public DbSet<ServiceOrderLine> ServiceOrderLines => Set<ServiceOrderLine>();
    public DbSet<ServiceOrderStatusHistory> ServiceOrderStatusHistory => Set<ServiceOrderStatusHistory>();
    public DbSet<LaborTimesheet> LaborTimesheets => Set<LaborTimesheet>();
    public DbSet<InspectionTemplate> InspectionTemplates => Set<InspectionTemplate>();
    public DbSet<InspectionTemplateItem> InspectionTemplateItems => Set<InspectionTemplateItem>();
    public DbSet<Inspection> Inspections => Set<Inspection>();
    public DbSet<InspectionResult> InspectionResults => Set<InspectionResult>();
    public DbSet<NotificationTemplate> NotificationTemplates => Set<NotificationTemplate>();
    public DbSet<AppNotification> AppNotifications => Set<AppNotification>();
    public DbSet<NotificationDelivery> NotificationDeliveries => Set<NotificationDelivery>();
    public DbSet<NotificationScheduledJob> NotificationScheduledJobs => Set<NotificationScheduledJob>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        base.OnModelCreating(mb);

        mb.Entity<ApplicationUser>().ToTable("users");
        mb.Entity<ApplicationRole>().ToTable("roles");
        mb.Entity<IdentityUserRole<long>>().ToTable("user_roles");
        mb.Entity<IdentityUserClaim<long>>().ToTable("user_claims");
        mb.Entity<IdentityUserLogin<long>>().ToTable("user_logins");
        mb.Entity<IdentityRoleClaim<long>>().ToTable("role_claims");
        mb.Entity<IdentityUserToken<long>>().ToTable("user_tokens");

        mb.ApplyConfigurationsFromAssembly(typeof(AsmpDbContext).Assembly);

        foreach (var entity in mb.Model.GetEntityTypes())
        {
            if (typeof(ISoftDelete).IsAssignableFrom(entity.ClrType))
            {
                var parameter = System.Linq.Expressions.Expression.Parameter(entity.ClrType, "e");
                var prop = System.Linq.Expressions.Expression.Property(parameter, nameof(ISoftDelete.IsDeleted));
                var falseConst = System.Linq.Expressions.Expression.Constant(false);
                var body = System.Linq.Expressions.Expression.Equal(prop, falseConst);
                var lambda = System.Linq.Expressions.Expression.Lambda(body, parameter);
                mb.Entity(entity.ClrType).HasQueryFilter(lambda);
            }
        }
    }

    public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<IAuditable>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = now;
                    break;
                case EntityState.Modified:
                    entry.Entity.UpdatedAt = now;
                    break;
            }
        }
        return await base.SaveChangesAsync(ct);
    }
}
