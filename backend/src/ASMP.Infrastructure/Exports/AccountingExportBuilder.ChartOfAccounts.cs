using System.Net;
using System.Text;
using ASMP.Application.Modules.Accounting.Dtos;
using ClosedXML.Excel;

namespace ASMP.Infrastructure.Exports;

internal sealed partial class AccountingExportBuilder
{
    public byte[] BuildChartOfAccountsWorkbook(ChartOfAccountsExportPackageDto package)
    {
        using var wb = new XLWorkbook();
        BuildChartOfAccountsSheet(wb, package);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] BuildChartOfAccountsPdfHtml(ChartOfAccountsExportPackageDto package)
    {
        var ctx = package.Context;
        var exportedAt = ctx.ExportedAtLocal.ToString("yyyy-MM-dd HH:mm", N2);

        static string Enc(string? s) => WebUtility.HtmlEncode(s ?? "—");
        static string Td(string? v) => $"<td>{Enc(v)}</td>";
        static string TdBool(bool v) => $"<td>{(v ? "نعم" : "لا")}</td>";
        static string TdNum(decimal v) => $"<td class=\"num\">{v.ToString("N2", N2)}</td>";

        var sb = new StringBuilder();
        sb.Append("""
            <!DOCTYPE html><html dir="rtl" lang="ar"><head><meta charset="utf-8"/>
            <title>دليل الحسابات الكامل</title>
            <style>
            @page{size:landscape;margin:12mm}
            body{font-family:Tahoma,sans-serif;padding:24px;color:#111;font-size:12px}
            h1{margin:0 0 4px;font-size:18px}
            .subtitle{margin:0 0 12px;font-size:12px;color:#555;font-style:italic}
            .meta{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:6px 16px;margin:12px 0}
            table{width:100%;border-collapse:collapse;font-size:11px;margin-top:10px}
            th,td{border:1px solid #bbb;padding:5px;text-align:right;vertical-align:top}
            th{background:#e8eef7}
            .num{direction:ltr;text-align:left;white-space:nowrap}
            @media print{
            body{padding:0}
            thead{display:table-header-group}
            tr{page-break-inside:avoid}
            }
            </style></head><body>
            """);

        sb.Append($"<h1>{Enc(ctx.ReportTitle)}</h1>");
        sb.Append("<p class=\"subtitle\">Chart of Accounts</p>");
        sb.Append("<div class=\"meta\">");
        sb.Append($"<div><b>المؤسسة:</b> {Enc(ctx.OrganizationName)}</div>");
        sb.Append($"<div><b>الفرع:</b> {Enc(package.BranchName)}</div>");
        sb.Append($"<div><b>الفلاتر:</b> {Enc(package.FiltersNote)}</div>");
        sb.Append($"<div><b>تاريخ التصدير:</b> {Enc(exportedAt)}</div>");
        if (!string.IsNullOrWhiteSpace(ctx.ExportedByUsername))
            sb.Append($"<div><b>المستخدم:</b> {Enc(ctx.ExportedByUsername)}</div>");
        sb.Append($"<div><b>عدد الحسابات:</b> {package.Accounts.Count}</div>");
        sb.Append("</div>");

        sb.Append("<table><thead><tr>");
        foreach (var h in new[]
                 {
                     "رمز الحساب", "اسم الحساب", "نوع الحساب", "المستوى",
                     "الأب", "قابل للترحيل", "نظام", "نشط", "الرصيد",
                 })
            sb.Append("<th>").Append(Enc(h)).Append("</th>");
        sb.Append("</tr></thead><tbody>");

        foreach (var a in package.Accounts.OrderBy(a => a.AccountCode))
        {
            var displayName = string.IsNullOrWhiteSpace(a.AccountNameAr) ? a.AccountName : a.AccountNameAr;
            var parentLabel = a.ParentAccountCode is null
                ? "—"
                : $"{a.ParentAccountCode} — {a.ParentAccountName ?? "—"}";
            sb.Append("<tr>")
                .Append(Td(a.AccountCode))
                .Append(Td(displayName))
                .Append(Td(a.AccountTypeName))
                .Append(Td(a.Level.ToString()))
                .Append(Td(parentLabel))
                .Append(TdBool(a.IsPostable))
                .Append(TdBool(a.IsSystem))
                .Append(TdBool(a.IsActive))
                .Append(TdNum(a.Balance))
                .Append("</tr>");
        }

        sb.Append("</tbody></table>");
        sb.Append("<script>window.print()</script></body></html>");
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static void BuildChartOfAccountsSheet(XLWorkbook wb, ChartOfAccountsExportPackageDto package)
    {
        var ws = wb.Worksheets.Add("دليل الحسابات");
        ws.RightToLeft = true;
        const int cols = 9;

        var ctx = package.Context;
        ws.Cell(1, 1).Value = ctx.ReportTitle;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 16;
        ws.Range(1, 1, 1, 4).Merge();

        var r = 3;
        WriteMeta(ws, ref r, "المؤسسة", ctx.OrganizationName);
        WriteMeta(ws, ref r, "الفرع", package.BranchName);
        WriteMeta(ws, ref r, "الفلاتر", package.FiltersNote);
        WriteMeta(ws, ref r, "تاريخ التصدير", ctx.ExportedAtLocal.ToString("yyyy-MM-dd HH:mm", N2));
        WriteMeta(ws, ref r, "عدد الحسابات", package.Accounts.Count.ToString());

        r += 2;
        WriteHeaders(ws, r, [
            "رمز الحساب",
            "اسم الحساب",
            "نوع الحساب",
            "المستوى",
            "رمز الأب",
            "اسم الأب",
            "قابل للترحيل",
            "نشط",
            "الرصيد",
        ]);
        var hr = r++;

        foreach (var a in package.Accounts.OrderBy(a => a.AccountCode))
        {
            var displayName = string.IsNullOrWhiteSpace(a.AccountNameAr) ? a.AccountName : a.AccountNameAr;
            ws.Cell(r, 1).Value = a.AccountCode;
            ws.Cell(r, 2).Value = displayName;
            ws.Cell(r, 3).Value = a.AccountTypeName;
            ws.Cell(r, 4).Value = a.Level;
            ws.Cell(r, 5).Value = a.ParentAccountCode ?? "—";
            ws.Cell(r, 6).Value = a.ParentAccountName ?? "—";
            ws.Cell(r, 7).Value = a.IsPostable ? "نعم" : "لا";
            ws.Cell(r, 8).Value = a.IsActive ? "نعم" : "لا";
            SetMoney(ws.Cell(r, 9), a.Balance);
            r++;
        }

        FinalizeSheet(ws, hr, cols, r);
        ws.Column(2).Width = Math.Max(ws.Column(2).Width, 30);
    }
}

