using System.Net;
using System.Text;
using ASMP.Application.Modules.Accounting.Dtos;
using ClosedXML.Excel;

namespace ASMP.Infrastructure.Exports;

internal sealed partial class AccountingExportBuilder
{
    public byte[] BuildGeneralLedgerWorkbook(GeneralLedgerExportPackageDto package)
    {
        using var wb = new XLWorkbook();
        BuildGeneralLedgerSheet(wb, package);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] BuildGeneralLedgerPdfHtml(GeneralLedgerExportPackageDto package)
    {
        var ctx = package.Context;
        var period = FormatPeriod(package.From, package.To);
        var exportedAt = ctx.ExportedAtLocal.ToString("yyyy-MM-dd HH:mm", N2);

        static string Enc(string? s) => WebUtility.HtmlEncode(s ?? "—");
        static string Td(string? v) => $"<td>{Enc(v)}</td>";
        static string TdNum(decimal v) => $"<td class=\"num\">{v.ToString("N2", N2)}</td>";

        var sb = new StringBuilder();
        sb.Append("""
            <!DOCTYPE html><html dir="rtl" lang="ar"><head><meta charset="utf-8"/>
            <title>دفتر الأستاذ</title>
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
            tr.total td{font-weight:700;background:#f3f4f6}
            @media print{
            body{padding:0}
            thead{display:table-header-group}
            tr{page-break-inside:avoid}
            }
            </style></head><body>
            """);

        sb.Append($"<h1>{Enc(ctx.ReportTitle)}</h1>");
        sb.Append("<p class=\"subtitle\">General Ledger</p>");
        sb.Append("<div class=\"meta\">");
        sb.Append($"<div><b>المؤسسة:</b> {Enc(ctx.OrganizationName)}</div>");
        sb.Append($"<div><b>الفرع:</b> {Enc(package.BranchName)}</div>");
        sb.Append($"<div><b>الفترة:</b> {Enc(period)}</div>");
        sb.Append($"<div><b>الفلاتر:</b> {Enc(package.FiltersNote)}</div>");
        sb.Append($"<div><b>تاريخ التصدير:</b> {Enc(exportedAt)}</div>");
        if (!string.IsNullOrWhiteSpace(ctx.ExportedByUsername))
            sb.Append($"<div><b>المستخدم:</b> {Enc(ctx.ExportedByUsername)}</div>");
        sb.Append("</div>");

        sb.Append("<table><thead><tr>");
        foreach (var h in new[]
                 {
                     "م", "رمز الحساب", "اسم الحساب", "نوع الحساب", "طبيعة الحساب",
                     "افتتاحي مدين", "افتتاحي دائن", "حركة مدين", "حركة دائن",
                     "ختامي مدين", "ختامي دائن", "صافي الرصيد", "جهة الرصيد",
                 })
            sb.Append("<th>").Append(Enc(h)).Append("</th>");
        sb.Append("</tr></thead><tbody>");

        var seq = 0;
        foreach (var a in package.Accounts.OrderBy(x => x.AccountCode))
        {
            seq++;
            sb.Append("<tr>")
                .Append(Td(seq.ToString()))
                .Append(Td(a.AccountCode))
                .Append(Td(a.AccountName))
                .Append(Td(GeneralLedgerAccountTypeLabel(a.AccountTypeId)))
                .Append(Td(NormalBalanceLabel(a.AccountTypeId)))
                .Append(TdNum(a.OpeningDebit))
                .Append(TdNum(a.OpeningCredit))
                .Append(TdNum(a.PeriodDebit))
                .Append(TdNum(a.PeriodCredit))
                .Append(TdNum(a.ClosingDebit))
                .Append(TdNum(a.ClosingCredit))
                .Append(TdNum(a.Balance))
                .Append(Td(BalanceSideLabel(a.AccountTypeId, a.Balance)))
                .Append("</tr>");
        }

        sb.Append("<tr class=\"total\">")
            .Append("<td colspan=\"5\">").Append(Enc("الإجمالي")).Append("</td>")
            .Append(TdNum(package.Accounts.Sum(x => x.OpeningDebit)))
            .Append(TdNum(package.Accounts.Sum(x => x.OpeningCredit)))
            .Append(TdNum(package.Accounts.Sum(x => x.PeriodDebit)))
            .Append(TdNum(package.Accounts.Sum(x => x.PeriodCredit)))
            .Append(TdNum(package.Accounts.Sum(x => x.ClosingDebit)))
            .Append(TdNum(package.Accounts.Sum(x => x.ClosingCredit)))
            .Append("<td colspan=\"2\"></td>")
            .Append("</tr>");

        sb.Append("</tbody></table>");
        sb.Append("<script>window.print()</script></body></html>");
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static void BuildGeneralLedgerSheet(XLWorkbook wb, GeneralLedgerExportPackageDto package)
    {
        var ws = wb.Worksheets.Add("دفتر الأستاذ");
        ws.RightToLeft = true;
        const int cols = 13;
        var r = WriteReportBanner(ws, package, cols, FormatPeriod(package.From, package.To));

        r += 2;
        WriteHeaders(ws, r, [
            "م",
            "رمز الحساب",
            "اسم الحساب",
            "نوع الحساب",
            "طبيعة الحساب",
            "افتتاحي مدين",
            "افتتاحي دائن",
            "حركة مدين",
            "حركة دائن",
            "ختامي مدين",
            "ختامي دائن",
            "صافي الرصيد",
            "جهة الرصيد",
        ]);
        var hr = r++;

        var seq = 0;
        foreach (var a in package.Accounts.OrderBy(x => x.AccountCode))
        {
            seq++;
            ws.Cell(r, 1).Value = seq;
            ws.Cell(r, 2).Value = a.AccountCode;
            ws.Cell(r, 3).Value = a.AccountName;
            ws.Cell(r, 4).Value = GeneralLedgerAccountTypeLabel(a.AccountTypeId);
            ws.Cell(r, 5).Value = NormalBalanceLabel(a.AccountTypeId);
            SetMoney(ws.Cell(r, 6), a.OpeningDebit);
            SetMoney(ws.Cell(r, 7), a.OpeningCredit);
            SetMoney(ws.Cell(r, 8), a.PeriodDebit);
            SetMoney(ws.Cell(r, 9), a.PeriodCredit);
            SetMoney(ws.Cell(r, 10), a.ClosingDebit);
            SetMoney(ws.Cell(r, 11), a.ClosingCredit);
            SetMoney(ws.Cell(r, 12), a.Balance);
            ws.Cell(r, 13).Value = BalanceSideLabel(a.AccountTypeId, a.Balance);
            r++;
        }

        r += 1;
        ws.Cell(r, 3).Value = "الإجمالي";
        ws.Cell(r, 3).Style.Font.Bold = true;
        SetMoney(ws.Cell(r, 6), package.Accounts.Sum(x => x.OpeningDebit));
        SetMoney(ws.Cell(r, 7), package.Accounts.Sum(x => x.OpeningCredit));
        SetMoney(ws.Cell(r, 8), package.Accounts.Sum(x => x.PeriodDebit));
        SetMoney(ws.Cell(r, 9), package.Accounts.Sum(x => x.PeriodCredit));
        SetMoney(ws.Cell(r, 10), package.Accounts.Sum(x => x.ClosingDebit));
        SetMoney(ws.Cell(r, 11), package.Accounts.Sum(x => x.ClosingCredit));
        BorderRow(ws, r, cols);
        r++;

        FinalizeSheet(ws, hr, cols, r);
        ws.Column(3).Width = Math.Max(ws.Column(3).Width, 30);
    }

    private static int WriteReportBanner(IXLWorksheet ws, GeneralLedgerExportPackageDto package, int colCount, string subtitle)
    {
        var ctx = package.Context;
        ws.Cell(1, 1).Value = ctx.ReportTitle;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 16;
        ws.Range(1, 1, 1, Math.Min(colCount, 4)).Merge();

        var r = 3;
        WriteMeta(ws, ref r, "المؤسسة", ctx.OrganizationName);
        WriteMeta(ws, ref r, "الفرع", package.BranchName);
        WriteMeta(ws, ref r, "الفترة", subtitle);
        WriteMeta(ws, ref r, "الفلاتر", package.FiltersNote);
        WriteMeta(ws, ref r, "تاريخ التصدير", ctx.ExportedAtLocal.ToString("yyyy-MM-dd HH:mm", N2));
        if (!string.IsNullOrWhiteSpace(ctx.ExportedByUsername))
            WriteMeta(ws, ref r, "المستخدم", ctx.ExportedByUsername!);
        return r;
    }

    private static string GeneralLedgerAccountTypeLabel(byte typeId) =>
        typeId switch
        {
            1 => "الأصول",
            2 => "الخصوم",
            3 => "حقوق الملكية",
            4 => "الإيرادات",
            5 => "المصروفات",
            6 => "تكلفة البضاعة المباعة",
            _ => "—",
        };

    private static string NormalBalanceLabel(byte typeId) =>
        typeId switch
        {
            1 or 5 or 6 => "مدين",
            2 or 3 or 4 => "دائن",
            _ => "—",
        };

    private static string BalanceSideLabel(byte typeId, decimal balance)
    {
        if (Math.Abs(balance) <= 0.00001m) return "—";
        var normal = typeId is 1 or 5 or 6 ? "مدين" : "دائن";
        if (balance >= 0) return normal;
        return normal == "مدين" ? "دائن" : "مدين";
    }
}

