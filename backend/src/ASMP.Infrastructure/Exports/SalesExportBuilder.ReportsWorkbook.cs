using System.Globalization;
using System.Text;
using ASMP.Application.Modules.Reports.Dtos;
using ASMP.Application.Modules.Sales.Dtos;
using ClosedXML.Excel;

namespace ASMP.Infrastructure.Exports;

internal sealed partial class SalesExportBuilder
{
    public byte[] BuildReportsSalesWorkbook(SalesReportWorkbookPackageDto package)
    {
        using var wb = new XLWorkbook();
        var chartSpecs = new List<ReportSheetChartSpec>();
        BuildReportCoverSheet(wb, package);
        BuildReportDetailSheet(wb, package);
        BuildReportInvoicesShortSheet(wb, package);
        BuildReportPaymentsSheet(wb, package);
        BuildReportCategorySheet(wb, package);
        var topChart = BuildReportTopProductsSheet(wb, package);
        if (topChart != null) chartSpecs.Add(topChart);
        var trendChart = BuildReportTrendSheet(wb, package);
        if (trendChart != null) chartSpecs.Add(trendChart);
        BuildReportPaymentGroupsSheet(wb, package);
        BuildReportReturnsSheet(wb, package);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return SalesReportWorkbookChartInjector.Inject(ms.ToArray(), chartSpecs);
    }

    public byte[] BuildReportsSalesPdfHtml(SalesReportWorkbookPackageDto package)
    {
        var bundle = package.Bundle;
        var analytics = package.Analytics;
        var ctx = package.Context;
        var lineSummary = DetailedLineSummary.FromLines(bundle.Lines);
        var period = FormatPeriod(bundle.DateFrom, bundle.DateTo);
        var exportedAt = ctx.ExportedAtLocal.ToString("yyyy-MM-dd HH:mm", N2);

        var sb = new StringBuilder();
        sb.Append("""
            <!DOCTYPE html><html dir="rtl" lang="ar"><head><meta charset="utf-8"/>
            <title>تقرير المبيعات التفصيلي</title>
            <style>
            body{font-family:Tahoma,sans-serif;padding:24px;color:#111;font-size:12px}
            h1,h2{margin:0 0 10px;font-size:18px}
            h2{font-size:15px;margin-top:24px;page-break-before:auto}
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
        AppendSummaryCard(sb, "صافي المبيعات", analytics.TotalNet);
        AppendSummaryCard(sb, "المرتجعات", analytics.TotalReturns);
        AppendSummaryCard(sb, "عدد الفواتير", analytics.TotalInvoices);
        AppendSummaryCard(sb, "إجمالي البنود", lineSummary.LineCount);
        sb.Append("</div>");

        AppendPdfSectionTitle(sb, "التفصيل — بنود المبيعات");
        AppendPdfTableHeaders(sb, "التاريخ", "رقم الفاتورة", "العميل", "فئة المنتج", "الصنف / الخدمة",
            "الكمية", "سعر الوحدة", "الخصم", "قبل الضريبة", "الضريبة", "الإجمالي");
        if (bundle.Lines.Count == 0)
            sb.Append("<tr><td colspan=\"11\">لا توجد بيانات</td></tr>");
        else
        {
            foreach (var line in bundle.Lines.OrderBy(l => l.InvoiceDate).ThenBy(l => l.InvoiceNumber).ThenBy(l => l.LineNumber))
            {
                sb.Append("<tr>")
                    .Append(Td(line.InvoiceDate.ToString("yyyy-MM-dd", N2)))
                    .Append(Td(line.InvoiceNumber)).Append(Td(line.CustomerName)).Append(Td(line.CategoryName))
                    .Append(Td(line.Description)).Append(TdNum(line.Quantity, 2))
                    .Append(TdNum(line.UnitPrice)).Append(TdNum(line.DiscountAmount)).Append(TdNum(line.LineSubtotal))
                    .Append(TdNum(line.TaxAmount)).Append(TdNum(line.LineTotal)).Append("</tr>");
            }
        }
        sb.Append("</tbody></table>");
        AppendLineSummaryBox(sb, lineSummary);

        sb.Append("<div class=\"page-break\"></div>");
        AppendPdfSectionTitle(sb, "الفواتير");
        AppendPdfTableHeaders(sb, "رقم الفاتورة", "التاريخ", "العميل", "قبل الضريبة", "خصم", "ضريبة", "الإجمالي", "مدفوع", "متبقي", "حالة الدفع");
        if (bundle.Invoices.Count == 0)
            sb.Append("<tr><td colspan=\"10\">لا توجد فواتير</td></tr>");
        else
        {
            foreach (var i in bundle.Invoices)
            {
                var netExTax = i.Subtotal - i.DiscountAmount;
                sb.Append("<tr>")
                    .Append(Td(i.InvoiceNumber)).Append(Td(i.InvoiceDate)).Append(Td(i.CustomerName))
                    .Append(TdNum(netExTax)).Append(TdNum(i.DiscountAmount)).Append(TdNum(i.TaxAmount))
                    .Append(TdNum(i.GrandTotal)).Append(TdNum(i.PaidAmount)).Append(TdNum(i.BalanceDue))
                    .Append(Td(PaymentStatusLabel(i.PaymentStatus))).Append("</tr>");
            }
        }
        sb.Append("</tbody></table>");

        AppendPdfSectionTitle(sb, "المدفوعات");
        AppendPdfTableHeaders(sb, "رقم الدفع", "التاريخ", "الفاتورة", "العميل", "الطريقة", "المبلغ", "المرجع");
        if (bundle.Payments.Count == 0)
            sb.Append("<tr><td colspan=\"7\">لا توجد مدفوعات</td></tr>");
        else
        {
            foreach (var p in bundle.Payments)
            {
                sb.Append("<tr>")
                    .Append(Td(p.PaymentNumber)).Append(Td(p.PaymentDate)).Append(Td(p.InvoiceNumber))
                    .Append(Td(p.CustomerName)).Append(Td(p.MethodName)).Append(TdNum(p.Amount))
                    .Append(Td(p.ReferenceNumber)).Append("</tr>");
            }
        }
        sb.Append("</tbody></table>");

        AppendPdfSectionTitle(sb, "المبيعات حسب الفئة");
        AppendPdfTableHeaders(sb, "الفئة", "الإيراد", "الكمية", "عدد الأسطر");
        var categories = analytics.SalesByCategory ?? [];
        if (categories.Count == 0)
            sb.Append("<tr><td colspan=\"4\">لا توجد بيانات</td></tr>");
        else
        {
            foreach (var c in categories)
            {
                sb.Append("<tr>")
                    .Append(Td(c.CategoryName)).Append(TdNum(c.Revenue)).Append(TdNum(c.Quantity, 2))
                    .Append(Td(c.LineCount)).Append("</tr>");
            }
            sb.Append("<tr style=\"font-weight:700;background:#fff7e6\">")
                .Append(Td("الإجمالي")).Append(TdNum(categories.Sum(x => x.Revenue)))
                .Append(TdNum(categories.Sum(x => x.Quantity), 2)).Append(Td(categories.Sum(x => x.LineCount)))
                .Append("</tr>");
        }
        sb.Append("</tbody></table>");

        AppendPdfSectionTitle(sb, "أفضل المنتجات");
        AppendPdfTableHeaders(sb, "#", "المنتج", "الكمية", "الإيراد");
        var top = analytics.TopProducts;
        if (top.Count == 0)
            sb.Append("<tr><td colspan=\"4\">لا توجد بيانات</td></tr>");
        else
        {
            var rank = 1;
            foreach (var p in top)
            {
                sb.Append("<tr>").Append(Td(rank++)).Append(Td(p.Name))
                    .Append(TdNum(p.Quantity, 2)).Append(TdNum(p.Revenue)).Append("</tr>");
            }
        }
        sb.Append("</tbody></table>");

        AppendPdfSectionTitle(sb, $"اتجاه المبيعات ({package.TrendGroupByLabel})");
        AppendPdfTableHeaders(sb, "التاريخ", "صافي المبيعات", "مرتجعات", "عدد الفواتير", "نقطة بيع");
        if (analytics.Trend.Count == 0)
            sb.Append("<tr><td colspan=\"5\">لا توجد بيانات</td></tr>");
        else
        {
            foreach (var t in analytics.Trend)
            {
                sb.Append("<tr>")
                    .Append(Td(t.Date)).Append(TdNum(t.NetSales)).Append(TdNum(t.Returns))
                    .Append(Td(t.InvoiceCount)).Append(Td(t.PosCount)).Append("</tr>");
            }
        }
        sb.Append("</tbody></table>");

        AppendPdfSectionTitle(sb, "مجموعات الدفع");
        AppendPdfTableHeaders(sb, "المجموعة", "المبلغ", "عدد العمليات");
        var groups = analytics.PaymentGroups ?? [];
        if (groups.Count == 0)
            sb.Append("<tr><td colspan=\"3\">لا توجد بيانات</td></tr>");
        else
        {
            foreach (var g in groups)
            {
                sb.Append("<tr>")
                    .Append(Td(g.NameAr)).Append(TdNum(g.Amount)).Append(Td(g.Count)).Append("</tr>");
            }
        }
        sb.Append("</tbody></table>");

        AppendPdfSectionTitle(sb, "المرتجعات");
        AppendPdfTableHeaders(sb, "رقم المرتجع", "التاريخ", "الفاتورة", "العميل", "المبلغ", "السبب", "الحالة");
        if (bundle.Returns.Count == 0)
            sb.Append("<tr><td colspan=\"7\">لا توجد مرتجعات</td></tr>");
        else
        {
            foreach (var ret in bundle.Returns)
            {
                sb.Append("<tr>")
                    .Append(Td(ret.ReturnNumber)).Append(Td(ret.ReturnDate)).Append(Td(ret.InvoiceNumber))
                    .Append(Td(ret.CustomerName)).Append(TdNum(ret.GrandTotal)).Append(Td(ret.Reason))
                    .Append(Td(ret.Status == 2 ? "مُرحّل" : "مسودة")).Append("</tr>");
            }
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

    private static void BuildReportCoverSheet(XLWorkbook wb, SalesReportWorkbookPackageDto package)
    {
        var ws = wb.Worksheets.Add("ملخص المبيعات");
        ws.RightToLeft = true;
        var bundle = package.Bundle;
        var analytics = package.Analytics;
        var ctx = package.Context;
        var lineSummary = DetailedLineSummary.FromLines(bundle.Lines);
        var period = FormatPeriod(bundle.DateFrom, bundle.DateTo);
        var exportedAt = ctx.ExportedAtLocal.ToString("yyyy-MM-dd HH:mm", N2);

        ws.Cell(1, 1).Value = ctx.ReportTitle;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 16;
        ws.Range(1, 1, 1, 4).Merge();

        var r = 3;
        WriteMetaRow(ws, ref r, "اسم المؤسسة", ctx.OrganizationName);
        WriteMetaRow(ws, ref r, "الفترة", period);
        WriteMetaRow(ws, ref r, "الفرع", bundle.BranchName);
        WriteMetaRow(ws, ref r, "تاريخ التصدير", exportedAt);
        WriteMetaRow(ws, ref r, "المستخدم", ctx.ExportedByUsername ?? "—");
        WriteMetaRow(ws, ref r, "التجميع", package.TrendGroupByLabel);
        if (!string.IsNullOrWhiteSpace(package.ActiveFilterNote))
            WriteMetaRow(ws, ref r, "ملاحظة", package.ActiveFilterNote);

        r += 2;
        ws.Cell(r, 1).Value = "مؤشرات الفترة";
        ws.Cell(r, 1).Style.Font.Bold = true;
        r++;

        var kpis = new (string Label, decimal Value, bool IsCount)[]
        {
            ("صافي المبيعات", analytics.TotalNet, false),
            ("المرتجعات", analytics.TotalReturns, false),
            ("عدد الفواتير (تحليلات)", analytics.TotalInvoices, true),
            ("عدد الفواتير (مُصدَّرة)", bundle.ExportedCount, true),
            ("عدد البنود", lineSummary.LineCount, true),
            ("إجمالي الكميات", lineSummary.TotalQuantity, false),
            ("إجمالي قبل الضريبة", lineSummary.TotalBeforeTax, false),
            ("إجمالي الضريبة", lineSummary.TotalTax, false),
            ("إجمالي المبيعات", lineSummary.TotalSales, false),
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

        var groups = package.Analytics.PaymentGroups ?? [];
        if (groups.Count > 0)
        {
            r++;
            ws.Cell(r, 1).Value = "مجموعات الدفع";
            ws.Cell(r, 1).Style.Font.Bold = true;
            r++;
            ws.Cell(r, 1).Value = "المجموعة";
            ws.Cell(r, 2).Value = "المبلغ";
            ws.Cell(r, 3).Value = "العمليات";
            ws.Range(r, 1, r, 3).Style.Font.Bold = true;
            r++;
            foreach (var g in groups)
            {
                ws.Cell(r, 1).Value = g.NameAr;
                SetMoney(ws.Cell(r, 2), g.Amount);
                ws.Cell(r, 3).Value = g.Count;
                r++;
            }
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

    private static void BuildReportDetailSheet(XLWorkbook wb, SalesReportWorkbookPackageDto package)
    {
        var bundle = package.Bundle;
        const int colCount = 11;
        var ws = wb.Worksheets.Add("التفصيل");
        ws.RightToLeft = true;

        var headerRow = WriteSheetBanner(ws, package, colCount);
        var headers = new[]
        {
            "التاريخ", "رقم الفاتورة", "العميل", "فئة المنتج", "الصنف / الخدمة",
            "الكمية", "سعر الوحدة", "الخصم", "قبل الضريبة", "الضريبة", "الإجمالي",
        };
        WriteHeaderRowAt(ws, headers, headerRow);

        var row = headerRow + 1;
        var firstDataRow = row;
        foreach (var line in bundle.Lines.OrderBy(l => l.InvoiceDate).ThenBy(l => l.InvoiceNumber).ThenBy(l => l.LineNumber))
        {
            var c = 1;
            ws.Cell(row, c++).Value = line.InvoiceDate.ToString("yyyy-MM-dd", N2);
            ws.Cell(row, c++).Value = line.InvoiceNumber;
            ws.Cell(row, c++).Value = line.CustomerName ?? "";
            ws.Cell(row, c++).Value = line.CategoryName ?? "";
            ws.Cell(row, c++).Value = line.Description;
            ws.Cell(row, c++).Value = line.Quantity;
            ws.Cell(row, c - 1).Style.NumberFormat.Format = "#,##0.##";
            SetMoney(ws.Cell(row, c++), line.UnitPrice);
            SetMoney(ws.Cell(row, c++), line.DiscountAmount);
            SetMoney(ws.Cell(row, c++), line.LineSubtotal);
            SetMoney(ws.Cell(row, c++), line.TaxAmount);
            SetMoney(ws.Cell(row, c++), line.LineTotal);
            ApplyDataRowBorder(ws, row, colCount);
            row++;
        }

        var lastDataRow = Math.Max(firstDataRow, row - 1);
        if (bundle.Lines.Count == 0)
        {
            ws.Cell(firstDataRow, 1).Value = "لا توجد بيانات للفترة المحددة";
            ws.Range(firstDataRow, 1, firstDataRow, colCount).Merge();
        }

        AppendLineSummaryFooter(ws, ref row, colCount, DetailedLineSummary.FromLines(bundle.Lines));

        if (bundle.Lines.Count > 0)
        {
            ws.Range(headerRow, 1, lastDataRow, colCount).SetAutoFilter();
            ws.SheetView.FreezeRows(headerRow);
        }

        FinalizeDataSheet(ws, headerRow, colCount);
    }

    private static void BuildReportInvoicesShortSheet(XLWorkbook wb, SalesReportWorkbookPackageDto package)
    {
        var bundle = package.Bundle;
        const int colCount = 10;
        var ws = wb.Worksheets.Add("الفواتير");
        ws.RightToLeft = true;

        var headerRow = WriteSheetBanner(ws, package, colCount);
        WriteHeaderRowAt(ws,
        [
            "رقم الفاتورة", "التاريخ", "العميل", "قبل الضريبة", "خصم", "ضريبة",
            "الإجمالي", "مدفوع", "متبقي", "حالة الدفع",
        ], headerRow);

        var r = headerRow + 1;
        foreach (var i in bundle.Invoices)
        {
            var netExTax = i.Subtotal - i.DiscountAmount;
            var c = 1;
            ws.Cell(r, c++).Value = i.InvoiceNumber;
            ws.Cell(r, c++).Value = i.InvoiceDate.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, c++).Value = i.CustomerName ?? "";
            SetMoney(ws.Cell(r, c++), netExTax);
            SetMoney(ws.Cell(r, c++), i.DiscountAmount);
            SetMoney(ws.Cell(r, c++), i.TaxAmount);
            SetMoney(ws.Cell(r, c++), i.GrandTotal);
            SetMoney(ws.Cell(r, c++), i.PaidAmount);
            SetMoney(ws.Cell(r, c++), i.BalanceDue);
            ws.Cell(r, c++).Value = PaymentStatusLabel(i.PaymentStatus);
            ApplyDataRowBorder(ws, r, colCount);
            r++;
        }

        if (bundle.Invoices.Count == 0)
        {
            ws.Cell(headerRow + 1, 1).Value = "لا توجد فواتير";
            ws.Range(headerRow + 1, 1, headerRow + 1, colCount).Merge();
        }
        else
        {
            ws.Range(headerRow, 1, r - 1, colCount).SetAutoFilter();
        }

        FinalizeDataSheet(ws, headerRow, colCount);
    }

    private static void BuildReportPaymentsSheet(XLWorkbook wb, SalesReportWorkbookPackageDto package)
    {
        const int colCount = 7;
        var ws = wb.Worksheets.Add("المدفوعات");
        ws.RightToLeft = true;
        var headerRow = WriteSheetBanner(ws, package, colCount);
        WriteHeaderRowAt(ws, ["رقم الدفع", "تاريخ الدفع", "رقم الفاتورة", "العميل", "طريقة الدفع", "المبلغ", "المرجع"], headerRow);

        var r = headerRow + 1;
        foreach (var p in package.Bundle.Payments)
        {
            ws.Cell(r, 1).Value = p.PaymentNumber;
            ws.Cell(r, 2).Value = p.PaymentDate.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, 3).Value = p.InvoiceNumber;
            ws.Cell(r, 4).Value = p.CustomerName ?? "";
            ws.Cell(r, 5).Value = p.MethodName;
            SetMoney(ws.Cell(r, 6), p.Amount);
            ws.Cell(r, 7).Value = p.ReferenceNumber ?? "";
            ApplyDataRowBorder(ws, r, colCount);
            r++;
        }

        if (package.Bundle.Payments.Count == 0)
        {
            ws.Cell(headerRow + 1, 1).Value = "لا توجد مدفوعات";
            ws.Range(headerRow + 1, 1, headerRow + 1, colCount).Merge();
        }
        else
            ws.Range(headerRow, 1, r - 1, colCount).SetAutoFilter();

        FinalizeDataSheet(ws, headerRow, colCount);
    }

    private static void BuildReportCategorySheet(XLWorkbook wb, SalesReportWorkbookPackageDto package)
    {
        const int colCount = 4;
        var ws = wb.Worksheets.Add("حسب الفئة");
        ws.RightToLeft = true;
        var headerRow = WriteSheetBanner(ws, package, colCount);
        WriteHeaderRowAt(ws, ["الفئة", "الإيراد", "الكمية", "عدد الأسطر"], headerRow);

        var categories = package.Analytics.SalesByCategory ?? [];
        var r = headerRow + 1;
        foreach (var c in categories)
        {
            ws.Cell(r, 1).Value = c.CategoryName;
            SetMoney(ws.Cell(r, 2), c.Revenue);
            ws.Cell(r, 3).Value = c.Quantity;
            ws.Cell(r, 3).Style.NumberFormat.Format = "#,##0.##";
            ws.Cell(r, 4).Value = c.LineCount;
            ApplyDataRowBorder(ws, r, colCount);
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
            SetMoney(ws.Cell(r, 2), categories.Sum(x => x.Revenue));
            ws.Cell(r, 3).Value = categories.Sum(x => x.Quantity);
            ws.Cell(r, 3).Style.NumberFormat.Format = "#,##0.##";
            ws.Cell(r, 4).Value = categories.Sum(x => x.LineCount);
            ws.Range(r, 1, r, colCount).Style.Font.Bold = true;
            ws.Range(r, 1, r, colCount).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFF7E6");
            ws.Range(headerRow, 1, r, colCount).SetAutoFilter();
            r++;
        }

        FinalizeDataSheet(ws, headerRow, colCount);
    }

    private static ReportSheetChartSpec? BuildReportTopProductsSheet(XLWorkbook wb, SalesReportWorkbookPackageDto package)
    {
        const int colCount = 4;
        var ws = wb.Worksheets.Add("أفضل المنتجات");
        ws.RightToLeft = true;
        var headerRow = WriteSheetBanner(ws, package, colCount);
        WriteHeaderRowAt(ws, ["#", "المنتج", "الكمية", "الإيراد"], headerRow);

        var r = headerRow + 1;
        var firstDataRow = r;
        var rank = 1;
        foreach (var p in package.Analytics.TopProducts)
        {
            ws.Cell(r, 1).Value = rank++;
            ws.Cell(r, 2).Value = p.Name;
            ws.Cell(r, 3).Value = p.Quantity;
            ws.Cell(r, 3).Style.NumberFormat.Format = "#,##0.##";
            SetMoney(ws.Cell(r, 4), p.Revenue);
            ApplyDataRowBorder(ws, r, colCount);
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
                "توزيع الإيراد — أفضل المنتجات");
        }

        FinalizeDataSheet(ws, headerRow, colCount);
        return chart;
    }

    private static ReportSheetChartSpec? BuildReportTrendSheet(XLWorkbook wb, SalesReportWorkbookPackageDto package)
    {
        const int colCount = 5;
        var ws = wb.Worksheets.Add("اتجاه المبيعات");
        ws.RightToLeft = true;
        var headerRow = WriteSheetBanner(ws, package, colCount);
        WriteHeaderRowAt(ws, ["التاريخ", "صافي المبيعات", "مرتجعات", "عدد الفواتير", "نقطة بيع"], headerRow);

        var r = headerRow + 1;
        var firstDataRow = r;
        foreach (var t in package.Analytics.Trend)
        {
            ws.Cell(r, 1).Value = t.Date.ToString("yyyy-MM-dd", N2);
            SetMoney(ws.Cell(r, 2), t.NetSales);
            SetMoney(ws.Cell(r, 3), t.Returns);
            ws.Cell(r, 4).Value = t.InvoiceCount;
            ws.Cell(r, 5).Value = t.PosCount;
            ApplyDataRowBorder(ws, r, colCount);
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
                "اتجاه صافي المبيعات");
        }

        FinalizeDataSheet(ws, headerRow, colCount);
        return chart;
    }

    private static void BuildReportPaymentGroupsSheet(XLWorkbook wb, SalesReportWorkbookPackageDto package)
    {
        const int colCount = 3;
        var ws = wb.Worksheets.Add("مجموعات الدفع");
        ws.RightToLeft = true;
        var headerRow = WriteSheetBanner(ws, package, colCount);
        WriteHeaderRowAt(ws, ["المجموعة", "المبلغ", "عدد العمليات"], headerRow);

        var groups = package.Analytics.PaymentGroups ?? [];
        var r = headerRow + 1;
        foreach (var g in groups)
        {
            ws.Cell(r, 1).Value = g.NameAr;
            SetMoney(ws.Cell(r, 2), g.Amount);
            ws.Cell(r, 3).Value = g.Count;
            ApplyDataRowBorder(ws, r, colCount);
            r++;
        }

        if (groups.Count == 0)
        {
            ws.Cell(headerRow + 1, 1).Value = "لا توجد بيانات";
            ws.Range(headerRow + 1, 1, headerRow + 1, colCount).Merge();
        }
        else
            ws.Range(headerRow, 1, r - 1, colCount).SetAutoFilter();

        FinalizeDataSheet(ws, headerRow, colCount);
    }

    private static void BuildReportReturnsSheet(XLWorkbook wb, SalesReportWorkbookPackageDto package)
    {
        const int colCount = 7;
        var ws = wb.Worksheets.Add("المرتجعات");
        ws.RightToLeft = true;
        var headerRow = WriteSheetBanner(ws, package, colCount);
        WriteHeaderRowAt(ws, ["رقم المرتجع", "تاريخ المرتجع", "الفاتورة الأصلية", "العميل", "المبلغ", "السبب", "الحالة"], headerRow);

        var r = headerRow + 1;
        foreach (var ret in package.Bundle.Returns)
        {
            ws.Cell(r, 1).Value = ret.ReturnNumber;
            ws.Cell(r, 2).Value = ret.ReturnDate.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, 3).Value = ret.InvoiceNumber;
            ws.Cell(r, 4).Value = ret.CustomerName ?? "";
            SetMoney(ws.Cell(r, 5), ret.GrandTotal);
            ws.Cell(r, 6).Value = ret.Reason ?? "";
            ws.Cell(r, 7).Value = ret.Status == 2 ? "مُرحّل" : "مسودة";
            ApplyDataRowBorder(ws, r, colCount);
            r++;
        }

        if (package.Bundle.Returns.Count == 0)
        {
            ws.Cell(headerRow + 1, 1).Value = "لا توجد مرتجعات";
            ws.Range(headerRow + 1, 1, headerRow + 1, colCount).Merge();
        }
        else
            ws.Range(headerRow, 1, r - 1, colCount).SetAutoFilter();

        FinalizeDataSheet(ws, headerRow, colCount);
    }

    private static int WriteSheetBanner(IXLWorksheet ws, SalesReportWorkbookPackageDto package, int colCount)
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

    private static void WriteMetaRow(IXLWorksheet ws, ref int row, string label, string value)
    {
        ws.Cell(row, 1).Value = label;
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 2).Value = value;
        row++;
    }

    private static void WriteHeaderRowAt(IXLWorksheet ws, string[] headers, int row)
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

    private static void ApplyDataRowBorder(IXLWorksheet ws, int row, int colCount)
    {
        ws.Range(row, 1, row, colCount).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        ws.Range(row, 1, row, colCount).Style.Border.InsideBorder = XLBorderStyleValues.Thin;
    }

    private static void AppendLineSummaryFooter(IXLWorksheet ws, ref int row, int colCount, DetailedLineSummary summary)
    {
        row += 2;
        var summaryRow = row;
        ws.Cell(row, 1).Value = "ملخص البنود";
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Range(row, 1, row, colCount).Merge();
        row++;

        WriteSummaryLine(ws, ref row, "عدد الفواتير", summary.InvoiceCount, isCount: true);
        WriteSummaryLine(ws, ref row, "عدد البنود المباعة", summary.LineCount, isCount: true);
        WriteSummaryLine(ws, ref row, "إجمالي الكميات", summary.TotalQuantity, isQuantity: true);
        WriteSummaryLine(ws, ref row, "إجمالي الخصومات", summary.TotalDiscount);
        WriteSummaryLine(ws, ref row, "إجمالي قبل الضريبة", summary.TotalBeforeTax);
        WriteSummaryLine(ws, ref row, "إجمالي الضريبة", summary.TotalTax);
        WriteSummaryLine(ws, ref row, "إجمالي المبيعات", summary.TotalSales);

        ws.Range(summaryRow, 1, row - 1, colCount).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFF7E6");
        ws.Range(summaryRow, 1, row - 1, colCount).Style.Font.Bold = true;
    }

    private static void FinalizeDataSheet(IXLWorksheet ws, int headerRow, int colCount)
    {
        ws.Columns(1, colCount).AdjustToContents();
        ws.SheetView.FreezeRows(headerRow);
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.SetRowsToRepeatAtTop(headerRow, headerRow);
    }

    private static void WriteSummaryLine(
        IXLWorksheet ws, ref int row, string label, decimal value, bool isCount = false, bool isQuantity = false)
    {
        ws.Cell(row, 1).Value = label;
        ws.Cell(row, 2).Value = value;
        ws.Cell(row, 2).Style.NumberFormat.Format = isCount ? "0" : isQuantity ? "#,##0.##" : "#,##0.00";
        ws.Range(row, 1, row, 2).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        row++;
    }

    private static void WriteSummaryLine(IXLWorksheet ws, ref int row, string label, int value, bool isCount = false) =>
        WriteSummaryLine(ws, ref row, label, (decimal)value, isCount);

    private sealed record DetailedLineSummary(
        int InvoiceCount,
        int LineCount,
        decimal TotalQuantity,
        decimal TotalDiscount,
        decimal TotalBeforeTax,
        decimal TotalTax,
        decimal TotalSales)
    {
        public static DetailedLineSummary FromLines(IReadOnlyList<SalesInvoiceExportLineDto> lines) => new(
            lines.Select(l => l.InvoiceNumber).Distinct().Count(),
            lines.Count,
            lines.Sum(l => l.Quantity),
            lines.Sum(l => l.DiscountAmount),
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

    private static void AppendLineSummaryBox(StringBuilder sb, DetailedLineSummary summary)
    {
        sb.Append("<div class=\"summary-box\"><b>ملخص البنود</b><div class=\"meta\">");
        AppendSummaryHtml(sb, "عدد الفواتير", summary.InvoiceCount.ToString(CultureInfo.InvariantCulture));
        AppendSummaryHtml(sb, "عدد البنود", summary.LineCount.ToString(CultureInfo.InvariantCulture));
        AppendSummaryHtml(sb, "إجمالي الكميات", summary.TotalQuantity.ToString("N2", N2));
        AppendSummaryHtml(sb, "إجمالي المبيعات", summary.TotalSales.ToString("N2", N2));
        sb.Append("</div></div></div>");
    }

    private static void AppendSummaryHtml(StringBuilder sb, string label, string value) =>
        sb.Append("<div><b>").Append(Enc(label)).Append(":</b> <span class=\"num\">").Append(value).Append("</span></div>");

    private static string Enc(string? v) => System.Net.WebUtility.HtmlEncode(v ?? "—");
}
