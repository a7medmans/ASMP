using System.Text;
using ASMP.Application.Modules.Reports.Dtos;
using ClosedXML.Excel;

namespace ASMP.Infrastructure.Exports;

internal sealed partial class FinancialExportBuilder
{
    public byte[] BuildReportsFinancialWorkbook(FinancialReportWorkbookPackageDto package)
    {
        using var wb = new XLWorkbook();
        BuildFinancialSummarySheet(wb, package);
        BuildFinancialRevenueSheet(wb, package);
        BuildFinancialExpensesSheet(wb, package);
        BuildFinancialReceivablesSheet(wb, package);
        if (package.Bundle.PayablesAvailable)
            BuildFinancialPayablesSheet(wb, package);
        BuildFinancialProfitSheet(wb, package);
        BuildFinancialCashFlowSheet(wb, package);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] BuildReportsFinancialPdfHtml(FinancialReportWorkbookPackageDto package)
    {
        var a = package.Analytics;
        var b = package.Bundle;
        var ctx = package.Context;
        var period = FormatPeriod(a.From, a.To);
        var exportedAt = ctx.ExportedAtLocal.ToString("yyyy-MM-dd HH:mm", N2);

        var sb = new StringBuilder();
        sb.Append("""
            <!DOCTYPE html><html dir="rtl" lang="ar"><head><meta charset="utf-8"/>
            <title>التقرير المالي التفصيلي</title>
            <style>
            body{font-family:Tahoma,sans-serif;padding:24px;color:#111;font-size:12px}
            h1,h2{margin:0 0 10px;font-size:18px}
            h2{font-size:15px;margin-top:24px}
            .meta{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:6px 16px;margin:12px 0}
            .kpi{display:grid;grid-template-columns:repeat(4,1fr);gap:8px;margin:12px 0}
            .card{border:1px solid #ddd;border-radius:8px;padding:10px;background:#fafafa}
            .card b{display:block;font-size:11px;color:#666}.card span{font-size:14px;font-weight:700}
            table{width:100%;border-collapse:collapse;font-size:11px;margin-top:8px}
            th,td{border:1px solid #bbb;padding:5px;text-align:right}
            th{background:#e8eef7}
            .num{direction:ltr;text-align:left}
            .page-break{page-break-before:always}
            </style></head><body>
            """);

        sb.Append($"<h1>{Enc(ctx.ReportTitle)}</h1>");
        sb.Append("<div class=\"meta\">");
        sb.Append($"<div><b>المؤسسة:</b> {Enc(ctx.OrganizationName)}</div>");
        sb.Append($"<div><b>الفترة:</b> {Enc(period)}</div>");
        sb.Append($"<div><b>الفرع:</b> {Enc(b.BranchName)}</div>");
        sb.Append($"<div><b>تاريخ التصدير:</b> {Enc(exportedAt)}</div>");
        sb.Append($"<div><b>التجميع:</b> {Enc(package.TrendGroupByLabel)}</div>");
        sb.Append("</div>");

        sb.Append("<div class=\"kpi\">");
        AppendCard(sb, "الإيرادات", a.SalesRevenue);
        AppendCard(sb, "المصروفات", a.OperatingExpenses);
        AppendCard(sb, "إجمالي الربح", a.GrossProfit);
        AppendCard(sb, "صافي الربح", a.NetProfit);
        sb.Append("</div>");

        AppendPdfTable(sb, "تفصيل الإيرادات حسب طريقة الدفع",
            ["طريقة الدفع", "المبلغ"],
            new (string, decimal)[]
            {
                ("كاش", a.CashRevenue),
                ("شبكة", a.NetworkRevenue),
                ("تحويل", a.TransferRevenue),
                ("آجل", a.CreditRevenue),
                ("تابي/تمارا", a.BnplRevenue),
            },
            r => Td(r.Item1) + TdNum(r.Item2));

        AppendPdfTable(sb, "الإيرادات",
            ["التاريخ", "المرجع", "العميل", "طريقة الدفع", "المبلغ"],
            b.RevenueLines.Take(200),
            r => Td(r.Date.ToString("yyyy-MM-dd")) + Td(r.Reference) + Td(r.CustomerName)
                 + Td(r.PaymentMethodLabel) + TdNum(r.Amount));

        sb.Append("<div class=\"page-break\"></div>");
        AppendPdfTable(sb, "المصروفات",
            ["التاريخ", "رقم المصروف", "الوصف", "الفئة", "المبلغ"],
            b.ExpenseLines.Take(200),
            r => Td(r.Date.ToString("yyyy-MM-dd")) + Td(r.ExpenseNumber) + Td(r.Description)
                 + Td(r.CategoryName) + TdNum(r.Amount));

        AppendPdfTable(sb, "الذمم المدينة (فواتير الفترة)",
            ["العميل", "إجمالي الفواتير", "المسدد", "المتبقي"],
            b.ReceivableRows.Take(100),
            r => Td(r.CustomerName) + TdNum(r.TotalInvoiced) + TdNum(r.Paid) + TdNum(r.Remaining));

        if (b.PayablesAvailable)
        {
            AppendPdfTable(sb, "الذمم الدائنة (فواتير الفترة)",
                ["المورد", "إجمالي المشتريات", "المسدد", "المتبقي"],
                b.PayableRows.Take(100),
                r => Td(r.SupplierName) + TdNum(r.TotalPurchases) + TdNum(r.Paid) + TdNum(r.Remaining));
        }

        AppendPdfTable(sb, "تحليل الربح",
            ["البند", "المبلغ"],
            ProfitRows(a),
            r => Td(r.Label) + TdNum(r.Amount));

        AppendPdfTable(sb, "التدفق النقدي",
            ["التاريخ", "الوصف", "وارد", "صادر", "الرصيد"],
            b.CashFlowLines.Take(200),
            r => Td(r.Date.ToString("yyyy-MM-dd")) + Td(r.Description) + TdNum(r.Inflow)
                 + TdNum(r.Outflow) + TdNum(r.RunningBalance));

        sb.Append("<script>window.print()</script></body></html>");
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static void BuildFinancialSummarySheet(XLWorkbook wb, FinancialReportWorkbookPackageDto package)
    {
        var ws = wb.Worksheets.Add("الملخص المالي");
        ws.RightToLeft = true;
        var a = package.Analytics;
        var b = package.Bundle;
        var ctx = package.Context;

        ws.Cell(1, 1).Value = ctx.ReportTitle;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 16;

        var r = 3;
        WriteMeta(ws, ref r, "المؤسسة", ctx.OrganizationName);
        WriteMeta(ws, ref r, "الفرع", b.BranchName);
        WriteMeta(ws, ref r, "الفترة", FormatPeriod(a.From, a.To));
        WriteMeta(ws, ref r, "تاريخ التصدير", ctx.ExportedAtLocal.ToString("yyyy-MM-dd HH:mm", N2));
        WriteMeta(ws, ref r, "التجميع", package.TrendGroupByLabel);

        r += 2;
        ws.Cell(r, 1).Value = "مؤشرات الفترة";
        ws.Cell(r, 1).Style.Font.Bold = true;
        r++;

        foreach (var (label, value) in SummaryKpis(a))
        {
            ws.Cell(r, 1).Value = label;
            SetMoney(ws.Cell(r, 2), value);
            r++;
        }

        r += 2;
        ws.Cell(r, 1).Value = "تفصيل الإيرادات";
        ws.Cell(r, 1).Style.Font.Bold = true;
        r++;
        WriteMeta(ws, ref r, "كاش", a.CashRevenue.ToString("N2", N2));
        WriteMeta(ws, ref r, "شبكة", a.NetworkRevenue.ToString("N2", N2));
        WriteMeta(ws, ref r, "تحويل", a.TransferRevenue.ToString("N2", N2));
        WriteMeta(ws, ref r, "آجل", a.CreditRevenue.ToString("N2", N2));
        WriteMeta(ws, ref r, "تابي/تمارا", a.BnplRevenue.ToString("N2", N2));

        r += 2;
        ws.Cell(r, 1).Value = "أرصدة GL";
        ws.Cell(r, 1).Style.Font.Bold = true;
        r++;
        WriteMeta(ws, ref r, "ذمم مدينة (1200)", a.AccountsReceivable.ToString("N2", N2));
        WriteMeta(ws, ref r, "ذمم دائنة (2100)", a.AccountsPayable.ToString("N2", N2));
        WriteMeta(ws, ref r, "رصيد نقدي افتتاحي", b.OpeningCashBalance.ToString("N2", N2));

        ws.Columns().AdjustToContents();
    }

    private static void BuildFinancialRevenueSheet(XLWorkbook wb, FinancialReportWorkbookPackageDto package)
    {
        var ws = wb.Worksheets.Add("الإيرادات");
        ws.RightToLeft = true;
        var hr = WriteBanner(ws, package, 5);
        var headers = new[] { "التاريخ", "المرجع", "العميل", "طريقة الدفع", "المبلغ" };
        WriteHeaders(ws, hr, headers);
        var r = hr + 1;
        foreach (var line in package.Bundle.RevenueLines)
        {
            ws.Cell(r, 1).Value = line.Date.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, 2).Value = line.Reference;
            ws.Cell(r, 3).Value = line.CustomerName ?? "—";
            ws.Cell(r, 4).Value = line.PaymentMethodLabel;
            SetMoney(ws.Cell(r, 5), line.Amount);
            BorderRow(ws, r, 5);
            r++;
        }

        if (r == hr + 1)
            MergeEmpty(ws, hr, 5, "لا إيرادات في الفترة");
        FinalizeSheet(ws, hr, 5, r);
    }

    private static void BuildFinancialExpensesSheet(XLWorkbook wb, FinancialReportWorkbookPackageDto package)
    {
        var ws = wb.Worksheets.Add("المصروفات");
        ws.RightToLeft = true;
        var hr = WriteBanner(ws, package, 5);
        WriteHeaders(ws, hr, ["التاريخ", "رقم المصروف", "الوصف", "الفئة", "المبلغ"]);
        var r = hr + 1;
        foreach (var line in package.Bundle.ExpenseLines)
        {
            ws.Cell(r, 1).Value = line.Date.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, 2).Value = line.ExpenseNumber;
            ws.Cell(r, 3).Value = line.Description;
            ws.Cell(r, 4).Value = line.CategoryName;
            SetMoney(ws.Cell(r, 5), line.Amount);
            BorderRow(ws, r, 5);
            r++;
        }

        if (r == hr + 1)
            MergeEmpty(ws, hr, 5, "لا مصروفات في الفترة");
        FinalizeSheet(ws, hr, 5, r);
    }

    private static void BuildFinancialReceivablesSheet(XLWorkbook wb, FinancialReportWorkbookPackageDto package)
    {
        var ws = wb.Worksheets.Add("الذمم المدينة");
        ws.RightToLeft = true;
        var hr = WriteBanner(ws, package, 4);
        WriteHeaders(ws, hr, ["العميل", "إجمالي الفواتير", "المسدد", "المتبقي"]);
        var r = hr + 1;
        foreach (var row in package.Bundle.ReceivableRows)
        {
            ws.Cell(r, 1).Value = row.CustomerName;
            SetMoney(ws.Cell(r, 2), row.TotalInvoiced);
            SetMoney(ws.Cell(r, 3), row.Paid);
            SetMoney(ws.Cell(r, 4), row.Remaining);
            BorderRow(ws, r, 4);
            r++;
        }

        if (r == hr + 1)
            MergeEmpty(ws, hr, 4, "لا فواتير مبيعات في الفترة");
        FinalizeSheet(ws, hr, 4, r);
    }

    private static void BuildFinancialPayablesSheet(XLWorkbook wb, FinancialReportWorkbookPackageDto package)
    {
        var ws = wb.Worksheets.Add("الذمم الدائنة");
        ws.RightToLeft = true;
        var hr = WriteBanner(ws, package, 4);
        WriteHeaders(ws, hr, ["المورد", "إجمالي المشتريات", "المسدد", "المتبقي"]);
        var r = hr + 1;
        foreach (var row in package.Bundle.PayableRows)
        {
            ws.Cell(r, 1).Value = row.SupplierName;
            SetMoney(ws.Cell(r, 2), row.TotalPurchases);
            SetMoney(ws.Cell(r, 3), row.Paid);
            SetMoney(ws.Cell(r, 4), row.Remaining);
            BorderRow(ws, r, 4);
            r++;
        }

        if (r == hr + 1)
            MergeEmpty(ws, hr, 4, "لا فواتير مشتريات في الفترة");
        FinalizeSheet(ws, hr, 4, r);
    }

    private static void BuildFinancialProfitSheet(XLWorkbook wb, FinancialReportWorkbookPackageDto package)
    {
        var ws = wb.Worksheets.Add("تحليل الربح");
        ws.RightToLeft = true;
        var hr = WriteBanner(ws, package, 2);
        WriteHeaders(ws, hr, ["البند", "المبلغ"]);
        var r = hr + 1;
        foreach (var row in ProfitRows(package.Analytics))
        {
            ws.Cell(r, 1).Value = row.Label;
            SetMoney(ws.Cell(r, 2), row.Amount);
            if (row.Label is "إجمالي الربح" or "صافي الربح")
                ws.Row(r).Style.Font.Bold = true;
            BorderRow(ws, r, 2);
            r++;
        }

        FinalizeSheet(ws, hr, 2, r);
    }

    private static void BuildFinancialCashFlowSheet(XLWorkbook wb, FinancialReportWorkbookPackageDto package)
    {
        var ws = wb.Worksheets.Add("التدفق النقدي");
        ws.RightToLeft = true;
        var hr = WriteBanner(ws, package, 5);
        WriteHeaders(ws, hr, ["التاريخ", "الوصف", "وارد", "صادر", "الرصيد"]);
        var r = hr + 1;
        foreach (var line in package.Bundle.CashFlowLines)
        {
            ws.Cell(r, 1).Value = line.Date.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, 2).Value = line.Description;
            SetMoney(ws.Cell(r, 3), line.Inflow);
            SetMoney(ws.Cell(r, 4), line.Outflow);
            SetMoney(ws.Cell(r, 5), line.RunningBalance);
            BorderRow(ws, r, 5);
            r++;
        }

        FinalizeSheet(ws, hr, 5, r);
    }

    private static IEnumerable<(string Label, decimal Amount)> SummaryKpis(FinancialAnalyticsDto a) =>
    [
        ("إيرادات المبيعات", a.SalesRevenue),
        ("مرتجعات المبيعات", a.SalesReturns),
        ("تكلفة المبيعات", a.CostOfGoodsSold),
        ("إجمالي الربح", a.GrossProfit),
        ("مشتريات", a.PurchaseSpend),
        ("مصروفات تشغيلية", a.OperatingExpenses),
        ("صافي الربح", a.NetProfit),
    ];

    private static IEnumerable<(string Label, decimal Amount)> ProfitRows(FinancialAnalyticsDto a) =>
    [
        ("إيرادات المبيعات", a.SalesRevenue),
        ("(-) مرتجعات المبيعات", -a.SalesReturns),
        ("(-) تكلفة المبيعات", -a.CostOfGoodsSold),
        ("= إجمالي الربح", a.GrossProfit),
        ("(-) مصروفات تشغيلية", -a.OperatingExpenses),
        ("= صافي الربح", a.NetProfit),
    ];

    private static int WriteBanner(IXLWorksheet ws, FinancialReportWorkbookPackageDto package, int colCount)
    {
        var period = FormatPeriod(package.Analytics.From, package.Analytics.To);
        ws.Cell(1, 1).Value = package.Context.ReportTitle;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Range(1, 1, 1, Math.Min(colCount, 4)).Merge();
        ws.Cell(2, 1).Value = $"{period} · {package.Bundle.BranchName}";
        return 4;
    }

    private static void WriteMeta(IXLWorksheet ws, ref int row, string label, string value)
    {
        ws.Cell(row, 1).Value = label;
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 2).Value = value;
        row++;
    }

    private static void WriteHeaders(IXLWorksheet ws, int row, string[] headers)
    {
        for (var i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(row, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#E8EEF7");
        }
    }

    private static void BorderRow(IXLWorksheet ws, int row, int cols) =>
        ws.Range(row, 1, row, cols).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

    private static void MergeEmpty(IXLWorksheet ws, int hr, int cols, string msg)
    {
        ws.Cell(hr + 1, 1).Value = msg;
        ws.Range(hr + 1, 1, hr + 1, cols).Merge();
    }

    private static void FinalizeSheet(IXLWorksheet ws, int hr, int cols, int lastRow)
    {
        if (lastRow > hr + 1)
            ws.Range(hr, 1, lastRow - 1, cols).SetAutoFilter();
        ws.Columns(1, cols).AdjustToContents();
        ws.SheetView.FreezeRows(hr);
    }

    private static void AppendCard(StringBuilder sb, string label, decimal value) =>
        sb.Append("<div class=\"card\"><b>").Append(Enc(label)).Append("</b><span>")
            .Append(value.ToString("N2", N2)).Append("</span></div>");

    private static void AppendPdfTable<T>(
        StringBuilder sb,
        string title,
        string[] headers,
        IEnumerable<T> rows,
        Func<T, string> rowHtml)
    {
        sb.Append("<h2>").Append(Enc(title)).Append("</h2><table><thead><tr>");
        foreach (var h in headers)
            sb.Append("<th>").Append(Enc(h)).Append("</th>");
        sb.Append("</tr></thead><tbody>");
        foreach (var row in rows)
            sb.Append("<tr>").Append(rowHtml(row)).Append("</tr>");
        sb.Append("</tbody></table>");
    }
}
