using System.Globalization;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Modules.Accounting.Dtos;
using ClosedXML.Excel;

namespace ASMP.Infrastructure.Exports;

internal sealed partial class AccountingExportBuilder : IAccountingExportBuilder
{
    private static readonly CultureInfo N2 = CultureInfo.InvariantCulture;

    private static string FormatPeriod(DateOnly from, DateOnly to) => $"{from:yyyy-MM-dd} — {to:yyyy-MM-dd}";

    private static void SetMoney(IXLCell cell, decimal value)
    {
        cell.Value = value;
        cell.Style.NumberFormat.Format = "#,##0.00";
    }
}
