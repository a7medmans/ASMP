using System.Globalization;
using System.Text;
using ASMP.Application.Modules.Reports.Dtos;
using ClosedXML.Excel;

namespace ASMP.Infrastructure.Exports;

internal sealed partial class InventoryExportBuilder
{
    public byte[] BuildReportsInventoryWorkbook(InventoryReportWorkbookPackageDto package)
    {
        using var wb = new XLWorkbook();
        var chartSpecs = new List<ReportSheetChartSpec>();
        BuildInventoryCoverSheet(wb, package);
        BuildInventoryStockSheet(wb, package);
        BuildInventoryAlertsSheet(wb, package);
        BuildInventoryValuationSheet(wb, package);
        BuildInventoryCategoryValuationSheet(wb, package);
        BuildInventoryMovementSummarySheet(wb, package);
        var trendChart = BuildInventoryTrendSheet(wb, package);
        if (trendChart != null) chartSpecs.Add(trendChart);
        BuildInventoryLedgerSheet(wb, package);
        var topChart = BuildInventoryTopValueSheet(wb, package);
        if (topChart != null) chartSpecs.Add(topChart);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return SalesReportWorkbookChartInjector.Inject(ms.ToArray(), chartSpecs);
    }

    public byte[] BuildReportsInventoryPdfHtml(InventoryReportWorkbookPackageDto package)
    {
        var a = package.Analytics;
        var ctx = package.Context;
        var period = FormatPeriod(a.MovementPeriodFrom, a.MovementPeriodTo);
        var exportedAt = ctx.ExportedAtLocal.ToString("yyyy-MM-dd HH:mm", N2);

        var sb = new StringBuilder();
        sb.Append("""
            <!DOCTYPE html><html dir="rtl" lang="ar"><head><meta charset="utf-8"/>
            <title>تقرير المخزون التفصيلي</title>
            <style>
            body{font-family:Tahoma,sans-serif;padding:24px;color:#111;font-size:12px}
            h1,h2{margin:0 0 10px}
            .meta{display:grid;grid-template-columns:repeat(2,1fr);gap:6px;margin:12px 0}
            .kpi{display:grid;grid-template-columns:repeat(4,1fr);gap:8px;margin:12px 0}
            .card{border:1px solid #ddd;border-radius:8px;padding:10px;background:#fafafa}
            .card b{display:block;font-size:11px;color:#666}.card span{font-size:14px;font-weight:700}
            table{width:100%;border-collapse:collapse;font-size:11px;margin-top:8px}
            th,td{border:1px solid #bbb;padding:5px;text-align:right}
            th{background:#e8eef7}
            .num{direction:ltr;text-align:left}
            .note{color:#666;font-size:11px}
            .page-break{page-break-before:always}
            </style></head><body>
            """);

        sb.Append($"<h1>{Enc(ctx.ReportTitle)}</h1>");
        sb.Append("<div class=\"meta\">");
        sb.Append($"<div><b>المؤسسة:</b> {Enc(ctx.OrganizationName)}</div>");
        sb.Append($"<div><b>فترة الحركة:</b> {Enc(period)}</div>");
        sb.Append($"<div><b>الفرع:</b> {Enc(package.LedgerBundle.BranchName)}</div>");
        sb.Append($"<div><b>تاريخ التصدير:</b> {Enc(exportedAt)}</div>");
        sb.Append($"<div><b>التجميع:</b> {Enc(package.TrendGroupByLabel)}</div>");
        if (!string.IsNullOrWhiteSpace(package.ActiveFilterNote))
            sb.Append($"<div><b>ملاحظة:</b> {Enc(package.ActiveFilterNote)}</div>");
        sb.Append("</div><p class=\"note\">المخزون الحالي والتقييم يعكسان الرصيد الآن. حركة المخزون والاتجاه للفترة المحددة فقط.</p>");

        sb.Append("<div class=\"kpi\">");
        AppendSummaryCard(sb, "قيمة المخزون", a.TotalValue);
        AppendSummaryCard(sb, "عدد الأصناف", a.ProductCount);
        AppendSummaryCard(sb, "منخفض المخزون", a.LowStockCount);
        AppendSummaryCard(sb, "نفد المخزون", a.OutOfStockCount);
        sb.Append("</div>");

        AppendPdfTable(sb, "المخزون الحالي — ملخص", a.StockRows.Take(100),
            ["الصنف", "الفئة", "الكمية", "التكلفة", "القيمة", "الحالة"],
            r => Td(r.ProductName) + Td(r.CategoryName) + TdNum(r.QuantityOnHand, 2) + TdNum(r.WeightedAvgCost) + TdNum(r.StockValue) + Td(r.StatusLabel));

        sb.Append("<div class=\"page-break\"></div>");
        AppendPdfTable(sb, "تنبيهات المخزون", a.LowStockRows,
            ["الصنف", "الكمية", "الحد الأدنى", "النقص", "الحالة"],
            r => Td(r.ProductName) + TdNum(r.QuantityOnHand, 2) + TdNum(r.MinStockLevel, 2) + TdNum(r.ShortageQuantity, 2) + Td(r.StatusLabel));

        AppendPdfTable(sb, "ملخص الحركة", a.Movements,
            ["نوع الحركة", "عدد القيود", "صافي الكمية"],
            m => Td(m.TransactionTypeLabel) + Td(m.Count) + TdNum(m.QuantityDelta, 2));

        sb.Append("<script>window.print()</script></body></html>");
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static void AppendPdfTable<T>(
        StringBuilder sb, string title, IEnumerable<T> rows, string[] headers, Func<T, string> rowHtml)
    {
        sb.Append("<h2>").Append(Enc(title)).Append("</h2><table><thead><tr>");
        foreach (var h in headers)
            sb.Append("<th>").Append(Enc(h)).Append("</th>");
        sb.Append("</tr></thead><tbody>");
        foreach (var r in rows)
            sb.Append("<tr>").Append(rowHtml(r)).Append("</tr>");
        sb.Append("</tbody></table>");
    }

    private static void BuildInventoryCoverSheet(XLWorkbook wb, InventoryReportWorkbookPackageDto package)
    {
        var ws = wb.Worksheets.Add("ملخص المخزون");
        ws.RightToLeft = true;
        var a = package.Analytics;
        var ctx = package.Context;
        ws.Cell(1, 1).Value = ctx.ReportTitle;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 16;

        var r = 3;
        WriteMeta(ws, ref r, "المؤسسة", ctx.OrganizationName);
        WriteMeta(ws, ref r, "الفرع", package.LedgerBundle.BranchName);
        WriteMeta(ws, ref r, "فترة الحركة", FormatPeriod(a.MovementPeriodFrom, a.MovementPeriodTo));
        WriteMeta(ws, ref r, "تاريخ التصدير", ctx.ExportedAtLocal.ToString("yyyy-MM-dd HH:mm", N2));
        WriteMeta(ws, ref r, "التجميع", package.TrendGroupByLabel);
        if (!string.IsNullOrWhiteSpace(package.ActiveFilterNote))
            WriteMeta(ws, ref r, "ملاحظة", package.ActiveFilterNote);

        r += 2;
        ws.Cell(r, 1).Value = "مؤشرات المخزون الحالي";
        ws.Cell(r, 1).Style.Font.Bold = true;
        r++;

        foreach (var (label, value, isCount) in new (string, decimal, bool)[]
        {
            ("عدد الأصناف", a.ProductCount, true),
            ("إجمالي الكمية", a.TotalQuantity, false),
            ("قيمة المخزون", a.TotalValue, false),
            ("منخفض المخزون", a.LowStockCount, true),
            ("نفد المخزون", a.OutOfStockCount, true),
            ("قيود الحركة (الفترة)", a.PeriodMovementCount, true),
            ("صافي الحركة", a.PeriodNetQuantity, false),
            ("وارد الفترة", a.PeriodInboundQuantity, false),
            ("صادر الفترة", a.PeriodOutboundQuantity, false),
        })
        {
            ws.Cell(r, 1).Value = label;
            ws.Cell(r, 2).Value = value;
            ws.Cell(r, 2).Style.NumberFormat.Format = isCount ? "0" : "#,##0.00";
            r++;
        }

        ws.Columns().AdjustToContents();
    }

    private static void BuildInventoryStockSheet(XLWorkbook wb, InventoryReportWorkbookPackageDto package)
    {
        const int cols = 9;
        var ws = wb.Worksheets.Add("المخزون الحالي");
        ws.RightToLeft = true;
        var hr = WriteBanner(ws, package, cols);
        WriteHeaders(ws, hr, ["رمز الصنف", "الصنف", "الفئة", "الوحدة", "الكمية", "متوسط التكلفة", "قيمة المخزون", "الحد الأدنى", "الحالة"]);

        var r = hr + 1;
        foreach (var row in package.Analytics.StockRows)
        {
            var c = 1;
            ws.Cell(r, c++).Value = row.Sku;
            ws.Cell(r, c++).Value = row.ProductName;
            ws.Cell(r, c++).Value = row.CategoryName ?? "غير مصنف";
            ws.Cell(r, c++).Value = row.UnitOfMeasure;
            ws.Cell(r, c++).Value = row.QuantityOnHand;
            SetMoney(ws.Cell(r, c++), row.WeightedAvgCost);
            SetMoney(ws.Cell(r, c++), row.StockValue);
            ws.Cell(r, c++).Value = row.MinStockLevel;
            ws.Cell(r, c++).Value = row.StatusLabel;
            BorderRow(ws, r, cols);
            r++;
        }

        FinalizeSheet(ws, hr, cols, r);
    }

    private static void BuildInventoryAlertsSheet(XLWorkbook wb, InventoryReportWorkbookPackageDto package)
    {
        const int cols = 8;
        var ws = wb.Worksheets.Add("تنبيهات المخزون");
        ws.RightToLeft = true;
        var hr = WriteBanner(ws, package, cols);
        WriteHeaders(ws, hr, ["رمز الصنف", "الصنف", "الفئة", "الكمية", "الحد الأدنى", "النقص", "قيمة المخزون", "الحالة"]);

        var r = hr + 1;
        foreach (var row in package.Analytics.LowStockRows)
        {
            ws.Cell(r, 1).Value = row.Sku;
            ws.Cell(r, 2).Value = row.ProductName;
            ws.Cell(r, 3).Value = row.CategoryName ?? "غير مصنف";
            ws.Cell(r, 4).Value = row.QuantityOnHand;
            ws.Cell(r, 5).Value = row.MinStockLevel;
            ws.Cell(r, 6).Value = row.ShortageQuantity;
            SetMoney(ws.Cell(r, 7), row.StockValue);
            ws.Cell(r, 8).Value = row.StatusLabel;
            BorderRow(ws, r, cols);
            r++;
        }

        if (package.Analytics.LowStockRows.Count == 0)
            MergeEmpty(ws, hr, cols, "لا توجد تنبيهات مخزون");
        FinalizeSheet(ws, hr, cols, r);
    }

    private static void BuildInventoryValuationSheet(XLWorkbook wb, InventoryReportWorkbookPackageDto package)
    {
        const int cols = 7;
        var ws = wb.Worksheets.Add("تقييم المخزون");
        ws.RightToLeft = true;
        var hr = WriteBanner(ws, package, cols);
        WriteHeaders(ws, hr, ["رمز الصنف", "الصنف", "الفئة", "الكمية", "متوسط التكلفة", "قيمة المخزون", "الحالة"]);

        var r = hr + 1;
        foreach (var row in package.Analytics.StockRows.OrderByDescending(x => x.StockValue))
        {
            ws.Cell(r, 1).Value = row.Sku;
            ws.Cell(r, 2).Value = row.ProductName;
            ws.Cell(r, 3).Value = row.CategoryName ?? "غير مصنف";
            ws.Cell(r, 4).Value = row.QuantityOnHand;
            SetMoney(ws.Cell(r, 5), row.WeightedAvgCost);
            SetMoney(ws.Cell(r, 6), row.StockValue);
            ws.Cell(r, 7).Value = row.StatusLabel;
            BorderRow(ws, r, cols);
            r++;
        }

        r++;
        ws.Cell(r, 1).Value = "الإجمالي";
        SetMoney(ws.Cell(r, 6), package.Analytics.TotalValue);
        ws.Range(r, 1, r, cols).Style.Font.Bold = true;
        FinalizeSheet(ws, hr, cols, r);
    }

    private static void BuildInventoryCategoryValuationSheet(XLWorkbook wb, InventoryReportWorkbookPackageDto package)
    {
        const int cols = 5;
        var ws = wb.Worksheets.Add("حسب الفئة");
        ws.RightToLeft = true;
        var hr = WriteBanner(ws, package, cols);
        WriteHeaders(ws, hr, ["الفئة", "عدد الأصناف", "الكمية", "قيمة المخزون", "نسبة تقريبية %"]);

        var total = package.Analytics.TotalValue;
        var r = hr + 1;
        foreach (var c in package.Analytics.ValuationByCategory)
        {
            ws.Cell(r, 1).Value = c.CategoryName;
            ws.Cell(r, 2).Value = c.ProductCount;
            ws.Cell(r, 3).Value = c.TotalQuantity;
            SetMoney(ws.Cell(r, 4), c.TotalValue);
            ws.Cell(r, 5).Value = total > 0 ? Math.Round(c.TotalValue / total * 100, 1) : 0;
            BorderRow(ws, r, cols);
            r++;
        }

        FinalizeSheet(ws, hr, cols, r);
    }

    private static void BuildInventoryMovementSummarySheet(XLWorkbook wb, InventoryReportWorkbookPackageDto package)
    {
        const int cols = 3;
        var ws = wb.Worksheets.Add("ملخص الحركة");
        ws.RightToLeft = true;
        var hr = WriteBanner(ws, package, cols);
        WriteHeaders(ws, hr, ["نوع الحركة", "عدد القيود", "صافي الكمية"]);

        var r = hr + 1;
        foreach (var m in package.Analytics.Movements)
        {
            ws.Cell(r, 1).Value = m.TransactionTypeLabel;
            ws.Cell(r, 2).Value = m.Count;
            ws.Cell(r, 3).Value = m.QuantityDelta;
            BorderRow(ws, r, cols);
            r++;
        }

        FinalizeSheet(ws, hr, cols, r);
    }

    private static ReportSheetChartSpec? BuildInventoryTrendSheet(XLWorkbook wb, InventoryReportWorkbookPackageDto package)
    {
        const int cols = 5;
        var ws = wb.Worksheets.Add("اتجاه الحركة");
        ws.RightToLeft = true;
        var hr = WriteBanner(ws, package, cols);
        WriteHeaders(ws, hr, ["التاريخ", "صافي الكمية", "وارد", "صادر", "عدد القيود"]);

        var r = hr + 1;
        var first = r;
        foreach (var t in package.Analytics.MovementTrend)
        {
            ws.Cell(r, 1).Value = t.Date.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, 2).Value = t.NetQuantity;
            ws.Cell(r, 3).Value = t.Inbound;
            ws.Cell(r, 4).Value = t.Outbound;
            ws.Cell(r, 5).Value = t.MovementCount;
            BorderRow(ws, r, cols);
            r++;
        }

        ReportSheetChartSpec? chart = null;
        if (package.Analytics.MovementTrend.Count > 0)
        {
            ws.Range(hr, 1, r - 1, cols).SetAutoFilter();
            chart = new ReportSheetChartSpec(ws.Name, ReportChartKind.Line, first, r - 1, 1, 2, "اتجاه صافي حركة المخزون");
        }
        else
            MergeEmpty(ws, hr, cols, "لا توجد حركة للفترة");

        FinalizeSheet(ws, hr, cols, r);
        return chart;
    }

    private static void BuildInventoryLedgerSheet(XLWorkbook wb, InventoryReportWorkbookPackageDto package)
    {
        const int cols = 11;
        var ws = wb.Worksheets.Add("تفاصيل القيود");
        ws.RightToLeft = true;
        var hr = WriteBanner(ws, package, cols);
        WriteHeaders(ws, hr,
        [
            "التاريخ", "الوقت", "نوع الحركة", "الصنف", "الفئة", "المرجع",
            "كمية الحركة", "تكلفة الوحدة", "إجمالي التكلفة", "الرصيد بعد", "ملاحظات",
        ]);

        var r = hr + 1;
        foreach (var line in package.LedgerBundle.LedgerLines)
        {
            ws.Cell(r, 1).Value = line.Date.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, 2).Value = line.Time;
            ws.Cell(r, 3).Value = line.TransactionTypeLabel;
            ws.Cell(r, 4).Value = line.ProductName;
            ws.Cell(r, 5).Value = line.CategoryName ?? "غير مصنف";
            ws.Cell(r, 6).Value = line.ReferenceLabel;
            ws.Cell(r, 7).Value = line.QuantityDelta;
            SetMoney(ws.Cell(r, 8), line.UnitCost);
            SetMoney(ws.Cell(r, 9), line.TotalCost);
            ws.Cell(r, 10).Value = line.QuantityAfter;
            ws.Cell(r, 11).Value = line.Notes ?? "";
            BorderRow(ws, r, cols);
            r++;
        }

        if (package.LedgerBundle.TotalLedgerMatched > package.LedgerBundle.ExportedLedgerCount)
        {
            r++;
            ws.Cell(r, 1).Value =
                $"معروض {package.LedgerBundle.ExportedLedgerCount} قيد من {package.LedgerBundle.TotalLedgerMatched} (حد أقصى 5000).";
        }

        FinalizeSheet(ws, hr, cols, r);
    }

    private static ReportSheetChartSpec? BuildInventoryTopValueSheet(XLWorkbook wb, InventoryReportWorkbookPackageDto package)
    {
        const int cols = 4;
        var ws = wb.Worksheets.Add("أعلى القيمة");
        ws.RightToLeft = true;
        var hr = WriteBanner(ws, package, cols);
        WriteHeaders(ws, hr, ["#", "الصنف", "الكمية", "قيمة المخزون"]);

        var r = hr + 1;
        var first = r;
        var rank = 1;
        foreach (var p in package.Analytics.TopByValue)
        {
            ws.Cell(r, 1).Value = rank++;
            ws.Cell(r, 2).Value = p.Name;
            ws.Cell(r, 3).Value = p.Quantity;
            SetMoney(ws.Cell(r, 4), p.Value);
            BorderRow(ws, r, cols);
            r++;
        }

        ReportSheetChartSpec? chart = null;
        if (package.Analytics.TopByValue.Count > 0)
        {
            ws.Range(hr, 1, r - 1, cols).SetAutoFilter();
            chart = new ReportSheetChartSpec(ws.Name, ReportChartKind.Pie, first, r - 1, 2, 4, "توزيع قيمة المخزون — أعلى الأصناف");
        }
        else
            MergeEmpty(ws, hr, cols, "لا توجد بيانات");

        FinalizeSheet(ws, hr, cols, r);
        return chart;
    }

    private static int WriteBanner(IXLWorksheet ws, InventoryReportWorkbookPackageDto package, int colCount)
    {
        var period = FormatPeriod(package.Analytics.MovementPeriodFrom, package.Analytics.MovementPeriodTo);
        ws.Cell(1, 1).Value = package.Context.ReportTitle;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Range(1, 1, 1, Math.Min(colCount, 4)).Merge();
        ws.Cell(2, 1).Value = $"{period} · {package.LedgerBundle.BranchName}";
        return string.IsNullOrWhiteSpace(package.ActiveFilterNote) ? 4 : 5;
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
}
