using ASMP.Application;
using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Infrastructure.Auth;
using ASMP.Infrastructure.Cqrs;
using ASMP.Infrastructure.Identity;
using ASMP.Infrastructure.Persistence;
using ASMP.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ASMP.Application.Abstractions.Inventory;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Abstractions.Accounting;
using ASMP.Application.Abstractions.Audit;
using ASMP.Infrastructure.Accounting;
using ASMP.Infrastructure.Audit;
using ASMP.Infrastructure.Inventory;
using ASMP.Application.Abstractions.Notifications;
using ASMP.Infrastructure.Notifications;

namespace ASMP.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var connectionString = config.GetConnectionString("DefaultConnection")
            ?? "Data Source=asmp.db";
        var provider = config["Database:Provider"] ?? "Sqlite";

        services.AddDbContext<AsmpDbContext>(options =>
        {
            if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
            {
                options.UseSqlServer(connectionString, sql =>
                {
                    sql.MigrationsAssembly(typeof(AsmpDbContext).Assembly.FullName);
                    sql.EnableRetryOnFailure(maxRetryCount: 3);
                });
            }
            else
            {
                options.UseSqlite(connectionString);
            }

            if (config.GetValue<bool>("Database:EnableSensitiveLogging"))
                options.EnableSensitiveDataLogging();
        });

        services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
        {
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            options.Lockout.AllowedForNewUsers = true;
            options.User.RequireUniqueEmail = true;
        })
        .AddEntityFrameworkStores<AsmpDbContext>()
        .AddDefaultTokenProviders();

        services.AddMemoryCache();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IInventoryPostingService, InventoryPostingService>();
        services.AddScoped<IInventoryDataAccess, InventoryDataAccess>();
        services.AddScoped<IPosDataAccess, PosDataAccess>();
        services.AddScoped<ISalesDataAccess, SalesDataAccess>();
        services.AddScoped<IPurchasesDataAccess, PurchasesDataAccess>();
        services.AddScoped<IAccountingDataAccess, AccountingDataAccess>();
        services.AddScoped<IReportsDataAccess, ReportsDataAccess>();
        services.AddScoped<ISalesExportDataAccess, SalesExportDataAccess>();
        services.AddScoped<IPurchasesExportDataAccess, PurchasesExportDataAccess>();
        services.AddScoped<IInventoryExportDataAccess, InventoryExportDataAccess>();
        services.AddScoped<IFinancialExportDataAccess, FinancialExportDataAccess>();
        services.AddScoped<ISalesExportBuilder, Exports.SalesExportBuilder>();
        services.AddScoped<IPurchasesExportBuilder, Exports.PurchasesExportBuilder>();
        services.AddScoped<IInventoryExportBuilder, Exports.InventoryExportBuilder>();
        services.AddScoped<IProductExportBuilder, Exports.ProductExportBuilder>();
        services.AddScoped<IFinancialExportBuilder, Exports.FinancialExportBuilder>();
        services.AddScoped<IAccountingExportBuilder, Exports.AccountingExportBuilder>();
        services.AddScoped<IWorkshopDataAccess, WorkshopDataAccess>();
        services.AddScoped<INotificationsDataAccess, NotificationsDataAccess>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<INotificationJobProcessor, NotificationJobProcessor>();
        services.AddScoped<IEmailSender, LogEmailSender>();
        services.AddScoped<IWhatsAppSender, LogWhatsAppSender>();
        services.AddHostedService<NotificationBackgroundService>();
        services.AddScoped<IJournalPostingService, JournalPostingService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IDispatcher, Dispatcher>();

        services.Configure<JwtOptions>(config.GetSection("Jwt"));
        services.Configure<OrganizationOptions>(config.GetSection(OrganizationOptions.SectionName));

        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<IPermissionService, PermissionService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserManagementService, UserManagementService>();
        services.AddScoped<IBranchManagementService, BranchManagementService>();
        services.AddScoped<IRolesCatalogService, RolesCatalogService>();
        services.AddScoped<IBranchScopeService, BranchScopeService>();
        services.AddScoped<IBranchContext, BranchContext>();
        services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();

        services.AddApplication();

        return services;
    }
}
