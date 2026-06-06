using System.Net;
using System.Text;
using ASMP.Application.Modules.Accounting.Dtos;
using ClosedXML.Excel;

namespace ASMP.Infrastructure.Exports;

internal sealed partial class AccountingExportBuilder
{
    public byte[] BuildExpenseRegisterPdfHtml(ExpenseRegisterExportPackageDto package)
    {
        const int pdfLineCap = 1000;
        var ctx = package.Context;
        var period = FormatPeriod(package.From, package.To);
        var exportedAt = ctx.ExportedAtLocal.ToString("yyyy-MM-dd HH:mm", N2);
        var displayLines = package.Lines.Take(pdfLineCap).ToList();
        var truncated = package.Lines.Count > displayLines.Count;
        var displayTotal = displayLines.Sum(l => l.TotalAmount);

        var sb = new StringBuilder();
        sb.Append("""
            <!DOCTYPE html><html dir="rtl" lang="ar"><head><meta charset="utf-8"/>
            <title>سجل المصروفات</title>
            <style>
            @page{size:landscape;margin:12mm}
            body{font-family:Tahoma,sans-serif;padding:24px;color:#111;font-size:12px}
            h1{margin:0 0 4px;font-size:18px}
            .subtitle{margin:0 0 12px;font-size:12px;color:#555;font-style:italic}
            h2{font-size:15px;margin:20px 0 8px}
            .meta{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:6px 16px;margin:12px 0}
            .logo{max-height:48px;margin-bottom:8px}
            .kpi{display:grid;grid-template-columns:repeat(2,1fr);gap:8px;margin:14px 0;max-width:520px}
            .card{border:1px solid #ddd;border-radius:8px;padding:10px;background:#fafafa}
            .card b{display:block;font-size:11px;color:#666}.card span{font-size:15px;font-weight:700}
            table{width:100%;border-collapse:collapse;font-size:11px;margin-top:8px}
            th,td{border:1px solid #bbb;padding:5px;text-align:right;vertical-align:top}
            th{background:#e8eef7}
            td.desc{max-width:220px;word-break:break-word}
            .num{direction:ltr;text-align:left;white-space:nowrap}
            tr.total td{font-weight:700;background:#f3f4f6}
            .note{color:#666;font-size:11px;margin-top:6px}
            @media print{
            body{padding:0}
            thead{display:table-header-group}
            tr{page-break-inside:avoid}
            }
            </style></head><body>
            """);

        if (!string.IsNullOrWhiteSpace(ctx.LogoUrl))
            sb.Append("<img class=\"logo\" src=\"").Append(EncAttr(ctx.LogoUrl)).Append("\" alt=\"\"/>");

        sb.Append($"<h1>{Enc(ctx.ReportTitle)}</h1>");
        sb.Append("<p class=\"subtitle\">Expense Register Report</p>");
        sb.Append("<div class=\"meta\">");
        sb.Append($"<div><b>المؤسسة:</b> {Enc(ctx.OrganizationName)}</div>");
        sb.Append($"<div><b>الفرع:</b> {Enc(package.BranchName)}</div>");
        sb.Append($"<div><b>الفترة:</b> {Enc(period)}</div>");
        sb.Append($"<div><b>الفلاتر:</b> {Enc(package.FiltersNote)}</div>");
        sb.Append($"<div><b>تاريخ التصدير:</b> {Enc(exportedAt)}</div>");
        if (!string.IsNullOrWhiteSpace(ctx.ExportedByUsername))
            sb.Append($"<div><b>المستخدم:</b> {Enc(ctx.ExportedByUsername)}</div>");
        sb.Append("</div>");

        sb.Append("<div class=\"kpi\">");
        AppendExpenseKpi(sb, "عدد سندات المصروف", package.TotalCount.ToString("N0", N2));
        AppendExpenseKpi(sb, "إجمالي المصروفات", package.GrandTotal.ToString("N2", N2));
        sb.Append("</div>");

        if (displayLines.Count == 0)
            sb.Append("<p>لا توجد مصروفات ضمن الفلاتر المحددة</p>");
        else
        {
            var detailsFooter = "<td colspan=\"6\">" + Enc(truncated ? $"مجموع المعروض ({displayLines.Count} سند)" : "الإجمالي") + "</td>"
                + TdNum(displayTotal);
            AppendExpensePdfTable(sb, "تفاصيل المصروفات",
                ["التاريخ", "رقم السند", "فئة المصروف", "البيان / الوصف", "المستفيد", "طريقة الدفع", "المبلغ"],
                displayLines,
                l => Td(l.ExpenseDate.ToString("yyyy-MM-dd"))
                     + Td(l.ExpenseNumber)
                     + Td(l.CategoryName)
                     + TdDesc(l.Description)
                     + Td(string.IsNullOrWhiteSpace(l.VendorName) ? "—" : l.VendorName)
                     + Td(string.IsNullOrWhiteSpace(l.PaymentMethodName) ? "—" : l.PaymentMethodName)
                     + TdNum(l.TotalAmount),
                detailsFooter);
            if (truncated)
                sb.Append("<p class=\"note\">").Append(Enc($"عرض أول {pdfLineCap} سند من أصل {package.Lines.Count} — استخدم تصدير Excel للقائمة الكاملة.")).Append("</p>");
        }

        if (package.CategoryTotals.Count > 0)
        {
            var categoryFooter = Td("الإجمالي") + TdNum(package.GrandTotal)
                + "<td class=\"num\">" + Enc(package.TotalCount.ToString("N0", N2)) + "</td>";
            AppendExpensePdfTable(sb, "ملخص المصروفات حسب الفئة",
                ["فئة المصروف", "إجمالي المصروفات", "عدد السندات"],
                package.CategoryTotals,
                c => Td(c.CategoryName) + TdNum(c.TotalAmount) + Td(c.ExpenseCount.ToString("N0", N2)),
                categoryFooter);
        }

        sb.Append("<script>window.print()</script></body></html>");
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static void AppendExpenseKpi(StringBuilder sb, string label, string value) =>
        sb.Append("<div class=\"card\"><b>").Append(Enc(label)).Append("</b><span>")
            .Append(Enc(value)).Append("</span></div>");

    private static void AppendExpensePdfTable<T>(
        StringBuilder sb,
        string title,
        string[] headers,
        IEnumerable<T> rows,
        Func<T, string> rowHtml,
        string? footerRowHtml = null)
    {
        sb.Append("<h2>").Append(Enc(title)).Append("</h2><table><thead><tr>");
        foreach (var h in headers)
            sb.Append("<th>").Append(Enc(h)).Append("</th>");
        sb.Append("</tr></thead><tbody>");
        foreach (var row in rows)
            sb.Append("<tr>").Append(rowHtml(row)).Append("</tr>");
        if (!string.IsNullOrEmpty(footerRowHtml))
            sb.Append("<tr class=\"total\">").Append(footerRowHtml).Append("</tr>");
        sb.Append("</tbody></table>");
    }

    private static string Enc(string? s) => WebUtility.HtmlEncode(s ?? "—");
    private static string EncAttr(string? s) => WebUtility.HtmlEncode(s ?? "");
    private static string Td(string? v) => $"<td>{Enc(v)}</td>";
    private static string TdDesc(string? v) => $"<td class=\"desc\">{Enc(v)}</td>";
    private static string TdNum(decimal v) => $"<td class=\"num\">{v.ToString("N2", N2)}</td>";

    public byte[] BuildExpenseRegisterWorkbook(ExpenseRegisterExportPackageDto package)
    {
        using var wb = new XLWorkbook();
        BuildExpenseRegisterSheet(wb, package);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static void BuildExpenseRegisterSheet(XLWorkbook wb, ExpenseRegisterExportPackageDto package)
    {
        var ws = wb.Worksheets.Add("سجل المصروفات");
        ws.RightToLeft = true;
        const int cols = 7;
        var r = WriteExpenseRegisterBanner(ws, package, cols);

        r += 2;
        WriteHeaders(ws, r, [
            "التاريخ",
            "رقم السند",
            "فئة المصروف",
            "البيان / الوصف",
            "المستفيد",
            "طريقة الدفع",
            "المبلغ",
        ]);
        var dataHeaderRow = r++;
        var dataStartRow = r;

        if (package.Lines.Count == 0)
        {
            ws.Cell(r, 1).Value = "لا توجد مصروفات ضمن الفلاتر المحددة";
            ws.Range(r, 1, r, cols).Merge();
            r++;
        }
        else
        {
            foreach (var line in package.Lines)
            {
                ws.Cell(r, 1).Value = line.ExpenseDate.ToString("yyyy-MM-dd");
                ws.Cell(r, 2).Value = line.ExpenseNumber;
                ws.Cell(r, 3).Value = line.CategoryName;
                ws.Cell(r, 4).Value = line.Description;
                ws.Cell(r, 5).Value = string.IsNullOrWhiteSpace(line.VendorName) ? "—" : line.VendorName;
                ws.Cell(r, 6).Value = string.IsNullOrWhiteSpace(line.PaymentMethodName) ? "—" : line.PaymentMethodName;
                SetMoney(ws.Cell(r, 7), line.TotalAmount);
                r++;
            }
        }

        var dataEndRow = r - 1;
        if (package.Lines.Count > 0)
            ws.Range(dataStartRow, 1, dataEndRow, cols).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

        r += 2;
        ws.Cell(r, 1).Value = "ملخص المصروفات حسب الفئة";
        ws.Cell(r, 1).Style.Font.Bold = true;
        ws.Cell(r, 1).Style.Font.FontSize = 12;
        r++;

        WriteHeaders(ws, r, ["فئة المصروف", "إجمالي المصروفات"]);
        var catHeaderRow = r++;
        var catStartRow = r;

        if (package.CategoryTotals.Count == 0)
        {
            ws.Cell(r, 1).Value = "—";
            ws.Cell(r, 2).Value = "—";
            r++;
        }
        else
        {
            foreach (var cat in package.CategoryTotals)
            {
                ws.Cell(r, 1).Value = cat.CategoryName;
                SetMoney(ws.Cell(r, 2), cat.TotalAmount);
                r++;
            }

            ws.Cell(r, 1).Value = "الإجمالي";
            ws.Cell(r, 1).Style.Font.Bold = true;
            SetMoney(ws.Cell(r, 2), package.GrandTotal);
            ws.Cell(r, 2).Style.Font.Bold = true;
            StyleSummaryRow(ws, r, 2);
            r++;
        }

        if (package.CategoryTotals.Count > 0)
            ws.Range(catStartRow, 1, r - 1, 2).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

        r += 2;
        ws.Cell(r, 1).Value = "الملخص العام";
        ws.Cell(r, 1).Style.Font.Bold = true;
        ws.Cell(r, 1).Style.Font.FontSize = 12;
        r++;

        WriteHeaders(ws, r, ["البيان", "القيمة"]);
        var sumHeaderRow = r++;
        foreach (var (label, value) in new (string Label, object Value)[]
                 {
                     ("عدد سندات المصروف", package.TotalCount),
                     ("إجمالي المصروفات", package.GrandTotal),
                 })
        {
            ws.Cell(r, 1).Value = label;
            ws.Cell(r, 1).Style.Font.Bold = true;
            if (value is decimal d)
                SetMoney(ws.Cell(r, 2), d);
            else
                ws.Cell(r, 2).Value = value.ToString();
            StyleSummaryRow(ws, r, 2);
            r++;
        }

        ws.Range(sumHeaderRow, 1, r - 1, 2).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

        if (package.Lines.Count > 0)
        {
            ws.Range(dataHeaderRow, 1, dataEndRow, cols).SetAutoFilter();
            ws.SheetView.FreezeRows(dataHeaderRow);
        }

        ws.Columns(1, cols).AdjustToContents();
        ws.Column(4).Width = Math.Max(ws.Column(4).Width, 28);
        ws.PageSetup.FitToPages(1, 0);
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
    }

    private static int WriteExpenseRegisterBanner(IXLWorksheet ws, ExpenseRegisterExportPackageDto package, int colCount)
    {
        var ctx = package.Context;
        ws.Cell(1, 1).Value = "سجل المصروفات";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 16;
        ws.Range(1, 1, 1, Math.Min(colCount, 4)).Merge();

        ws.Cell(2, 1).Value = "Expense Register Report";
        ws.Cell(2, 1).Style.Font.Italic = true;
        ws.Range(2, 1, 2, Math.Min(colCount, 4)).Merge();

        var r = 4;
        WriteMeta(ws, ref r, "المؤسسة", ctx.OrganizationName);
        if (!string.IsNullOrWhiteSpace(ctx.LogoUrl))
            WriteMeta(ws, ref r, "الشعار", ctx.LogoUrl!);
        WriteMeta(ws, ref r, "الفرع", package.BranchName);
        WriteMeta(ws, ref r, "الفترة", FormatPeriod(package.From, package.To));
        WriteMeta(ws, ref r, "الفلاتر", package.FiltersNote);
        WriteMeta(ws, ref r, "تاريخ التصدير", ctx.ExportedAtLocal.ToString("yyyy-MM-dd HH:mm", N2));
        if (!string.IsNullOrWhiteSpace(ctx.ExportedByUsername))
            WriteMeta(ws, ref r, "المستخدم", ctx.ExportedByUsername!);
        return r;
    }

    private static void StyleSummaryRow(IXLWorksheet ws, int row, int colCount)
    {
        ws.Range(row, 1, row, colCount).Style.Fill.BackgroundColor = XLColor.FromHtml("#F3F4F6");
        ws.Range(row, 1, row, colCount).Style.Font.Bold = true;
    }
}
