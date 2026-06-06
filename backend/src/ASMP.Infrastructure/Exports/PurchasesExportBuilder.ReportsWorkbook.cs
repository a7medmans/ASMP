using System.Globalization;
using System.Text;
using ASMP.Application.Modules.Purchases.Dtos;
using ASMP.Application.Modules.Reports.Dtos;
using ASMP.Application.Modules.Sales.Dtos;
using ClosedXML.Excel;

namespace ASMP.Infrastructure.Exports;

internal sealed partial class PurchasesExportBuilder
{
    public byte[] BuildReportsPurchasesWorkbook(PurchaseReportWorkbookPackageDto package)
    {
        using var wb = new XLWorkbook();
        var chartSpecs = new List<ReportSheetChartSpec>();
        BuildPurchaseReportCoverSheet(wb, package);
        BuildPurchaseReportDetailSheet(wb, package);
        BuildPurchaseReportInvoicesSheet(wb, package);
        BuildPurchaseReportPaymentsSheet(wb, package);
        BuildPurchaseReportCategorySheet(wb, package);
        var topChart = BuildPurchaseReportTopProductsSheet(wb, package);
        if (topChart != null) chartSpecs.Add(topChart);
        BuildPurchaseReportTopSuppliersSheet(wb, package);
        var trendChart = BuildPurchaseReportTrendSheet(wb, package);
        if (trendChart != null) chartSpecs.Add(trendChart);
        BuildPurchaseReportPaymentMethodsSheet(wb, package);
        BuildPurchaseReportReturnsSheet(wb, package);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return SalesReportWorkbookChartInjector.Inject(ms.ToArray(), chartSpecs);
    }

    public byte[] BuildReportsPurchasesPdfHtml(PurchaseReportWorkbookPackageDto package)
    {
        var bundle = package.Bundle;
        var analytics = package.Analytics;
        var ctx = package.Context;
        var lineSummary = PurchaseLineSummary.FromLines(bundle.Lines);
        var period = FormatPeriod(bundle.DateFrom, bundle.DateTo);
        var exportedAt = ctx.ExportedAtLocal.ToString("yyyy-MM-dd HH:mm", N2);

        var sb = new StringBuilder();
        sb.Append("""
            <!DOCTYPE html><html dir="rtl" lang="ar"><head><meta charset="utf-8"/>
            <title>تقرير المشتريات التفصيلي</title>
            <style>
            body{font-family:Tahoma,sans-serif;padding:24px;color:#111;font-size:12px}
            h1,h2{margin:0 0 10px;font-size:18px}
            h2{font-size:15px;margin-top:24px}
            .section{page-break-inside:avoid;margin-bottom:20px}
            .page-break{page-break-before:always}
            .meta{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:6px 16px;margin:12px 0;font-size:13px}
            .meta b{color:#222}
            .kpi{display:grid;grid-template-columns:repeat(4,1fr);gap:8px;margin:12px 0}
            .card{border:1px solid #ddd;border-radius:8px;padding:10px;background:#fafafa}
            .card b{display:block;font-size:11px;color:#666}.card span{font-size:14px;font-weight:700}
            table{width:100%;border-collapse:collapse;font-size:11px;margin-top:8px}
            th,td{border:1px solid #bbb;padding:5px;text-align:right;vertical-align:top}
            th{background:#e8eef7;font-weight:700}
            .num{direction:ltr;text-align:left;white-space:nowrap}
            .summary-box{margin-top:12px;border:1px solid #ddd;border-radius:8px;padding:12px;background:#fff7e6}
            .note{color:#666;font-size:11px;margin:8px 0}
            @media print{body{padding:12px} thead{display:table-header-group}}
            </style></head><body>
            """);

        if (!string.IsNullOrWhiteSpace(ctx.LogoUrl))
            sb.Append($"<p><img src=\"{Enc(ctx.LogoUrl)}\" alt=\"logo\" style=\"max-height:48px\"/></p>");

        sb.Append($"<h1>{Enc(ctx.ReportTitle)}</h1>");
        sb.Append("<div class=\"meta section\">");
        sb.Append($"<div><b>اسم المؤسسة:</b> {Enc(ctx.OrganizationName)}</div>");
        sb.Append($"<div><b>الفترة:</b> {Enc(period)}</div>");
        sb.Append($"<div><b>الفرع:</b> {Enc(bundle.BranchName)}</div>");
        sb.Append($"<div><b>تاريخ التصدير:</b> {Enc(exportedAt)}</div>");
        sb.Append($"<div><b>المستخدم:</b> {Enc(ctx.ExportedByUsername ?? "—")}</div>");
        sb.Append($"<div><b>التجميع:</b> {Enc(package.TrendGroupByLabel)}</div>");
        if (!string.IsNullOrWhiteSpace(package.ActiveFilterNote))
            sb.Append($"<div><b>ملاحظة:</b> {Enc(package.ActiveFilterNote)}</div>");
        sb.Append("</div>");

        sb.Append("<div class=\"kpi section\">");
        AppendSummaryCard(sb, "صافي المشتريات", analytics.TotalNet);
        AppendSummaryCard(sb, "المرتجعات", analytics.TotalReturns);
        AppendSummaryCard(sb, "عدد الفواتير", analytics.TotalInvoices);
        AppendSummaryCard(sb, "إجمالي البنود", lineSummary.LineCount);
        sb.Append("</div>");

        AppendPdfSectionTitle(sb, "التفصيل — بنود المشتريات");
        AppendPdfTableHeaders(sb, "التاريخ", "رقم الفاتورة", "المورد", "فئة المنتج", "الصنف",
            "الكمية", "تكلفة الوحدة", "قبل الضريبة", "الضريبة", "الإجمالي");
        if (bundle.Lines.Count == 0)
            sb.Append("<tr><td colspan=\"10\">لا توجد بيانات</td></tr>");
        else
        {
            foreach (var line in bundle.Lines.OrderBy(l => l.InvoiceDate).ThenBy(l => l.InvoiceNumber).ThenBy(l => l.LineNumber))
            {
                sb.Append("<tr>")
                    .Append(Td(line.InvoiceDate.ToString("yyyy-MM-dd", N2)))
                    .Append(Td(line.InvoiceNumber)).Append(Td(line.SupplierName)).Append(Td(line.CategoryName))
                    .Append(Td(line.ProductName)).Append(TdNum(line.Quantity, 2))
                    .Append(TdNum(line.UnitCost)).Append(TdNum(line.LineSubtotal))
                    .Append(TdNum(line.TaxAmount)).Append(TdNum(line.LineTotal)).Append("</tr>");
            }
        }
        sb.Append("</tbody></table>");
        AppendPurchaseLineSummaryBox(sb, lineSummary);

        sb.Append("<div class=\"page-break\"></div>");
        AppendPdfSectionTitle(sb, "الفواتير");
        AppendPdfTableHeaders(sb, "رقم الفاتورة", "التاريخ", "المورد", "قبل الضريبة", "ضريبة", "الإجمالي", "مدفوع", "متبقي", "حالة الدفع");
        foreach (var i in bundle.Invoices)
        {
            sb.Append("<tr>")
                .Append(Td(i.InvoiceNumber)).Append(Td(i.InvoiceDate)).Append(Td(i.SupplierName))
                .Append(TdNum(i.Subtotal)).Append(TdNum(i.TaxAmount)).Append(TdNum(i.GrandTotal))
                .Append(TdNum(i.PaidAmount)).Append(TdNum(i.BalanceDue))
                .Append(Td(i.PaymentStatusLabel)).Append("</tr>");
        }
        sb.Append("</tbody></table>");

        AppendPdfSectionTitle(sb, "المدفوعات للموردين");
        AppendPdfTableHeaders(sb, "رقم الدفع", "التاريخ", "الفاتورة", "المورد", "الطريقة", "المبلغ", "المرجع");
        foreach (var p in bundle.Payments)
        {
            sb.Append("<tr>")
                .Append(Td(p.PaymentNumber)).Append(Td(p.PaymentDate)).Append(Td(p.InvoiceNumber))
                .Append(Td(p.SupplierName)).Append(Td(p.MethodName)).Append(TdNum(p.Amount))
                .Append(Td(p.ReferenceNumber)).Append("</tr>");
        }
        sb.Append("</tbody></table>");

        AppendPdfSectionTitle(sb, "المشتريات حسب الفئة");
        AppendPdfTableHeaders(sb, "الفئة", "الإنفاق", "الكمية", "عدد الأسطر");
        var categories = analytics.PurchasesByCategory ?? [];
        foreach (var c in categories)
        {
            sb.Append("<tr>")
                .Append(Td(c.CategoryName)).Append(TdNum(c.Spend)).Append(TdNum(c.Quantity, 2))
                .Append(Td(c.LineCount)).Append("</tr>");
        }
        sb.Append("</tbody></table>");

        AppendPdfSectionTitle(sb, "أفضل المنتجات");
        AppendPdfTableHeaders(sb, "#", "المنتج", "الكمية", "الإنفاق");
        var rank = 1;
        foreach (var p in analytics.TopProducts)
        {
            sb.Append("<tr>").Append(Td(rank++)).Append(Td(p.Name))
                .Append(TdNum(p.Quantity, 2)).Append(TdNum(p.Spend)).Append("</tr>");
        }
        sb.Append("</tbody></table>");

        AppendPdfSectionTitle(sb, "أفضل الموردين");
        AppendPdfTableHeaders(sb, "#", "المورد", "الإنفاق", "عدد الفواتير");
        rank = 1;
        foreach (var s in analytics.TopSuppliers)
        {
            sb.Append("<tr>").Append(Td(rank++)).Append(Td(s.Name))
                .Append(TdNum(s.Spend)).Append(Td(s.InvoiceCount)).Append("</tr>");
        }
        sb.Append("</tbody></table>");

        AppendPdfSectionTitle(sb, $"اتجاه المشتريات ({package.TrendGroupByLabel})");
        AppendPdfTableHeaders(sb, "التاريخ", "صافي المشتريات", "مرتجعات", "عدد الفواتير");
        foreach (var t in analytics.Trend)
        {
            sb.Append("<tr>")
                .Append(Td(t.Date)).Append(TdNum(t.NetPurchases)).Append(TdNum(t.Returns))
                .Append(Td(t.InvoiceCount)).Append("</tr>");
        }
        sb.Append("</tbody></table>");

        AppendPdfSectionTitle(sb, "طرق الدفع");
        AppendPdfTableHeaders(sb, "الطريقة", "المبلغ", "عدد العمليات");
        foreach (var m in analytics.PaymentMethods)
        {
            sb.Append("<tr>")
                .Append(Td(m.MethodName)).Append(TdNum(m.Amount)).Append(Td(m.Count)).Append("</tr>");
        }
        sb.Append("</tbody></table>");

        AppendPdfSectionTitle(sb, "المرتجعات");
        AppendPdfTableHeaders(sb, "رقم المرتجع", "التاريخ", "الفاتورة", "المورد", "المبلغ", "السبب");
        foreach (var ret in bundle.Returns)
        {
            sb.Append("<tr>")
                .Append(Td(ret.ReturnNumber)).Append(Td(ret.ReturnDate)).Append(Td(ret.InvoiceNumber))
                .Append(Td(ret.SupplierName)).Append(TdNum(ret.GrandTotal)).Append(Td(ret.Reason))
                .Append("</tr>");
        }
        sb.Append("</tbody></table>");

        if (bundle.TotalMatched > bundle.ExportedCount)
        {
            sb.Append("<p class=\"note\">");
            sb.Append($"معروض {bundle.ExportedCount} فاتورة من {bundle.TotalMatched} مطابقة للفلتر (حد أقصى 5000).");
            sb.Append("</p>");
        }

        sb.Append("<script>window.print()</script></body></html>");
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static void BuildPurchaseReportCoverSheet(XLWorkbook wb, PurchaseReportWorkbookPackageDto package)
    {
        var ws = wb.Worksheets.Add("ملخص المشتريات");
        ws.RightToLeft = true;
        var bundle = package.Bundle;
        var analytics = package.Analytics;
        var ctx = package.Context;
        var lineSummary = PurchaseLineSummary.FromLines(bundle.Lines);
        var period = FormatPeriod(bundle.DateFrom, bundle.DateTo);
        var exportedAt = ctx.ExportedAtLocal.ToString("yyyy-MM-dd HH:mm", N2);

        ws.Cell(1, 1).Value = ctx.ReportTitle;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 16;
        ws.Range(1, 1, 1, 4).Merge();

        var r = 3;
        WritePurchaseMetaRow(ws, ref r, "اسم المؤسسة", ctx.OrganizationName);
        WritePurchaseMetaRow(ws, ref r, "الفترة", period);
        WritePurchaseMetaRow(ws, ref r, "الفرع", bundle.BranchName);
        WritePurchaseMetaRow(ws, ref r, "تاريخ التصدير", exportedAt);
        WritePurchaseMetaRow(ws, ref r, "المستخدم", ctx.ExportedByUsername ?? "—");
        WritePurchaseMetaRow(ws, ref r, "التجميع", package.TrendGroupByLabel);
        if (!string.IsNullOrWhiteSpace(package.ActiveFilterNote))
            WritePurchaseMetaRow(ws, ref r, "ملاحظة", package.ActiveFilterNote);

        r += 2;
        ws.Cell(r, 1).Value = "مؤشرات الفترة";
        ws.Cell(r, 1).Style.Font.Bold = true;
        r++;

        var kpis = new (string Label, decimal Value, bool IsCount)[]
        {
            ("صافي المشتريات", analytics.TotalNet, false),
            ("المرتجعات", analytics.TotalReturns, false),
            ("عدد الفواتير (تحليلات)", analytics.TotalInvoices, true),
            ("عدد الفواتير (مُصدَّرة)", bundle.ExportedCount, true),
            ("عدد البنود", lineSummary.LineCount, true),
            ("إجمالي الكميات", lineSummary.TotalQuantity, false),
            ("إجمالي قبل الضريبة", lineSummary.TotalBeforeTax, false),
            ("إجمالي الضريبة", lineSummary.TotalTax, false),
            ("إجمالي المشتريات", lineSummary.TotalSpend, false),
        };

        ws.Cell(r, 1).Value = "المؤشر";
        ws.Cell(r, 2).Value = "القيمة";
        ws.Range(r, 1, r, 2).Style.Font.Bold = true;
        r++;

        foreach (var (label, value, isCount) in kpis)
        {
            ws.Cell(r, 1).Value = label;
            ws.Cell(r, 2).Value = value;
            ws.Cell(r, 2).Style.NumberFormat.Format = isCount ? "0" : "#,##0.00";
            r++;
        }

        if (bundle.TotalMatched > bundle.ExportedCount)
        {
            r++;
            ws.Cell(r, 1).Value =
                $"معروض {bundle.ExportedCount} فاتورة من {bundle.TotalMatched} (حد أقصى 5000).";
            ws.Cell(r, 1).Style.Font.Italic = true;
        }

        ws.Columns().AdjustToContents();
    }

    private static void BuildPurchaseReportDetailSheet(XLWorkbook wb, PurchaseReportWorkbookPackageDto package)
    {
        var bundle = package.Bundle;
        const int colCount = 10;
        var ws = wb.Worksheets.Add("التفصيل");
        ws.RightToLeft = true;

        var headerRow = WritePurchaseSheetBanner(ws, package, colCount);
        WritePurchaseHeaderRowAt(ws,
        [
            "التاريخ", "رقم الفاتورة", "المورد", "فئة المنتج", "الصنف",
            "الكمية", "تكلفة الوحدة", "قبل الضريبة", "الضريبة", "الإجمالي",
        ], headerRow);

        var row = headerRow + 1;
        var firstDataRow = row;
        foreach (var line in bundle.Lines.OrderBy(l => l.InvoiceDate).ThenBy(l => l.InvoiceNumber).ThenBy(l => l.LineNumber))
        {
            var c = 1;
            ws.Cell(row, c++).Value = line.InvoiceDate.ToString("yyyy-MM-dd", N2);
            ws.Cell(row, c++).Value = line.InvoiceNumber;
            ws.Cell(row, c++).Value = line.SupplierName;
            ws.Cell(row, c++).Value = line.CategoryName ?? "";
            ws.Cell(row, c++).Value = line.ProductName;
            ws.Cell(row, c++).Value = line.Quantity;
            ws.Cell(row, c - 1).Style.NumberFormat.Format = "#,##0.##";
            SetMoney(ws.Cell(row, c++), line.UnitCost);
            SetMoney(ws.Cell(row, c++), line.LineSubtotal);
            SetMoney(ws.Cell(row, c++), line.TaxAmount);
            SetMoney(ws.Cell(row, c++), line.LineTotal);
            ApplyPurchaseDataRowBorder(ws, row, colCount);
            row++;
        }

        var lastDataRow = Math.Max(firstDataRow, row - 1);
        if (bundle.Lines.Count == 0)
        {
            ws.Cell(firstDataRow, 1).Value = "لا توجد بيانات للفترة المحددة";
            ws.Range(firstDataRow, 1, firstDataRow, colCount).Merge();
        }

        AppendPurchaseLineSummaryFooter(ws, ref row, colCount, PurchaseLineSummary.FromLines(bundle.Lines));

        if (bundle.Lines.Count > 0)
        {
            ws.Range(headerRow, 1, lastDataRow, colCount).SetAutoFilter();
            ws.SheetView.FreezeRows(headerRow);
        }

        FinalizePurchaseDataSheet(ws, headerRow, colCount);
    }

    private static void BuildPurchaseReportInvoicesSheet(XLWorkbook wb, PurchaseReportWorkbookPackageDto package)
    {
        const int colCount = 9;
        var ws = wb.Worksheets.Add("الفواتير");
        ws.RightToLeft = true;
        var headerRow = WritePurchaseSheetBanner(ws, package, colCount);
        WritePurchaseHeaderRowAt(ws,
        [
            "رقم الفاتورة", "التاريخ", "المورد", "قبل الضريبة", "ضريبة",
            "الإجمالي", "مدفوع", "متبقي", "حالة الدفع",
        ], headerRow);

        var r = headerRow + 1;
        foreach (var i in package.Bundle.Invoices)
        {
            var c = 1;
            ws.Cell(r, c++).Value = i.InvoiceNumber;
            ws.Cell(r, c++).Value = i.InvoiceDate.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, c++).Value = i.SupplierName;
            SetMoney(ws.Cell(r, c++), i.Subtotal);
            SetMoney(ws.Cell(r, c++), i.TaxAmount);
            SetMoney(ws.Cell(r, c++), i.GrandTotal);
            SetMoney(ws.Cell(r, c++), i.PaidAmount);
            SetMoney(ws.Cell(r, c++), i.BalanceDue);
            ws.Cell(r, c++).Value = i.PaymentStatusLabel;
            ApplyPurchaseDataRowBorder(ws, r, colCount);
            r++;
        }

        if (package.Bundle.Invoices.Count == 0)
        {
            ws.Cell(headerRow + 1, 1).Value = "لا توجد فواتير";
            ws.Range(headerRow + 1, 1, headerRow + 1, colCount).Merge();
        }
        else
            ws.Range(headerRow, 1, r - 1, colCount).SetAutoFilter();

        FinalizePurchaseDataSheet(ws, headerRow, colCount);
    }

    private static void BuildPurchaseReportPaymentsSheet(XLWorkbook wb, PurchaseReportWorkbookPackageDto package)
    {
        const int colCount = 7;
        var ws = wb.Worksheets.Add("المدفوعات");
        ws.RightToLeft = true;
        var headerRow = WritePurchaseSheetBanner(ws, package, colCount);
        WritePurchaseHeaderRowAt(ws, ["رقم الدفع", "تاريخ الدفع", "رقم الفاتورة", "المورد", "طريقة الدفع", "المبلغ", "المرجع"], headerRow);

        var r = headerRow + 1;
        foreach (var p in package.Bundle.Payments)
        {
            ws.Cell(r, 1).Value = p.PaymentNumber;
            ws.Cell(r, 2).Value = p.PaymentDate.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, 3).Value = p.InvoiceNumber;
            ws.Cell(r, 4).Value = p.SupplierName;
            ws.Cell(r, 5).Value = p.MethodName;
            SetMoney(ws.Cell(r, 6), p.Amount);
            ws.Cell(r, 7).Value = p.ReferenceNumber ?? "";
            ApplyPurchaseDataRowBorder(ws, r, colCount);
            r++;
        }

        if (package.Bundle.Payments.Count == 0)
        {
            ws.Cell(headerRow + 1, 1).Value = "لا توجد مدفوعات";
            ws.Range(headerRow + 1, 1, headerRow + 1, colCount).Merge();
        }
        else
            ws.Range(headerRow, 1, r - 1, colCount).SetAutoFilter();

        FinalizePurchaseDataSheet(ws, headerRow, colCount);
    }

    private static void BuildPurchaseReportCategorySheet(XLWorkbook wb, PurchaseReportWorkbookPackageDto package)
    {
        const int colCount = 4;
        var ws = wb.Worksheets.Add("حسب الفئة");
        ws.RightToLeft = true;
        var headerRow = WritePurchaseSheetBanner(ws, package, colCount);
        WritePurchaseHeaderRowAt(ws, ["الفئة", "الإنفاق", "الكمية", "عدد الأسطر"], headerRow);

        var categories = package.Analytics.PurchasesByCategory ?? [];
        var r = headerRow + 1;
        foreach (var c in categories)
        {
            ws.Cell(r, 1).Value = c.CategoryName;
            SetMoney(ws.Cell(r, 2), c.Spend);
            ws.Cell(r, 3).Value = c.Quantity;
            ws.Cell(r, 3).Style.NumberFormat.Format = "#,##0.##";
            ws.Cell(r, 4).Value = c.LineCount;
            ApplyPurchaseDataRowBorder(ws, r, colCount);
            r++;
        }

        if (categories.Count == 0)
        {
            ws.Cell(headerRow + 1, 1).Value = "لا توجد بيانات";
            ws.Range(headerRow + 1, 1, headerRow + 1, colCount).Merge();
        }
        else
        {
            ws.Cell(r, 1).Value = "الإجمالي";
            SetMoney(ws.Cell(r, 2), categories.Sum(x => x.Spend));
            ws.Cell(r, 3).Value = categories.Sum(x => x.Quantity);
            ws.Cell(r, 3).Style.NumberFormat.Format = "#,##0.##";
            ws.Cell(r, 4).Value = categories.Sum(x => x.LineCount);
            ws.Range(r, 1, r, colCount).Style.Font.Bold = true;
            ws.Range(r, 1, r, colCount).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFF7E6");
            ws.Range(headerRow, 1, r, colCount).SetAutoFilter();
            r++;
        }

        FinalizePurchaseDataSheet(ws, headerRow, colCount);
    }

    private static ReportSheetChartSpec? BuildPurchaseReportTopProductsSheet(XLWorkbook wb, PurchaseReportWorkbookPackageDto package)
    {
        const int colCount = 4;
        var ws = wb.Worksheets.Add("أفضل المنتجات");
        ws.RightToLeft = true;
        var headerRow = WritePurchaseSheetBanner(ws, package, colCount);
        WritePurchaseHeaderRowAt(ws, ["#", "المنتج", "الكمية", "الإنفاق"], headerRow);

        var r = headerRow + 1;
        var firstDataRow = r;
        var rank = 1;
        foreach (var p in package.Analytics.TopProducts)
        {
            ws.Cell(r, 1).Value = rank++;
            ws.Cell(r, 2).Value = p.Name;
            ws.Cell(r, 3).Value = p.Quantity;
            ws.Cell(r, 3).Style.NumberFormat.Format = "#,##0.##";
            SetMoney(ws.Cell(r, 4), p.Spend);
            ApplyPurchaseDataRowBorder(ws, r, colCount);
            r++;
        }

        ReportSheetChartSpec? chart = null;
        if (package.Analytics.TopProducts.Count == 0)
        {
            ws.Cell(headerRow + 1, 1).Value = "لا توجد بيانات";
            ws.Range(headerRow + 1, 1, headerRow + 1, colCount).Merge();
        }
        else
        {
            ws.Range(headerRow, 1, r - 1, colCount).SetAutoFilter();
            chart = new ReportSheetChartSpec(
                ws.Name,
                ReportChartKind.Pie,
                firstDataRow,
                r - 1,
                CategoryColumn: 2,
                ValueColumn: 4,
                "توزيع الإنفاق — أفضل المنتجات");
        }

        FinalizePurchaseDataSheet(ws, headerRow, colCount);
        return chart;
    }

    private static void BuildPurchaseReportTopSuppliersSheet(XLWorkbook wb, PurchaseReportWorkbookPackageDto package)
    {
        const int colCount = 4;
        var ws = wb.Worksheets.Add("أفضل الموردين");
        ws.RightToLeft = true;
        var headerRow = WritePurchaseSheetBanner(ws, package, colCount);
        WritePurchaseHeaderRowAt(ws, ["#", "المورد", "الإنفاق", "عدد الفواتير"], headerRow);

        var r = headerRow + 1;
        var rank = 1;
        foreach (var s in package.Analytics.TopSuppliers)
        {
            ws.Cell(r, 1).Value = rank++;
            ws.Cell(r, 2).Value = s.Name;
            SetMoney(ws.Cell(r, 3), s.Spend);
            ws.Cell(r, 4).Value = s.InvoiceCount;
            ApplyPurchaseDataRowBorder(ws, r, colCount);
            r++;
        }

        if (package.Analytics.TopSuppliers.Count == 0)
        {
            ws.Cell(headerRow + 1, 1).Value = "لا توجد بيانات";
            ws.Range(headerRow + 1, 1, headerRow + 1, colCount).Merge();
        }
        else
            ws.Range(headerRow, 1, r - 1, colCount).SetAutoFilter();

        FinalizePurchaseDataSheet(ws, headerRow, colCount);
    }

    private static ReportSheetChartSpec? BuildPurchaseReportTrendSheet(XLWorkbook wb, PurchaseReportWorkbookPackageDto package)
    {
        const int colCount = 4;
        var ws = wb.Worksheets.Add("اتجاه المشتريات");
        ws.RightToLeft = true;
        var headerRow = WritePurchaseSheetBanner(ws, package, colCount);
        WritePurchaseHeaderRowAt(ws, ["التاريخ", "صافي المشتريات", "مرتجعات", "عدد الفواتير"], headerRow);

        var r = headerRow + 1;
        var firstDataRow = r;
        foreach (var t in package.Analytics.Trend)
        {
            ws.Cell(r, 1).Value = t.Date.ToString("yyyy-MM-dd", N2);
            SetMoney(ws.Cell(r, 2), t.NetPurchases);
            SetMoney(ws.Cell(r, 3), t.Returns);
            ws.Cell(r, 4).Value = t.InvoiceCount;
            ApplyPurchaseDataRowBorder(ws, r, colCount);
            r++;
        }

        ReportSheetChartSpec? chart = null;
        if (package.Analytics.Trend.Count == 0)
        {
            ws.Cell(headerRow + 1, 1).Value = "لا توجد بيانات";
            ws.Range(headerRow + 1, 1, headerRow + 1, colCount).Merge();
        }
        else
        {
            ws.Range(headerRow, 1, r - 1, colCount).SetAutoFilter();
            chart = new ReportSheetChartSpec(
                ws.Name,
                ReportChartKind.Line,
                firstDataRow,
                r - 1,
                CategoryColumn: 1,
                ValueColumn: 2,
                "اتجاه صافي المشتريات");
        }

        FinalizePurchaseDataSheet(ws, headerRow, colCount);
        return chart;
    }

    private static void BuildPurchaseReportPaymentMethodsSheet(XLWorkbook wb, PurchaseReportWorkbookPackageDto package)
    {
        const int colCount = 3;
        var ws = wb.Worksheets.Add("طرق الدفع");
        ws.RightToLeft = true;
        var headerRow = WritePurchaseSheetBanner(ws, package, colCount);
        WritePurchaseHeaderRowAt(ws, ["الطريقة", "المبلغ", "عدد العمليات"], headerRow);

        var r = headerRow + 1;
        foreach (var m in package.Analytics.PaymentMethods)
        {
            ws.Cell(r, 1).Value = m.MethodName;
            SetMoney(ws.Cell(r, 2), m.Amount);
            ws.Cell(r, 3).Value = m.Count;
            ApplyPurchaseDataRowBorder(ws, r, colCount);
            r++;
        }

        if (package.Analytics.PaymentMethods.Count == 0)
        {
            ws.Cell(headerRow + 1, 1).Value = "لا توجد بيانات";
            ws.Range(headerRow + 1, 1, headerRow + 1, colCount).Merge();
        }
        else
            ws.Range(headerRow, 1, r - 1, colCount).SetAutoFilter();

        FinalizePurchaseDataSheet(ws, headerRow, colCount);
    }

    private static void BuildPurchaseReportReturnsSheet(XLWorkbook wb, PurchaseReportWorkbookPackageDto package)
    {
        const int colCount = 6;
        var ws = wb.Worksheets.Add("المرتجعات");
        ws.RightToLeft = true;
        var headerRow = WritePurchaseSheetBanner(ws, package, colCount);
        WritePurchaseHeaderRowAt(ws, ["رقم المرتجع", "تاريخ المرتجع", "الفاتورة", "المورد", "المبلغ", "السبب"], headerRow);

        var r = headerRow + 1;
        foreach (var ret in package.Bundle.Returns)
        {
            ws.Cell(r, 1).Value = ret.ReturnNumber;
            ws.Cell(r, 2).Value = ret.ReturnDate.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, 3).Value = ret.InvoiceNumber;
            ws.Cell(r, 4).Value = ret.SupplierName;
            SetMoney(ws.Cell(r, 5), ret.GrandTotal);
            ws.Cell(r, 6).Value = ret.Reason ?? "";
            ApplyPurchaseDataRowBorder(ws, r, colCount);
            r++;
        }

        if (package.Bundle.Returns.Count == 0)
        {
            ws.Cell(headerRow + 1, 1).Value = "لا توجد مرتجعات";
            ws.Range(headerRow + 1, 1, headerRow + 1, colCount).Merge();
        }
        else
            ws.Range(headerRow, 1, r - 1, colCount).SetAutoFilter();

        FinalizePurchaseDataSheet(ws, headerRow, colCount);
    }

    private static int WritePurchaseSheetBanner(IXLWorksheet ws, PurchaseReportWorkbookPackageDto package, int colCount)
    {
        var bundle = package.Bundle;
        var period = FormatPeriod(bundle.DateFrom, bundle.DateTo);
        ws.Cell(1, 1).Value = package.Context.ReportTitle;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Range(1, 1, 1, Math.Min(colCount, 4)).Merge();
        ws.Cell(2, 1).Value = $"{period} · {bundle.BranchName}";
        ws.Cell(2, 1).Style.Font.FontColor = XLColor.FromHtml("#555555");
        if (!string.IsNullOrWhiteSpace(package.ActiveFilterNote))
        {
            ws.Cell(3, 1).Value = package.ActiveFilterNote;
            ws.Cell(3, 1).Style.Font.Italic = true;
            return 5;
        }
        return 4;
    }

    private static void WritePurchaseMetaRow(IXLWorksheet ws, ref int row, string label, string value)
    {
        ws.Cell(row, 1).Value = label;
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 2).Value = value;
        row++;
    }

    private static void WritePurchaseHeaderRowAt(IXLWorksheet ws, string[] headers, int row)
    {
        for (var i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(row, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#E8EEF7");
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }
    }

    private static void ApplyPurchaseDataRowBorder(IXLWorksheet ws, int row, int colCount)
    {
        ws.Range(row, 1, row, colCount).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        ws.Range(row, 1, row, colCount).Style.Border.InsideBorder = XLBorderStyleValues.Thin;
    }

    private static void AppendPurchaseLineSummaryFooter(IXLWorksheet ws, ref int row, int colCount, PurchaseLineSummary summary)
    {
        row += 2;
        var summaryRow = row;
        ws.Cell(row, 1).Value = "ملخص البنود";
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Range(row, 1, row, colCount).Merge();
        row++;

        WritePurchaseSummaryLine(ws, ref row, "عدد الفواتير", summary.InvoiceCount, isCount: true);
        WritePurchaseSummaryLine(ws, ref row, "عدد البنود", summary.LineCount, isCount: true);
        WritePurchaseSummaryLine(ws, ref row, "إجمالي الكميات", summary.TotalQuantity, isQuantity: true);
        WritePurchaseSummaryLine(ws, ref row, "إجمالي قبل الضريبة", summary.TotalBeforeTax);
        WritePurchaseSummaryLine(ws, ref row, "إجمالي الضريبة", summary.TotalTax);
        WritePurchaseSummaryLine(ws, ref row, "إجمالي المشتريات", summary.TotalSpend);

        ws.Range(summaryRow, 1, row - 1, colCount).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFF7E6");
        ws.Range(summaryRow, 1, row - 1, colCount).Style.Font.Bold = true;
    }

    private static void FinalizePurchaseDataSheet(IXLWorksheet ws, int headerRow, int colCount)
    {
        ws.Columns(1, colCount).AdjustToContents();
        ws.SheetView.FreezeRows(headerRow);
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.SetRowsToRepeatAtTop(headerRow, headerRow);
    }

    private static void WritePurchaseSummaryLine(
        IXLWorksheet ws, ref int row, string label, decimal value, bool isCount = false, bool isQuantity = false)
    {
        ws.Cell(row, 1).Value = label;
        ws.Cell(row, 2).Value = value;
        ws.Cell(row, 2).Style.NumberFormat.Format = isCount ? "0" : isQuantity ? "#,##0.##" : "#,##0.00";
        ws.Range(row, 1, row, 2).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        row++;
    }

    private static void WritePurchaseSummaryLine(IXLWorksheet ws, ref int row, string label, int value, bool isCount = false) =>
        WritePurchaseSummaryLine(ws, ref row, label, (decimal)value, isCount);

    private sealed record PurchaseLineSummary(
        int InvoiceCount,
        int LineCount,
        decimal TotalQuantity,
        decimal TotalBeforeTax,
        decimal TotalTax,
        decimal TotalSpend)
    {
        public static PurchaseLineSummary FromLines(IReadOnlyList<PurchaseInvoiceExportLineDto> lines) => new(
            lines.Select(l => l.InvoiceNumber).Distinct().Count(),
            lines.Count,
            lines.Sum(l => l.Quantity),
            lines.Sum(l => l.LineSubtotal),
            lines.Sum(l => l.TaxAmount),
            lines.Sum(l => l.LineTotal));
    }

    private static void AppendPdfSectionTitle(StringBuilder sb, string title) =>
        sb.Append("<div class=\"section page-break\"><h2>").Append(Enc(title)).Append("</h2>");

    private static void AppendPdfTableHeaders(StringBuilder sb, params string[] headers)
    {
        sb.Append("<table><thead><tr>");
        foreach (var h in headers)
            sb.Append("<th>").Append(Enc(h)).Append("</th>");
        sb.Append("</tr></thead><tbody>");
    }

    private static void AppendPurchaseLineSummaryBox(StringBuilder sb, PurchaseLineSummary summary)
    {
        sb.Append("<div class=\"summary-box\"><b>ملخص البنود</b><div class=\"meta\">");
        AppendSummaryHtml(sb, "عدد الفواتير", summary.InvoiceCount.ToString(CultureInfo.InvariantCulture));
        AppendSummaryHtml(sb, "عدد البنود", summary.LineCount.ToString(CultureInfo.InvariantCulture));
        AppendSummaryHtml(sb, "إجمالي المشتريات", summary.TotalSpend.ToString("N2", N2));
        sb.Append("</div></div></div>");
    }

    private static void AppendSummaryHtml(StringBuilder sb, string label, string value) =>
        sb.Append("<div><b>").Append(Enc(label)).Append(":</b> <span class=\"num\">").Append(value).Append("</span></div>");

    private static string Enc(string? v) => System.Net.WebUtility.HtmlEncode(v ?? "—");
}
