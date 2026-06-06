using System.Globalization;
using System.Text;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Common;
using ASMP.Application.Modules.Reports.Dtos;
using ClosedXML.Excel;

namespace ASMP.Infrastructure.Exports;

internal sealed partial class ProductExportBuilder : IProductExportBuilder
{
    private static readonly CultureInfo N2 = CultureInfo.InvariantCulture;

    private static void SetMoney(IXLCell cell, decimal? value)
    {
        cell.Value = value ?? 0;
        cell.Style.NumberFormat.Format = "#,##0.00";
    }

    private static string FormatPeriod(DateOnly from, DateOnly to) => $"{from:yyyy-MM-dd} — {to:yyyy-MM-dd}";

    private static void AppendSummaryCard(StringBuilder sb, string label, decimal value)
    {
        sb.Append("<div class=\"card\"><b>").Append(Enc(label)).Append("</b><span>")
            .Append(value.ToString("N2", N2)).Append("</span></div>");
    }

    private static void AppendSummaryCard(StringBuilder sb, string label, int value)
    {
        sb.Append("<div class=\"card\"><b>").Append(Enc(label)).Append("</b><span>")
            .Append(value.ToString(CultureInfo.InvariantCulture)).Append("</span></div>");
    }


    private static string Td(object? v) => $"<td>{System.Net.WebUtility.HtmlEncode(v?.ToString() ?? "—")}</td>";
    private static string TdNum(decimal v, int decimals = 2) =>
        $"<td class=\"num\">{v.ToString(decimals == 0 ? "0" : "N2", N2)}</td>";
    private static string Enc(string? v) => System.Net.WebUtility.HtmlEncode(v ?? "—");

    private static string DisplayName(ProductReportDto r) => ProductDisplayName.Choose(r.Name, r.NameAr);
}
