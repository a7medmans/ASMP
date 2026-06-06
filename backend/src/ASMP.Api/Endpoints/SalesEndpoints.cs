using ASMP.Api.Extensions;
using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Sales.Commands;
using ASMP.Application.Modules.Sales.Dtos;
using ASMP.Application.Modules.Sales.Queries;
using Microsoft.AspNetCore.Mvc;

namespace ASMP.Api.Endpoints;

internal static class SalesEndpoints
{
    public static RouteGroupBuilder MapSalesEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/sales").WithTags("Sales").RequireAuthorization();

        g.MapGet("/invoices", async (
                HttpContext ctx, int? page, int? pageSize, string? search, long? branchId,
                DateOnly? dateFrom, DateOnly? dateTo, byte? status, byte? invoiceType,
                byte? paymentStatus, long? customerId, long? vehicleId,
                bool? outstandingOnly, bool? overdueOnly, bool? dueTodayOnly, byte? paymentMethodId,
                IDispatcher dispatcher, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20, Search = search };
            var result = await dispatcher.QueryAsync(
                BuildInvoiceListQuery(req, branchId, dateFrom, dateTo, status, invoiceType, paymentStatus,
                    customerId, vehicleId, outstandingOnly, overdueOnly, dueTodayOnly, paymentMethodId), ct);
            return result.ToApiPaged(ctx);
        }).RequireAuthorization($"perm:{Permissions.SalesRead}");

        g.MapGet("/invoices/export", async (
                HttpContext ctx, string? search, long? branchId,
                DateOnly? dateFrom, DateOnly? dateTo, byte? status, byte? invoiceType,
                byte? paymentStatus, long? customerId, long? vehicleId,
                bool? outstandingOnly, bool? overdueOnly, bool? dueTodayOnly, byte? paymentMethodId, string? format,
                IDispatcher dispatcher, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = 1, PageSize = 5000, Search = search };
            var result = await dispatcher.QueryAsync(
                new ExportSalesInvoicesQuery(
                    req, branchId, dateFrom, dateTo, status, invoiceType, paymentStatus,
                    customerId, vehicleId, outstandingOnly == true, overdueOnly == true, dueTodayOnly == true,
                    paymentMethodId, format ?? "xlsx"),
                ct);
            if (result.IsFailure) return result.ToApiResult(ctx);
            return Results.File(result.Value!.Content, result.Value.ContentType, result.Value.FileName);
        }).RequireAuthorization($"perm:{Permissions.SalesRead}");

        g.MapGet("/invoices/{id:long}", async (HttpContext ctx, long id, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetSalesInvoiceQuery(id), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.SalesRead}");

        g.MapGet("/invoices/{id:long}/print", async (HttpContext ctx, long id, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetPosReceiptQuery(id), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.SalesRead}");

        g.MapGet("/invoices/{id:long}/audit", async (HttpContext ctx, long id, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var items = await dispatcher.QueryAsync(new ListInvoiceAuditQuery(id), ct);
            return items.ToApiOk(ctx);
        }).RequireAuthorization($"perm:{Permissions.SalesRead}");

        g.MapPost("/invoices/{id:long}/payments", async (
                HttpContext ctx, long id, [FromBody] RecordInvoicePaymentRequest req,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            var result = await dispatcher.SendAsync(new RecordInvoicePaymentCommand(id, req, cu.UserId.Value), ct);
            return result.ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.SalesWrite}");

        g.MapPost("/invoices/{id:long}/void", async (
                HttpContext ctx, long id, [FromBody] VoidInvoiceRequest? req,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            return (await dispatcher.SendAsync(
                new VoidSalesInvoiceCommand(id, req?.Reason, cu.UserId.Value), ct)).ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.SalesWrite}");

        g.MapGet("/payments", async (
                HttpContext ctx, int? page, int? pageSize, string? search, long? branchId,
                long? customerId, DateOnly? dateFrom, DateOnly? dateTo, byte? paymentMethodId,
                IDispatcher dispatcher, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20, Search = search };
            var result = await dispatcher.QueryAsync(
                new ListSalesPaymentsQuery(req, branchId, customerId, dateFrom, dateTo, paymentMethodId), ct);
            return result.ToApiPaged(ctx);
        }).RequireAuthorization($"perm:{Permissions.SalesRead}");

        g.MapGet("/payments/export", async (
                HttpContext ctx, string? search, long? branchId, long? customerId,
                DateOnly? dateFrom, DateOnly? dateTo, byte? paymentMethodId, string? format,
                IDispatcher dispatcher, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = 1, PageSize = 5000, Search = search };
            var result = await dispatcher.QueryAsync(
                new ListSalesPaymentsQuery(req, branchId, customerId, dateFrom, dateTo, paymentMethodId), ct);
            if (format == "pdf")
            {
                var html = BuildPaymentsHtml(result.Items, dateFrom, dateTo, result.TotalItems);
                return Results.File(
                    System.Text.Encoding.UTF8.GetBytes(html),
                    "text/html; charset=utf-8",
                    $"sales-payments-{DateTime.UtcNow:yyyyMMdd}.html");
            }
            return Results.File(
                BuildPaymentsCsv(result.Items),
                "text/csv; charset=utf-8",
                $"sales-payments-{DateTime.UtcNow:yyyyMMdd}.csv");
        }).RequireAuthorization($"perm:{Permissions.SalesRead}");

        g.MapPost("/returns", async (
                HttpContext ctx, [FromBody] CreateSalesReturnRequest req,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            var result = await dispatcher.SendAsync(new CreateSalesReturnCommand(req, cu.UserId.Value), ct);
            return result.ToApiCreated(ctx, $"/api/v1/sales/returns/{result.Value!.ReturnId}");
        }).RequireAuthorization($"perm:{Permissions.SalesWrite}");

        g.MapGet("/returns", async (
                HttpContext ctx, int? page, int? pageSize, string? search, long? branchId,
                DateOnly? dateFrom, DateOnly? dateTo,
                IDispatcher dispatcher, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20, Search = search };
            var result = await dispatcher.QueryAsync(
                new ListSalesReturnsQuery(req, branchId, dateFrom, dateTo), ct);
            return result.ToApiPaged(ctx);
        }).RequireAuthorization($"perm:{Permissions.SalesRead}");

        g.MapGet("/returns/{id:long}", async (HttpContext ctx, long id, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetSalesReturnQuery(id), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.SalesRead}");

        g.MapGet("/reports/daily", async (
                HttpContext ctx, long? branchId, DateOnly? from, DateOnly? to,
                IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetDailySalesReportQuery(branchId, from, to), ct)).ToApiResult(ctx))
            .RequireAuthorization($"perm:{Permissions.SalesRead}");

        g.MapGet("/reports/aging", async (HttpContext ctx, long? branchId, IDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.QueryAsync(new GetReceivablesAgingQuery(branchId), ct)).ToApiOk(ctx))
            .RequireAuthorization($"perm:{Permissions.SalesRead}");

        g.MapGet("/bnpl-settlements", async (
                HttpContext ctx, int? page, int? pageSize, string? search, long? branchId,
                byte? status, byte? paymentMethodId, DateOnly? dateFrom, DateOnly? dateTo,
                IDispatcher dispatcher, CancellationToken ct) =>
        {
            var req = new PagedRequest { Page = page ?? 1, PageSize = pageSize ?? 20, Search = search };
            var result = await dispatcher.QueryAsync(
                new ListBnplSettlementsQuery(req, branchId, status, paymentMethodId, dateFrom, dateTo), ct);
            return result.ToApiPaged(ctx);
        }).RequireAuthorization($"perm:{Permissions.SalesRead}");

        g.MapPost("/bnpl-settlements/{id:long}/settle", async (
                HttpContext ctx, long id, [FromBody] SettleBnplSettlementRequest? req,
                ICurrentUser cu, IDispatcher dispatcher, CancellationToken ct) =>
        {
            if (!cu.UserId.HasValue) return Results.Unauthorized();
            var result = await dispatcher.SendAsync(
                new SettleBnplSettlementCommand(id, req ?? new SettleBnplSettlementRequest(null, null), cu.UserId.Value), ct);
            return result.ToApiResult(ctx);
        }).RequireAuthorization($"perm:{Permissions.SalesWrite}");

        return g;
    }

    private static ListSalesInvoicesQuery BuildInvoiceListQuery(
        PagedRequest req,
        long? branchId,
        DateOnly? dateFrom,
        DateOnly? dateTo,
        byte? status,
        byte? invoiceType,
        byte? paymentStatus,
        long? customerId,
        long? vehicleId,
        bool? outstandingOnly,
        bool? overdueOnly,
        bool? dueTodayOnly,
        byte? paymentMethodId) =>
        new(req, branchId, dateFrom, dateTo, status, invoiceType, paymentStatus, customerId, vehicleId,
            outstandingOnly == true, overdueOnly == true, dueTodayOnly == true, paymentMethodId);

    private static byte[] BuildPaymentsCsv(IReadOnlyList<SalesPaymentListItemDto> items)
    {
        static string Esc(string? v) => v == null ? "" : $"\"{v.Replace("\"", "\"\"")}\"";
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("\uFEFFرقم الدفع,التاريخ,العميل,الفاتورة,المبلغ,الطريقة,مرجع");
        foreach (var p in items)
        {
            sb.Append(Esc(p.PaymentNumber)).Append(',')
                .Append(p.PaymentDate).Append(',')
                .Append(Esc(p.CustomerName)).Append(',')
                .Append(Esc(p.InvoiceNumber)).Append(',')
                .Append(p.Amount.ToString("F2")).Append(',')
                .Append(Esc(p.MethodName)).Append(',')
                .Append(Esc(p.ReferenceNumber))
                .AppendLine();
        }
        return System.Text.Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static string BuildPaymentsHtml(
        IReadOnlyList<SalesPaymentListItemDto> items, DateOnly? from, DateOnly? to, long totalItems)
    {
        var period = from.HasValue || to.HasValue
            ? $"{from?.ToString("yyyy-MM-dd") ?? "…"} — {to?.ToString("yyyy-MM-dd") ?? "…"}"
            : "كل الفترات";
        var rows = string.Join("", items.Select(p =>
            $"<tr><td>{p.PaymentNumber}</td><td>{p.PaymentDate}</td><td>{p.CustomerName ?? "—"}</td>" +
            $"<td>{p.InvoiceNumber ?? "—"}</td><td>{p.Amount:N2}</td><td>{p.MethodName}</td>" +
            $"<td>{p.ReferenceNumber ?? "—"}</td></tr>"));
        var truncated = totalItems > items.Count
            ? $"<p>عرض {items.Count} من {totalItems} دفعة (الحد الأقصى 5000)</p>"
            : "";
        return "<!DOCTYPE html><html dir=\"rtl\" lang=\"ar\"><head><meta charset=\"utf-8\"/><title>مدفوعات المبيعات</title>" +
               "<style>body{font-family:Tahoma,sans-serif;padding:24px}table{width:100%;border-collapse:collapse;font-size:13px}" +
               "th,td{border:1px solid #ccc;padding:6px;text-align:right}th{background:#f5f5f5}</style></head><body>" +
               $"<h1>مدفوعات المبيعات</h1><p>الفترة: {period}</p>{truncated}" +
               "<table><tr><th>رقم الدفع</th><th>التاريخ</th><th>العميل</th><th>الفاتورة</th><th>المبلغ</th><th>الطريقة</th><th>مرجع</th></tr>" +
               rows + "</table><script>window.print()</script></body></html>";
    }

    private static string InvoiceTypeLabel(byte t) => t switch
    {
        2 => "نقطة بيع",
        3 => "أمر خدمة",
        _ => "قياسية",
    };

    private static string InvoiceStatusLabel(byte s) => s switch
    {
        1 => "مسودة",
        2 => "مُرحّلة",
        3 => "مدفوعة جزئياً",
        4 => "مدفوعة",
        5 => "ملغاة",
        6 => "مُرجعة",
        _ => s.ToString(),
    };

    private static string PaymentStatusLabel(byte s) => s switch
    {
        1 => "غير مدفوعة",
        2 => "جزئي",
        3 => "مدفوعة",
        _ => s.ToString(),
    };
}

public sealed record VoidInvoiceRequest(string? Reason);
