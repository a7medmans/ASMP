using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Auth;
using ASMP.Application.Common;
using ASMP.Application.Modules.Sales.Dtos;
using ASMP.Domain.Common;

namespace ASMP.Application.Modules.Sales.Queries;

public sealed record ExportSalesInvoicesQuery(
    PagedRequest Request,
    long? BranchId,
    DateOnly? DateFrom,
    DateOnly? DateTo,
    byte? Status,
    byte? InvoiceType,
    byte? PaymentStatus,
    long? CustomerId,
    long? VehicleId,
    bool OutstandingOnly,
    bool OverdueOnly,
    bool DueTodayOnly,
    byte? PaymentMethodId,
    string Format) : IQuery<Result<SalesExportFileDto>>;

internal sealed class ExportSalesInvoicesQueryHandler(
    IDispatcher dispatcher,
    IPosDataAccess posData,
    ISalesExportDataAccess exportData,
    ISalesExportBuilder exportBuilder,
    ICurrentUser user)
    : IQueryHandler<ExportSalesInvoicesQuery, Result<SalesExportFileDto>>
{
    public async Task<Result<SalesExportFileDto>> HandleAsync(ExportSalesInvoicesQuery query, CancellationToken ct)
    {
        var branch = BranchResolver.Resolve(user, query.BranchId);
        if (branch.IsFailure) return branch.Error;

        var listReq = new PagedRequest
        {
            Page = 1,
            PageSize = 5000,
            Search = query.Request.Search,
        };

        var list = await dispatcher.QueryAsync(
            new ListSalesInvoicesQuery(
                listReq,
                query.BranchId,
                query.DateFrom,
                query.DateTo,
                query.Status,
                query.InvoiceType,
                query.PaymentStatus,
                query.CustomerId,
                query.VehicleId,
                query.OutstandingOnly,
                query.OverdueOnly,
                query.DueTodayOnly,
                query.PaymentMethodId),
            ct);

        var branchName = await posData.GetBranchDisplayNameAsync(branch.Value, ct);
        var bundle = await exportData.LoadFromInvoiceListAsync(
            list.Items, list.TotalItems, branchName, query.DateFrom, query.DateTo, ct);

        var stamp = DateTime.UtcNow.ToString("yyyyMMdd");
        if (query.Format == "pdf")
        {
            return new SalesExportFileDto(
                exportBuilder.BuildPdfHtml(bundle),
                "text/html; charset=utf-8",
                $"sales-invoices-{stamp}.html");
        }

        return new SalesExportFileDto(
            exportBuilder.BuildExcel(bundle),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"sales-invoices-{stamp}.xlsx");
    }
}
