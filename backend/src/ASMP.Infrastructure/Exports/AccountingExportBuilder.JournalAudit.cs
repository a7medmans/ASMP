using ASMP.Application.Common;
using ASMP.Application.Modules.Accounting.Dtos;
using ClosedXML.Excel;

namespace ASMP.Infrastructure.Exports;

internal sealed partial class AccountingExportBuilder
{
    private const decimal AmountTolerance = 0.01m;

    public byte[] BuildJournalAuditWorkbook(JournalAuditExportPackageDto package)
    {
        using var wb = new XLWorkbook();
        BuildJournalRegisterSheet(wb, package);
        BuildJournalDetailSheet(wb, package);
        BuildJournalSummarySheet(wb, package);
        if (HasQualityIssues(package.Entries))
            BuildJournalQcSheet(wb, package);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static bool HasQualityIssues(IReadOnlyList<JournalAuditExportEntryDto> entries) =>
        entries.Any(e => !IsEntryClean(e));

    private static bool IsEntryClean(JournalAuditExportEntryDto entry)
    {
        var lineDr = entry.Lines.Sum(l => l.DebitAmount);
        var lineCr = entry.Lines.Sum(l => l.CreditAmount);
        return IsBalanced(entry.TotalDebit, entry.TotalCredit)
               && IsBalanced(lineDr, lineCr)
               && IsBalanced(entry.TotalDebit, lineDr)
               && IsBalanced(entry.TotalCredit, lineCr);
    }

    private static bool IsBalanced(decimal a, decimal b) => Math.Abs(a - b) <= AmountTolerance;

    private static void BuildJournalRegisterSheet(XLWorkbook wb, JournalAuditExportPackageDto package)
    {
        var ws = wb.Worksheets.Add("سجل القيود");
        ws.RightToLeft = true;
        const int cols = 12;
        var r = WriteJournalBanner(ws, package, cols, "ملخص رأس كل قيد مع فحص التوازن");

        r += 2;
        WriteHeaders(ws, r, [
            "م", "رقم القيد", "تاريخ القيد", "تاريخ الإنشاء", "تاريخ الترحيل",
            "حالة القيد", "مصدر القيد", "بيان القيد",
            "مدين (رأس)", "دائن (رأس)", "مدين (سطور)", "دائن (سطور)",
        ]);
        var hr = r++;
        var seq = 0;
        foreach (var entry in package.Entries)
        {
            seq++;
            var lineDr = entry.Lines.Sum(l => l.DebitAmount);
            var lineCr = entry.Lines.Sum(l => l.CreditAmount);
            ws.Cell(r, 1).Value = seq;
            ws.Cell(r, 2).Value = entry.EntryNumber;
            ws.Cell(r, 3).Value = entry.EntryDate.ToString("yyyy-MM-dd");
            ws.Cell(r, 4).Value = entry.CreatedAt.ToString("yyyy-MM-dd HH:mm");
            ws.Cell(r, 5).Value = entry.PostedAt?.ToString("yyyy-MM-dd HH:mm") ?? "—";
            ws.Cell(r, 6).Value = AccountingJournalLabels.Status(entry.Status);
            ws.Cell(r, 7).Value = AccountingJournalLabels.FormatReference(entry.ReferenceType, entry.ReferenceId);
            ws.Cell(r, 8).Value = entry.Description;
            SetMoney(ws.Cell(r, 9), entry.TotalDebit);
            SetMoney(ws.Cell(r, 10), entry.TotalCredit);
            SetMoney(ws.Cell(r, 11), lineDr);
            SetMoney(ws.Cell(r, 12), lineCr);
            r++;
        }

        FinalizeSheet(ws, hr, cols, r);
    }

    private static void BuildJournalDetailSheet(XLWorkbook wb, JournalAuditExportPackageDto package)
    {
        var ws = wb.Worksheets.Add("تفاصيل السطور");
        ws.RightToLeft = true;
        const int cols = 10;
        var r = WriteJournalBanner(ws, package, cols, "سطر لكل بند مدين/دائن");

        r += 2;
        WriteHeaders(ws, r, [
            "م", "رقم القيد", "تاريخ القيد", "حالة القيد", "مصدر القيد",
            "رقم السطر", "رمز الحساب", "اسم الحساب", "مدين", "دائن",
        ]);
        var hr = r++;
        var seq = 0;
        foreach (var entry in package.Entries)
        {
            var refLabel = AccountingJournalLabels.FormatReference(entry.ReferenceType, entry.ReferenceId);
            var status = AccountingJournalLabels.Status(entry.Status);
            foreach (var line in entry.Lines)
            {
                seq++;
                ws.Cell(r, 1).Value = seq;
                ws.Cell(r, 2).Value = entry.EntryNumber;
                ws.Cell(r, 3).Value = entry.EntryDate.ToString("yyyy-MM-dd");
                ws.Cell(r, 4).Value = status;
                ws.Cell(r, 5).Value = refLabel;
                ws.Cell(r, 6).Value = line.LineNumber;
                ws.Cell(r, 7).Value = line.AccountCode;
                ws.Cell(r, 8).Value = line.AccountName;
                SetMoney(ws.Cell(r, 9), line.DebitAmount);
                SetMoney(ws.Cell(r, 10), line.CreditAmount);
                r++;
            }
        }

        FinalizeSheet(ws, hr, cols, r);
    }

    private static void BuildJournalSummarySheet(XLWorkbook wb, JournalAuditExportPackageDto package)
    {
        var ws = wb.Worksheets.Add("ملخص المراجعة");
        ws.RightToLeft = true;
        const int cols = 2;
        var r = WriteJournalBanner(ws, package, cols, "مؤشرات الفترة وحالة المراجعة");

        var entries = package.Entries;
        var posted = entries.Count(e => e.Status == 2);
        var draft = entries.Count(e => e.Status == 1);
        var cancelled = entries.Count(e => e.Status == 3);
        var lineCount = entries.Sum(e => e.Lines.Count);
        var sumHeaderDr = entries.Sum(e => e.TotalDebit);
        var sumHeaderCr = entries.Sum(e => e.TotalCredit);
        var sumLineDr = entries.Sum(e => e.Lines.Sum(l => l.DebitAmount));
        var sumLineCr = entries.Sum(e => e.Lines.Sum(l => l.CreditAmount));
        var unbalancedHeader = entries.Count(e => !IsBalanced(e.TotalDebit, e.TotalCredit));
        var unbalancedLines = entries.Count(e => !IsEntryClean(e));
        var auditOk = unbalancedHeader == 0 && unbalancedLines == 0;

        r += 2;
        foreach (var (label, value) in new (string, object)[]
                 {
                     ("عدد القيود", entries.Count),
                     ("قيود مرحّلة", posted),
                     ("قيود مسودة", draft),
                     ("قيود ملغاة", cancelled),
                     ("عدد سطور القيود", lineCount),
                     ("إجمالي مدين (رؤوس)", sumHeaderDr),
                     ("إجمالي دائن (رؤوس)", sumHeaderCr),
                     ("إجمالي مدين (سطور)", sumLineDr),
                     ("إجمالي دائن (سطور)", sumLineCr),
                     ("قيود برأس غير متوازن", unbalancedHeader),
                     ("قيود بخلل في السطور", unbalancedLines),
                     ("حالة المراجعة", auditOk ? "مقبول للمراجعة" : "يتطلب متابعة"),
                 })
        {
            ws.Cell(r, 1).Value = label;
            ws.Cell(r, 1).Style.Font.Bold = true;
            if (value is decimal d)
                SetMoney(ws.Cell(r, 2), d);
            else
                ws.Cell(r, 2).Value = value.ToString();
            r++;
        }

        ws.Columns(1, cols).AdjustToContents();
    }

    private static void BuildJournalQcSheet(XLWorkbook wb, JournalAuditExportPackageDto package)
    {
        var ws = wb.Worksheets.Add("استثناءات");
        ws.RightToLeft = true;
        const int cols = 8;
        var r = WriteJournalBanner(ws, package, cols, "قيود تتطلب متابعة محاسبية");

        r += 2;
        WriteHeaders(ws, r, [
            "رقم القيد", "التاريخ", "خلل الرأس", "خلل السطور", "عدم مطابقة",
            "مدين الرأس", "دائن الرأس", "مدين السطور",
        ]);
        var hr = r++;
        foreach (var entry in package.Entries.Where(e => !IsEntryClean(e)))
        {
            var lineDr = entry.Lines.Sum(l => l.DebitAmount);
            var lineCr = entry.Lines.Sum(l => l.CreditAmount);
            var headerOk = IsBalanced(entry.TotalDebit, entry.TotalCredit);
            var linesOk = IsBalanced(lineDr, lineCr);
            var matchOk = IsBalanced(entry.TotalDebit, lineDr) && IsBalanced(entry.TotalCredit, lineCr);

            ws.Cell(r, 1).Value = entry.EntryNumber;
            ws.Cell(r, 2).Value = entry.EntryDate.ToString("yyyy-MM-dd");
            ws.Cell(r, 3).Value = headerOk ? "" : "رأس غير متوازن";
            ws.Cell(r, 4).Value = linesOk ? "" : "سطور غير متوازنة";
            ws.Cell(r, 5).Value = matchOk ? "" : "الرأس لا يطابق السطور";
            SetMoney(ws.Cell(r, 6), entry.TotalDebit);
            SetMoney(ws.Cell(r, 7), entry.TotalCredit);
            SetMoney(ws.Cell(r, 8), lineDr);
            r++;
        }

        FinalizeSheet(ws, hr, cols, r);
    }

    private static int WriteJournalBanner(IXLWorksheet ws, JournalAuditExportPackageDto package, int colCount, string subtitle)
    {
        var ctx = package.Context;
        ws.Cell(1, 1).Value = ctx.ReportTitle;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 16;
        ws.Range(1, 1, 1, Math.Min(colCount, 4)).Merge();

        var r = 3;
        WriteMeta(ws, ref r, "المؤسسة", ctx.OrganizationName);
        WriteMeta(ws, ref r, "الفرع", package.BranchName);
        WriteMeta(ws, ref r, "الفترة", FormatPeriod(package.From, package.To));
        WriteMeta(ws, ref r, "الفلاتر", package.FiltersNote);
        WriteMeta(ws, ref r, "الوصف", subtitle);
        WriteMeta(ws, ref r, "تاريخ التصدير", ctx.ExportedAtLocal.ToString("yyyy-MM-dd HH:mm", N2));
        if (!string.IsNullOrWhiteSpace(ctx.ExportedByUsername))
            WriteMeta(ws, ref r, "المستخدم", ctx.ExportedByUsername!);
        return r;
    }
}
