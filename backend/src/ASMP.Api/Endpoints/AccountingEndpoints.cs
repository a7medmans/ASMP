using ASMP.Api.Extensions;
using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Accounting.Commands;
using ASMP.Application.Modules.Accounting.Dtos;
using ASMP.Application.Modules.Accounting.Queries;
using Microsoft.AspNetCore.Mvc;

namespace ASMP.Api.Endpoints;

internal static class AccountingEndpoints
{
    public static RouteGroupBuilder MapAccountingEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/accounting").WithTags("Accounting").RequireAuthorization();

        g.MapGet("/account-types", async (HttpContext ctx, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new ListAccountTypesQuery(), ct)).ToApiOk(ctx))
            .RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapGet("/accounts", async (HttpContext ctx, int? page, int? pageSize, string? search, bool? activeOnly, byte? accountTypeId, IDispatcher d, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 50, Search = search };
            return (await d.QueryAsync(new ListAccountsQuery(req, activeOnly, accountTypeId), ct)).ToApiPaged(ctx);
        }).RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapGet("/accounts/{id:long}", async (HttpContext ctx, long id, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new GetAccountQuery(id), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapPost("/accounts", async (HttpContext ctx, [FromBody] CreateAccountRequest req, ICurrentUser cu, IDispatcher d, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await d.SendAsync(new CreateAccountCommand(req, cu.UserId.Value), ct)).ToApiCreated(ctx, "");
        }).RequireAuthorization($"perm:{Permissions.AccountingWrite}");

        g.MapPut("/accounts/{id:long}", async (HttpContext ctx, long id, [FromBody] UpdateAccountRequest req, IDispatcher d, CancellationToken ct) =>
            (await d.SendAsync(new UpdateAccountCommand(id, req), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.AccountingWrite}");

        g.MapGet("/journal", async (HttpContext ctx, int? page, int? pageSize, string? search, long? branchId, DateOnly? from, DateOnly? to, byte? status, IDispatcher d, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20, Search = search };
            return (await d.QueryAsync(new ListJournalEntriesQuery(req, branchId, from, to, status), ct)).ToApiPaged(ctx);
        }).RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapGet("/journal/{id:long}", async (HttpContext ctx, long id, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new GetJournalEntryQuery(id), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapPost("/journal", async (HttpContext ctx, [FromBody] CreateManualJournalRequest req, long? branchId, ICurrentUser cu, IDispatcher d, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await d.SendAsync(new CreateManualJournalCommand(req, branchId, cu.UserId.Value), ct)).ToApiCreated(ctx, "");
        }).RequireAuthorization($"perm:{Permissions.AccountingWrite}");

        g.MapGet("/reports/general-ledger", async (HttpContext ctx, long? branchId, DateOnly? from, DateOnly? to, long? accountId, IDispatcher d, CancellationToken ct) =>
        {
            var f = from ?? DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-1));
            var t = to ?? DateOnly.FromDateTime(DateTime.UtcNow);
            return (await d.QueryAsync(new GetGeneralLedgerQuery(branchId, f, t, accountId), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapGet("/reports/trial-balance", async (HttpContext ctx, long? branchId, DateOnly? asOf, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new GetTrialBalanceQuery(branchId, asOf), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapGet("/reports/profit-loss", async (HttpContext ctx, long? branchId, DateOnly? from, DateOnly? to, IDispatcher d, CancellationToken ct) =>
        {
            var f = from ?? DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-1));
            var t = to ?? DateOnly.FromDateTime(DateTime.UtcNow);
            return (await d.QueryAsync(new GetProfitAndLossQuery(branchId, f, t), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapGet("/reports/financial-summary", async (HttpContext ctx, long? branchId, DateOnly? asOf, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new GetFinancialSummaryQuery(branchId, asOf), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapGet("/reports/profit-trend", async (HttpContext ctx, long? branchId, DateOnly? from, DateOnly? to, IDispatcher d, CancellationToken ct) =>
        {
            var f = from ?? DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-1));
            var t = to ?? DateOnly.FromDateTime(DateTime.UtcNow);
            return (await d.QueryAsync(new GetDailyProfitTrendQuery(branchId, f, t), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapGet("/reports/export/general-ledger", async (
                HttpContext ctx, long? branchId, DateOnly? from, DateOnly? to, long? accountId, string? format,
                IDispatcher d, CancellationToken ct) =>
            {
                var result = await d.QueryAsync(new ExportGeneralLedgerQuery(branchId, from, to, accountId, format ?? "xlsx"), ct);
                if (result.IsFailure) return result.ToApiResult(ctx);
                var file = result.Value!;
                return Results.File(file.Content, file.ContentType, file.FileName);
            }).RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapGet("/reports/export/chart-of-accounts", async (
                HttpContext ctx, long? branchId, string? format,
                IDispatcher d, CancellationToken ct) =>
            {
                var result = await d.QueryAsync(new ExportChartOfAccountsQuery(branchId, format ?? "xlsx"), ct);
                if (result.IsFailure) return result.ToApiResult(ctx);
                var file = result.Value!;
                return Results.File(file.Content, file.ContentType, file.FileName);
            }).RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapGet("/reports/export/income-statement", async (HttpContext ctx, long? branchId, DateOnly? from, DateOnly? to, IDispatcher d, CancellationToken ct) =>
        {
            var result = await d.QueryAsync(new ExportIncomeStatementQuery(branchId, from, to), ct);
            if (result.IsFailure) return result.ToApiResult(ctx);
            var file = result.Value!;
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapGet("/reports/export/period-comparison", async (HttpContext ctx, long? branchId, DateOnly? from, DateOnly? to, DateOnly? priorFrom, DateOnly? priorTo, IDispatcher d, CancellationToken ct) =>
        {
            var result = await d.QueryAsync(new ExportPeriodComparisonQuery(branchId, from, to, priorFrom, priorTo), ct);
            if (result.IsFailure) return result.ToApiResult(ctx);
            var file = result.Value!;
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapGet("/reports/export/financial-position", async (HttpContext ctx, long? branchId, DateOnly? asOf, DateOnly? from, DateOnly? to, IDispatcher d, CancellationToken ct) =>
        {
            var result = await d.QueryAsync(new ExportFinancialPositionQuery(branchId, asOf, from, to), ct);
            if (result.IsFailure) return result.ToApiResult(ctx);
            var file = result.Value!;
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapGet("/reports/export/journal-audit", async (HttpContext ctx, long? branchId, DateOnly? from, DateOnly? to, byte? status, string? search, IDispatcher d, CancellationToken ct) =>
        {
            var result = await d.QueryAsync(new ExportJournalAuditQuery(branchId, from, to, status, search), ct);
            if (result.IsFailure) return result.ToApiResult(ctx);
            var file = result.Value!;
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapGet("/reports/export/expense-register/pdf", async (HttpContext ctx, long? branchId, DateOnly? from, DateOnly? to, byte? status, IDispatcher d, CancellationToken ct) =>
        {
            var result = await d.QueryAsync(new ExportExpenseRegisterQuery(branchId, from, to, status, "pdf"), ct);
            if (result.IsFailure) return result.ToApiResult(ctx);
            var file = result.Value!;
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapGet("/reports/export/expense-register", async (HttpContext ctx, long? branchId, DateOnly? from, DateOnly? to, byte? status, string? format, IDispatcher d, CancellationToken ct) =>
        {
            var exportFormat = ResolveExpenseRegisterExportFormat(ctx, format);
            var result = await d.QueryAsync(new ExportExpenseRegisterQuery(branchId, from, to, status, exportFormat), ct);
            if (result.IsFailure) return result.ToApiResult(ctx);
            var file = result.Value!;
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapGet("/reports/export/trial-balance", async (HttpContext ctx, long? branchId, DateOnly? asOf, IDispatcher d, CancellationToken ct) =>
        {
            var result = await d.QueryAsync(new ExportTrialBalanceQuery(branchId, asOf), ct);
            if (result.IsFailure) return result.ToApiResult(ctx);
            var file = result.Value!;
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapGet("/balances/customers/{id:long}", async (HttpContext ctx, long id, long? branchId, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new GetCustomerGlBalanceQuery(id, branchId), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapGet("/balances/suppliers/{id:long}", async (HttpContext ctx, long id, long? branchId, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new GetSupplierGlBalanceQuery(id, branchId), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapGet("/expenses/categories", async (HttpContext ctx, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new ListExpenseCategoriesQuery(), ct)).ToApiOk(ctx))
            .RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapGet("/expenses", async (HttpContext ctx, int? page, int? pageSize, long? branchId, byte? status, DateOnly? from, DateOnly? to, IDispatcher d, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20 };
            return (await d.QueryAsync(new ListExpensesQuery(req, branchId, status, from, to), ct)).ToApiPaged(ctx);
        }).RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapPost("/expenses", async (HttpContext ctx, [FromBody] CreateExpenseRequest req, long? branchId, ICurrentUser cu, IDispatcher d, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await d.SendAsync(new CreateExpenseCommand(req, branchId, cu.UserId.Value), ct)).ToApiCreated(ctx, "");
        }).RequireAuthorization($"perm:{Permissions.AccountingWrite}");

        g.MapGet("/expenses/{id:long}", async (HttpContext ctx, long id, long? branchId, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new GetExpenseQuery(id, branchId), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapPut("/expenses/{id:long}", async (HttpContext ctx, long id, [FromBody] CreateExpenseRequest req, long? branchId, ICurrentUser cu, IDispatcher d, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await d.SendAsync(new UpdateExpenseCommand(id, req, branchId, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.AccountingWrite}");

        g.MapDelete("/expenses/{id:long}", async (HttpContext ctx, long id, long? branchId, ICurrentUser cu, IDispatcher d, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await d.SendAsync(new DeleteExpenseCommand(id, branchId, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.AccountingWrite}");

        g.MapPost("/expenses/{id:long}/post", async (HttpContext ctx, long id, ICurrentUser cu, IDispatcher d, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await d.SendAsync(new PostExpenseCommand(id, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.AccountingWrite}");

        g.MapPost("/expenses/{id:long}/void", async (HttpContext ctx, long id, long? branchId, ICurrentUser cu, IDispatcher d, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await d.SendAsync(new VoidExpenseCommand(id, branchId, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.AccountingWrite}");

        g.MapGet("/posting-rules", async (HttpContext ctx, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new ListPostingRulesQuery(), ct)).ToApiOk(ctx))
            .RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapPut("/posting-rules/{id:int}", async (HttpContext ctx, int id, [FromBody] UpdatePostingRuleRequest req, IDispatcher d, CancellationToken ct) =>
            (await d.SendAsync(new UpdatePostingRuleCommand(id, req), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.AccountingWrite}");

        g.MapGet("/fiscal-periods", async (HttpContext ctx, long? branchId, IDispatcher d, CancellationToken ct) =>
            (await d.QueryAsync(new ListFiscalPeriodsQuery(branchId), ct)).ToApiOk(ctx))
            .RequireAuthorization($"perm:{Permissions.AccountingRead}");

        g.MapPost("/fiscal-periods", async (HttpContext ctx, [FromBody] CreateFiscalPeriodRequest req, long? branchId, IDispatcher d, CancellationToken ct) =>
            (await d.SendAsync(new CreateFiscalPeriodCommand(req, branchId), ct)).ToApiCreated(ctx, ""))
            .RequireAuthorization($"perm:{Permissions.AccountingWrite}");

        g.MapPost("/fiscal-periods/{id:long}/close", async (HttpContext ctx, long id, IDispatcher d, CancellationToken ct) =>
            (await d.SendAsync(new CloseFiscalPeriodCommand(id), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.AccountingWrite}");

        return g;
    }

    private static string ResolveExpenseRegisterExportFormat(HttpContext ctx, string? format)
    {
        if (!string.IsNullOrWhiteSpace(format))
            return format.Trim();

        var fromQuery = ctx.Request.Query["format"].FirstOrDefault();
        return string.IsNullOrWhiteSpace(fromQuery) ? "xlsx" : fromQuery.Trim();
    }
}
