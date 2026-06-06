using ASMP.Application.Modules.Accounting.Dtos;
using ClosedXML.Excel;

namespace ASMP.Infrastructure.Exports;

internal sealed partial class AccountingExportBuilder
{
    private static readonly byte[] TrialBalanceTypeOrder = [1, 2, 3, 4, 6, 5];

    public byte[] BuildTrialBalanceWorkbook(TrialBalanceExportPackageDto package)
    {
        using var wb = new XLWorkbook();
        BuildTrialBalanceSheet(wb, package);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static void BuildTrialBalanceSheet(XLWorkbook wb, TrialBalanceExportPackageDto package)
    {
        var ws = wb.Worksheets.Add("ميزان المراجعة");
        ws.RightToLeft = true;
        var tb = package.TrialBalance;
        const int cols = 7;
        var r = WriteTrialBanner(ws, package, cols);

        r += 2;
        WriteHeaders(ws, r, [
            "م", "رمز الحساب", "اسم الحساب", "نوع الحساب", "مدين", "دائن", "صافي الرصيد",
        ]);
        var hr = r++;

        var totalDebit = 0m;
        var totalCredit = 0m;
        var seq = 0;

        foreach (var typeId in TrialBalanceTypeOrder)
        {
            var group = tb.Lines
                .Where(l => l.AccountTypeId == typeId)
                .OrderBy(l => l.AccountCode, StringComparer.Ordinal)
                .ToList();
            if (group.Count == 0) continue;

            ws.Cell(r, 1).Value = $"— {AccountTypeLabel(typeId)} —";
            ws.Range(r, 1, r, cols).Merge();
            ws.Cell(r, 1).Style.Font.Bold = true;
            ws.Cell(r, 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#D6E4F5");
            r++;

            var groupDr = 0m;
            var groupCr = 0m;
            foreach (var line in group)
            {
                seq++;
                groupDr += line.Debit;
                groupCr += line.Credit;
                totalDebit += line.Debit;
                totalCredit += line.Credit;
                ws.Cell(r, 1).Value = seq;
                ws.Cell(r, 2).Value = line.AccountCode;
                ws.Cell(r, 3).Value = line.AccountName;
                ws.Cell(r, 4).Value = AccountTypeLabel(line.AccountTypeId);
                SetMoney(ws.Cell(r, 5), line.Debit);
                SetMoney(ws.Cell(r, 6), line.Credit);
                SetMoney(ws.Cell(r, 7), line.Balance);
                r++;
            }

            ws.Cell(r, 3).Value = $"مجموع {AccountTypeLabel(typeId)}";
            ws.Cell(r, 3).Style.Font.Bold = true;
            SetMoney(ws.Cell(r, 5), groupDr);
            SetMoney(ws.Cell(r, 6), groupCr);
            SetMoney(ws.Cell(r, 7), groupDr - groupCr);
            BorderRow(ws, r, cols);
            r += 2;
        }

        var diff = totalDebit - totalCredit;
        var balanced = Math.Abs(diff) <= 0.01m;
        ws.Cell(r, 3).Value = "الإجمالي العام";
        ws.Cell(r, 3).Style.Font.Bold = true;
        SetMoney(ws.Cell(r, 5), totalDebit);
        SetMoney(ws.Cell(r, 6), totalCredit);
        SetMoney(ws.Cell(r, 7), diff);
        ws.Cell(r, 7).Style.Font.Bold = true;
        r++;
        ws.Cell(r, 3).Value = balanced ? "الميزان متوازن ✓" : $"غير متوازن (فرق {diff:N2})";
        ws.Cell(r, 3).Style.Font.Italic = true;
        r++;

        FinalizeSheet(ws, hr, cols, r);
    }

    private static int WriteTrialBanner(IXLWorksheet ws, TrialBalanceExportPackageDto package, int colCount)
    {
        var ctx = package.Context;
        var asOf = package.TrialBalance.AsOf;
        ws.Cell(1, 1).Value = ctx.ReportTitle;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 16;
        ws.Range(1, 1, 1, Math.Min(colCount, 4)).Merge();

        var r = 3;
        WriteMeta(ws, ref r, "المؤسسة", ctx.OrganizationName);
        WriteMeta(ws, ref r, "الفرع", package.BranchName);
        WriteMeta(ws, ref r, "كما في", asOf.ToString("yyyy-MM-dd"));
        WriteMeta(ws, ref r, "تاريخ التصدير", ctx.ExportedAtLocal.ToString("yyyy-MM-dd HH:mm", N2));
        if (!string.IsNullOrWhiteSpace(ctx.ExportedByUsername))
            WriteMeta(ws, ref r, "المستخدم", ctx.ExportedByUsername!);
        return r;
    }

    private static string AccountTypeLabel(byte typeId) => typeId switch
    {
        1 => "أصول",
        2 => "خصوم",
        3 => "حقوق ملكية",
        4 => "إيرادات",
        5 => "مصروفات",
        6 => "تكلفة البضاعة المباعة",
        _ => "أخرى",
    };
}
