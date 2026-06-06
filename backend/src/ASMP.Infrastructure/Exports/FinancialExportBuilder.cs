using System.Globalization;
using System.Text;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Modules.Reports.Dtos;
using ClosedXML.Excel;

namespace ASMP.Infrastructure.Exports;

internal sealed partial class FinancialExportBuilder : IFinancialExportBuilder
{
    private static readonly CultureInfo N2 = CultureInfo.InvariantCulture;

    private static string FormatPeriod(DateOnly from, DateOnly to) => $"{from:yyyy-MM-dd} — {to:yyyy-MM-dd}";

    private static void SetMoney(IXLCell cell, decimal value)
    {
        cell.Value = value;
        cell.Style.NumberFormat.Format = "#,##0.00";
    }

    private static string Enc(string? s) =>
        string.IsNullOrEmpty(s) ? "" : System.Net.WebUtility.HtmlEncode(s);

    private static string Td(string? v) => $"<td>{Enc(v ?? "—")}</td>";
    private static string TdNum(decimal v) => $"<td class=\"num\">{v.ToString("N2", N2)}</td>";
}
