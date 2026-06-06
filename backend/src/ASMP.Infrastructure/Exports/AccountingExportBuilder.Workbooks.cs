using System.Globalization;
using ASMP.Application.Common;
using ASMP.Application.Modules.Accounting.Dtos;
using ClosedXML.Excel;

namespace ASMP.Infrastructure.Exports;

internal sealed partial class AccountingExportBuilder
{
    private static readonly string[] PlSectionOrder = ["الإيرادات", "تكلفة البضاعة", "المصروفات", "أخرى"];

    public byte[] BuildIncomeStatementWorkbook(AccountingReportExportPackageDto package)
    {
        using var wb = new XLWorkbook();
        BuildIncomeStatementSheet(wb, package);
        BuildExpenseCategoriesSheet(wb, package);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] BuildPeriodComparisonWorkbook(AccountingReportExportPackageDto package)
    {
        using var wb = new XLWorkbook();
        BuildPeriodComparisonSheet(wb, package);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] BuildFinancialPositionWorkbook(AccountingReportExportPackageDto package)
    {
        using var wb = new XLWorkbook();
        BuildFinancialPositionSheet(wb, package);
        BuildFinancialPositionSummarySheet(wb, package);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static void BuildIncomeStatementSheet(XLWorkbook wb, AccountingReportExportPackageDto package)
    {
        var ws = wb.Worksheets.Add("قائمة الدخل");
        ws.RightToLeft = true;
        var pl = package.ProfitAndLoss;
        const int cols = 4;
        var r = WriteReportBanner(ws, package, cols, FormatPeriod(pl.From, pl.To));

        r += 2;
        ws.Cell(r, 1).Value = "تفاصيل الحسابات";
        ws.Cell(r, 1).Style.Font.Bold = true;
        r++;

        foreach (var section in PlSectionOrder)
        {
            var lines = pl.Lines.Where(l => l.Section == section).ToList();
            if (lines.Count == 0) continue;

            ws.Cell(r, 1).Value = section;
            ws.Range(r, 1, r, cols).Merge();
            ws.Cell(r, 1).Style.Font.Bold = true;
            ws.Cell(r, 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#D6E4F5");
            r++;

            WriteHeaders(ws, r, ["رمز الحساب", "اسم الحساب", "المبلغ", ""]);
            var hr = r++;
            foreach (var line in lines)
            {
                ws.Cell(r, 1).Value = line.AccountCode;
                ws.Cell(r, 2).Value = line.AccountName;
                SetMoney(ws.Cell(r, 3), line.Amount);
                r++;
            }

            SetMoney(ws.Cell(r, 3), lines.Sum(l => l.Amount));
            ws.Cell(r, 2).Value = $"إجمالي {section}";
            ws.Range(r, 1, r, cols).Style.Font.Bold = true;
            BorderRow(ws, r, cols);
            r += 2;
        }

        r = WritePlSummaryBlock(ws, r, pl);
        FinalizeSheet(ws, Math.Max(1, r - 20), cols, r);
    }

    private static void BuildExpenseCategoriesSheet(XLWorkbook wb, AccountingReportExportPackageDto package)
    {
        var ws = wb.Worksheets.Add("فئات المصروفات");
        ws.RightToLeft = true;
        const int cols = 5;
        var r = WriteReportBanner(ws, package, cols, FormatPeriod(package.From, package.To));

        r += 2;
        WriteHeaders(ws, r, ["رمز الفئة", "اسم الفئة", "عدد المصروفات", "المبلغ", ""]);
        var hr = r++;
        var categories = package.ExpenseCategories;

        if (categories.Count == 0)
        {
            MergeEmpty(ws, hr, cols, "لا مصروفات مرحّلة في الفترة");
            r = hr + 2;
        }
        else
        {
            foreach (var c in categories)
            {
                ws.Cell(r, 1).Value = c.CategoryCode;
                ws.Cell(r, 2).Value = c.CategoryName;
                ws.Cell(r, 3).Value = c.ExpenseCount;
                SetMoney(ws.Cell(r, 4), c.Amount);
                r++;
            }

            ws.Cell(r, 2).Value = "الإجمالي";
            ws.Cell(r, 2).Style.Font.Bold = true;
            SetMoney(ws.Cell(r, 4), categories.Sum(c => c.Amount));
            ws.Cell(r, 4).Style.Font.Bold = true;
            r++;
        }

        FinalizeSheet(ws, hr, cols, r);
    }

    private static void BuildPeriodComparisonSheet(XLWorkbook wb, AccountingReportExportPackageDto package)
    {
        var ws = wb.Worksheets.Add("مقارنة الفترات");
        ws.RightToLeft = true;
        var current = package.ProfitAndLoss;
        var prior = package.PriorProfitAndLoss
            ?? throw new InvalidOperationException("Prior P&L required for period comparison.");

        const int cols = 8;
        var periodLabel = $"{FormatPeriod(current.From, current.To)} مقابل {FormatPeriod(prior.From, prior.To)}";
        var r = WriteReportBanner(ws, package, cols, periodLabel);

        r += 2;
        r = WritePlComparisonSummary(ws, r, current, prior, cols);
        r += 2;

        WriteHeaders(ws, r, [
            "القسم", "رمز الحساب", "اسم الحساب",
            "الفترة الحالية", "الفترة السابقة", "الفرق", "التغير %", "",
        ]);
        var hr = r++;

        foreach (var row in MergePlLines(current, prior))
        {
            ws.Cell(r, 1).Value = row.Section;
            ws.Cell(r, 2).Value = row.AccountCode;
            ws.Cell(r, 3).Value = row.AccountName;
            SetMoney(ws.Cell(r, 4), row.Current);
            SetMoney(ws.Cell(r, 5), row.Prior);
            SetMoney(ws.Cell(r, 6), row.Current - row.Prior);
            ws.Cell(r, 7).Value = FormatVariancePercent(row.Current, row.Prior);
            r++;
        }

        FinalizeSheet(ws, hr, cols, r);
    }

    private static void BuildFinancialPositionSheet(XLWorkbook wb, AccountingReportExportPackageDto package)
    {
        var ws = wb.Worksheets.Add("المركز المالي");
        ws.RightToLeft = true;
        var tb = package.TrialBalance
            ?? throw new InvalidOperationException("Trial balance required for financial position.");
        var netProfit = package.ProfitAndLoss.NetProfit;
        const int cols = 5;
        var asOfLabel = $"حتى {tb.AsOf:yyyy-MM-dd} · ربح الفترة {FormatPeriod(package.From, package.To)}";
        var r = WriteReportBanner(ws, package, cols, asOfLabel);

        r += 2;
        foreach (var (typeId, title) in new (byte, string)[]
                 {
                     (1, "الأصول"),
                     (2, "الخصوم"),
                     (3, "حقوق الملكية"),
                 })
        {
            var lines = tb.Lines.Where(l => l.AccountTypeId == typeId).OrderBy(l => l.AccountCode).ToList();
            if (lines.Count == 0 && typeId != 3) continue;

            ws.Cell(r, 1).Value = title;
            ws.Range(r, 1, r, cols).Merge();
            ws.Cell(r, 1).Style.Font.Bold = true;
            ws.Cell(r, 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#D6E4F5");
            r++;

            WriteHeaders(ws, r, ["رمز الحساب", "اسم الحساب", "مدين", "دائن", "الرصيد"]);
            var hr = r++;
            foreach (var line in lines)
            {
                ws.Cell(r, 1).Value = line.AccountCode;
                ws.Cell(r, 2).Value = line.AccountName;
                SetMoney(ws.Cell(r, 3), line.Debit);
                SetMoney(ws.Cell(r, 4), line.Credit);
                SetMoney(ws.Cell(r, 5), line.Balance);
                r++;
            }

            if (typeId == 3)
            {
                ws.Cell(r, 1).Value = "—";
                ws.Cell(r, 2).Value = "صافي الربح (محسوب من قائمة الدخل)";
                ws.Cell(r, 2).Style.Font.Italic = true;
                SetMoney(ws.Cell(r, 5), netProfit);
                r++;
            }

            var sectionTotal = typeId == 3
                ? lines.Sum(l => l.Balance) + netProfit
                : lines.Sum(l => l.Balance);

            ws.Cell(r, 2).Value = $"إجمالي {title}";
            ws.Cell(r, 2).Style.Font.Bold = true;
            SetMoney(ws.Cell(r, 5), sectionTotal);
            BorderRow(ws, r, cols);
            r += 2;
        }

        FinalizeSheet(ws, Math.Max(1, r - 15), cols, r);
    }

    private static void BuildFinancialPositionSummarySheet(XLWorkbook wb, AccountingReportExportPackageDto package)
    {
        var ws = wb.Worksheets.Add("ملخص المعادلة");
        ws.RightToLeft = true;
        var tb = package.TrialBalance!;
        var pl = package.ProfitAndLoss;
        const int cols = 2;

        var assets = tb.Lines.Where(l => l.AccountTypeId == 1).Sum(l => l.Balance);
        var liabilities = tb.Lines.Where(l => l.AccountTypeId == 2).Sum(l => l.Balance);
        var equityGl = tb.Lines.Where(l => l.AccountTypeId == 3).Sum(l => l.Balance);
        var netProfit = pl.NetProfit;
        var rhs = liabilities + equityGl + netProfit;

        var r = WriteReportBanner(ws, package, cols, $"ميزان حتى {tb.AsOf:yyyy-MM-dd}");

        r += 2;
        foreach (var (label, value) in new (string, decimal)[]
                 {
                     ("إجمالي الأصول", assets),
                     ("إجمالي الخصوم", liabilities),
                     ("حقوق الملكية (دفتر)", equityGl),
                     ("صافي الربح للفترة (محسوب)", netProfit),
                     ("الخصوم + حقوق الملكية + صافي الربح", rhs),
                     ("الفرق (أصول − الطرف الآخر)", assets - rhs),
                 })
        {
            ws.Cell(r, 1).Value = label;
            ws.Cell(r, 1).Style.Font.Bold = true;
            SetMoney(ws.Cell(r, 2), value);
            r++;
        }

        ws.Columns(1, cols).AdjustToContents();
    }

    private static int WriteReportBanner(IXLWorksheet ws, AccountingReportExportPackageDto package, int colCount, string subtitle)
    {
        var ctx = package.Context;
        ws.Cell(1, 1).Value = ctx.ReportTitle;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 16;
        ws.Range(1, 1, 1, Math.Min(colCount, 4)).Merge();

        var r = 3;
        WriteMeta(ws, ref r, "المؤسسة", ctx.OrganizationName);
        WriteMeta(ws, ref r, "الفرع", package.BranchName);
        WriteMeta(ws, ref r, "الوصف", subtitle);
        WriteMeta(ws, ref r, "تاريخ التصدير", ctx.ExportedAtLocal.ToString("yyyy-MM-dd HH:mm", N2));
        if (!string.IsNullOrWhiteSpace(ctx.ExportedByUsername))
            WriteMeta(ws, ref r, "المستخدم", ctx.ExportedByUsername!);
        return r;
    }

    private static int WritePlSummaryBlock(IXLWorksheet ws, int row, ProfitAndLossResultDto pl)
    {
        var cogs = SumSection(pl, "تكلفة البضاعة");
        var revenue = pl.TotalRevenue;
        var operating = SumSection(pl, "المصروفات");
        var gross = revenue - cogs;

        ws.Cell(row, 1).Value = "ملخص قائمة الدخل";
        ws.Cell(row, 1).Style.Font.Bold = true;
        row++;

        foreach (var (label, value) in new (string, decimal)[]
                 {
                     ("إجمالي الإيرادات", revenue),
                     ("(-) تكلفة البضاعة", -cogs),
                     ("= إجمالي الربح", gross),
                     ("(-) مصروفات تشغيلية (حسابات GL)", -operating),
                     ("= صافي الربح", pl.NetProfit),
                 })
        {
            ws.Cell(row, 1).Value = label;
            SetMoney(ws.Cell(row, 2), value);
            if (label.StartsWith('='))
                ws.Range(row, 1, row, 2).Style.Font.Bold = true;
            row++;
        }

        return row + 1;
    }

    private static int WritePlComparisonSummary(
        IXLWorksheet ws, int row, ProfitAndLossResultDto current, ProfitAndLossResultDto prior, int cols)
    {
        ws.Cell(row, 1).Value = "ملخص المقارنة";
        ws.Cell(row, 1).Style.Font.Bold = true;
        row++;

        WriteHeaders(ws, row, ["البند", "الحالي", "السابق", "الفرق", "التغير %", "", "", ""]);
        var hr = row++;
        foreach (var metric in ComparisonMetrics(current, prior))
        {
            ws.Cell(row, 1).Value = metric.Label;
            SetMoney(ws.Cell(row, 2), metric.Current);
            SetMoney(ws.Cell(row, 3), metric.Prior);
            SetMoney(ws.Cell(row, 4), metric.Current - metric.Prior);
            ws.Cell(row, 5).Value = FormatVariancePercent(metric.Current, metric.Prior);
            row++;
        }

        BorderRow(ws, hr, cols);
        return row;
    }

    private static decimal SumSection(ProfitAndLossResultDto pl, string section) =>
        pl.Lines.Where(l => l.Section == section).Sum(l => l.Amount);

    private static IEnumerable<(string Label, decimal Current, decimal Prior)> ComparisonMetrics(
        ProfitAndLossResultDto current, ProfitAndLossResultDto prior)
    {
        yield return ("إجمالي الإيرادات", current.TotalRevenue, prior.TotalRevenue);
        yield return ("تكلفة البضاعة", SumSection(current, "تكلفة البضاعة"), SumSection(prior, "تكلفة البضاعة"));
        yield return (
            "إجمالي الربح",
            current.TotalRevenue - SumSection(current, "تكلفة البضاعة"),
            prior.TotalRevenue - SumSection(prior, "تكلفة البضاعة"));
        yield return ("مصروفات تشغيلية", SumSection(current, "المصروفات"), SumSection(prior, "المصروفات"));
        yield return ("صافي الربح", current.NetProfit, prior.NetProfit);
    }

    private static IEnumerable<PlComparisonRow> MergePlLines(ProfitAndLossResultDto current, ProfitAndLossResultDto prior)
    {
        var cur = current.Lines.ToDictionary(l => (l.Section, l.AccountId));
        var prv = prior.Lines.ToDictionary(l => (l.Section, l.AccountId));
        var keys = cur.Keys.Union(prv.Keys)
            .OrderBy(k => Array.IndexOf(PlSectionOrder, k.Section) is var i and >= 0 ? i : 99)
            .ThenBy(k => cur.TryGetValue(k, out var c) ? c.AccountCode : prv[k].AccountCode);

        foreach (var key in keys)
        {
            cur.TryGetValue(key, out var cLine);
            prv.TryGetValue(key, out var pLine);
            yield return new PlComparisonRow(
                key.Section,
                cLine?.AccountCode ?? pLine!.AccountCode,
                cLine?.AccountName ?? pLine!.AccountName,
                cLine?.Amount ?? 0m,
                pLine?.Amount ?? 0m);
        }
    }

    private static string FormatVariancePercent(decimal current, decimal prior)
    {
        if (!AccountingPeriodHelper.ShowVariancePercent(current, prior))
            return "—";
        var pct = AccountingPeriodHelper.VariancePercent(current, prior);
        var sign = pct > 0 ? "+" : "";
        return $"{sign}{pct.ToString("N1", N2)}%";
    }

    private sealed record PlComparisonRow(
        string Section, string AccountCode, string AccountName, decimal Current, decimal Prior);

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
