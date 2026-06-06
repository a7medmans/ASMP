using System.Globalization;
using System.Text;
using ASMP.Application.Modules.Reports.Dtos;
using ClosedXML.Excel;

namespace ASMP.Infrastructure.Exports;

internal sealed partial class ProductExportBuilder
{
    public byte[] BuildReportsProductWorkbook(ProductReportWorkbookPackageDto package)
    {
        using var wb = new XLWorkbook();
        var chartSpecs = new List<ReportSheetChartSpec>();
        var r = package.Report;

        BuildProductCoverSheet(wb, package);
        BuildProductInfoSheet(wb, package);
        BuildProductSalesSummarySheet(wb, package);
        BuildProductPurchaseSummarySheet(wb, package);
        BuildProductStockSheet(wb, package);
        var salesTrendChart = BuildProductSalesTrendSheet(wb, package);
        if (salesTrendChart != null) chartSpecs.Add(salesTrendChart);
        var purchaseTrendChart = BuildProductPurchaseTrendSheet(wb, package);
        if (purchaseTrendChart != null) chartSpecs.Add(purchaseTrendChart);
        BuildProductMovementSummarySheet(wb, package);
        BuildProductMovementDetailsSheet(wb, package);
        BuildProductSalesDetailsSheet(wb, package);
        BuildProductPurchaseDetailsSheet(wb, package);
        BuildProductTopCustomersSheet(wb, package);
        BuildProductTopSuppliersSheet(wb, package);
        BuildProductChannelsSheet(wb, package);
        BuildProductPaymentGroupsSheet(wb, package);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return SalesReportWorkbookChartInjector.Inject(ms.ToArray(), chartSpecs);
    }

    public byte[] BuildReportsProductPdfHtml(ProductReportWorkbookPackageDto package)
    {
        var r = package.Report;
        var ctx = package.Context;
        var period = FormatPeriod(r.From, r.To);
        var exportedAt = ctx.ExportedAtLocal.ToString("yyyy-MM-dd HH:mm", N2);
        var name = DisplayName(r);

        var sb = new StringBuilder();
        sb.Append("""
            <!DOCTYPE html><html dir="rtl" lang="ar"><head><meta charset="utf-8"/>
            <title>تقرير الصنف</title>
            <style>
            body{font-family:Tahoma,sans-serif;padding:24px;color:#111;font-size:12px}
            h1,h2{margin:0 0 10px;font-size:18px}
            h2{font-size:15px;margin-top:20px}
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
        sb.Append($"<div><b>الصنف:</b> {Enc(name)} ({Enc(r.Sku)})</div>");
        sb.Append($"<div><b>الفترة:</b> {Enc(period)}</div>");
        sb.Append($"<div><b>الفرع:</b> {Enc(r.BranchName ?? "—")}</div>");
        sb.Append($"<div><b>تاريخ التصدير:</b> {Enc(exportedAt)}</div>");
        sb.Append($"<div><b>التجميع:</b> {Enc(package.TrendGroupByLabel)}</div>");
        sb.Append("</div><p class=\"note\">الرصيد الحالي يعكس المخزون الآن. المبيعات والمشتريات وحركة المخزون للفترة المحددة.</p>");

        sb.Append("<div class=\"kpi\">");
        AppendSummaryCard(sb, "صافي المبيعات", r.Summary.NetRevenue);
        AppendSummaryCard(sb, "صافي المشتريات", r.PurchaseSummary.NetSpend);
        AppendSummaryCard(sb, "قيمة المخزون", r.Stock.StockValue);
        AppendSummaryCard(sb, "قيود الحركة", r.MovementDetails.Count);
        sb.Append("</div>");

        AppendPdfTable(sb, "ملخص المبيعات", [("الكمية", r.Summary.Quantity.ToString("N2", N2)), ("صافي الإيراد", r.Summary.NetRevenue.ToString("N2", N2)), ("الربح الإجمالي", r.Summary.GrossProfit.ToString("N2", N2)), ("المرتجعات", r.Summary.ReturnsAmount.ToString("N2", N2))]);
        AppendPdfTable(sb, "ملخص المشتريات", [("الكمية", r.PurchaseSummary.Quantity.ToString("N2", N2)), ("صافي الإنفاق", r.PurchaseSummary.NetSpend.ToString("N2", N2)), ("مرتجعات", r.PurchaseSummary.ReturnsAmount.ToString("N2", N2))]);
        AppendPdfTable(sb, "الرصيد الحالي", [("الكمية", r.Stock.QuantityOnHand.ToString("N2", N2)), ("متوسط التكلفة", r.Stock.WeightedAvgCost.ToString("N2", N2)), ("القيمة", r.Stock.StockValue.ToString("N2", N2)), ("الحالة", r.Stock.StatusLabel)]);

        AppendPdfDataTable(sb, "تفاصيل المبيعات", r.SalesLines.Take(500),
            ["التاريخ", "الفاتورة", "العميل", "الكمية", "الإجمالي"],
            l => Td(l.InvoiceDate) + Td(l.InvoiceNumber) + Td(l.CustomerName) + TdNum(l.Quantity, 2) + TdNum(l.LineTotal));

        sb.Append("<div class=\"page-break\"></div>");
        AppendPdfDataTable(sb, "تفاصيل المشتريات", r.PurchaseLines.Take(500),
            ["التاريخ", "الفاتورة", "المورد", "الكمية", "الإجمالي"],
            l => Td(l.InvoiceDate) + Td(l.InvoiceNumber) + Td(l.SupplierName) + TdNum(l.Quantity, 2) + TdNum(l.LineTotal));

        AppendPdfDataTable(sb, "حركة الصنف", r.MovementDetails.Take(500),
            ["التاريخ", "النوع", "وارد", "صادر", "الرصيد بعد", "المرجع"],
            m => Td(m.Date) + Td(m.TransactionTypeLabel) + TdNum(m.Inbound, 2) + TdNum(m.Outbound, 2) + TdNum(m.QuantityAfter, 2) + Td(m.ReferenceLabel));

        AppendPdfDataTable(sb, "أعلى العملاء", r.TopCustomers,
            ["العميل", "الإيراد", "الكمية", "فواتير"],
            c => Td(c.CustomerName) + TdNum(c.Revenue) + TdNum(c.Quantity, 2) + Td(c.InvoiceCount));

        AppendPdfDataTable(sb, "أعلى الموردين", r.TopSuppliers,
            ["المورد", "الإنفاق", "الكمية", "فواتير"],
            s => Td(s.SupplierName) + TdNum(s.Spend) + TdNum(s.Quantity, 2) + Td(s.InvoiceCount));

        sb.Append("<script>window.print()</script></body></html>");
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static void AppendPdfTable(StringBuilder sb, string title, (string Label, string Value)[] rows)
    {
        sb.Append("<h2>").Append(Enc(title)).Append("</h2><table><tbody>");
        foreach (var (label, value) in rows)
            sb.Append("<tr><th>").Append(Enc(label)).Append("</th><td>").Append(Enc(value)).Append("</td></tr>");
        sb.Append("</tbody></table>");
    }

    private static void AppendPdfDataTable<T>(StringBuilder sb, string title, IEnumerable<T> rows, string[] headers, Func<T, string> rowHtml)
    {
        sb.Append("<h2>").Append(Enc(title)).Append("</h2><table><thead><tr>");
        foreach (var h in headers)
            sb.Append("<th>").Append(Enc(h)).Append("</th>");
        sb.Append("</tr></thead><tbody>");
        var any = false;
        foreach (var row in rows)
        {
            any = true;
            sb.Append("<tr>").Append(rowHtml(row)).Append("</tr>");
        }
        if (!any)
            sb.Append("<tr><td colspan=\"").Append(headers.Length).Append("\">لا توجد بيانات</td></tr>");
        sb.Append("</tbody></table>");
    }

    private static void BuildProductCoverSheet(XLWorkbook wb, ProductReportWorkbookPackageDto package)
    {
        var r = package.Report;
        var ws = wb.Worksheets.Add("الغلاف والملخص");
        ws.RightToLeft = true;
        var row = 1;
        ws.Cell(row++, 1).Value = package.Context.ReportTitle;
        ws.Cell(row++, 1).Value = $"المؤسسة: {package.Context.OrganizationName}";
        ws.Cell(row++, 1).Value = $"الصنف: {DisplayName(r)} — {r.Sku}";
        ws.Cell(row++, 1).Value = $"الفترة: {FormatPeriod(r.From, r.To)}";
        ws.Cell(row++, 1).Value = $"الفرع: {r.BranchName ?? "—"}";
        ws.Cell(row++, 1).Value = $"التجميع: {package.TrendGroupByLabel}";
        ws.Cell(row++, 1).Value = $"تاريخ التصدير: {package.Context.ExportedAtLocal:yyyy-MM-dd HH:mm}";
        row++;
        ws.Cell(row, 1).Value = "المؤشر";
        ws.Cell(row, 2).Value = "القيمة";
        ws.Range(row, 1, row, 2).Style.Font.Bold = true;
        row++;
        void Kpi(string label, decimal val)
        {
            ws.Cell(row, 1).Value = label;
            SetMoney(ws.Cell(row, 2), val);
            row++;
        }

        void KpiInt(string label, int val)
        {
            ws.Cell(row, 1).Value = label;
            ws.Cell(row, 2).Value = val;
            row++;
        }
        Kpi("صافي المبيعات", r.Summary.NetRevenue);
        Kpi("كمية المبيعات", r.Summary.Quantity);
        Kpi("الربح الإجمالي", r.Summary.GrossProfit);
        Kpi("صافي المشتريات", r.PurchaseSummary.NetSpend);
        Kpi("كمية المشتريات", r.PurchaseSummary.Quantity);
        Kpi("قيمة المخزون الحالي", r.Stock.StockValue);
        Kpi("الكمية الحالية", r.Stock.QuantityOnHand);
        KpiInt("قيود حركة المخزون", r.MovementDetails.Count);
        ws.Columns().AdjustToContents();
    }

    private static void BuildProductInfoSheet(XLWorkbook wb, ProductReportWorkbookPackageDto package)
    {
        var r = package.Report;
        var ws = wb.Worksheets.Add("بيانات الصنف");
        ws.RightToLeft = true;
        string[][] rows =
        [
            ["رمز الصنف", r.Sku],
            ["الاسم", DisplayName(r)],
            ["الفئة", r.CategoryName ?? "غير مصنف"],
            ["وحدة القياس", r.UnitOfMeasure],
            ["الباركود", r.Barcode ?? "—"],
            ["الحد الأدنى", r.MinStockLevel.ToString("N2", N2)],
            ["نشط", r.IsActive ? "نعم" : "لا"],
            ["متتبع مخزوناً", r.IsStockTracked ? "نعم" : "لا"],
        ];
        for (var i = 0; i < rows.Length; i++)
        {
            ws.Cell(i + 1, 1).Value = rows[i][0];
            ws.Cell(i + 1, 2).Value = rows[i][1];
            ws.Cell(i + 1, 1).Style.Font.Bold = true;
        }
        ws.Columns().AdjustToContents();
    }

    private static void BuildProductSalesSummarySheet(XLWorkbook wb, ProductReportWorkbookPackageDto package)
    {
        var s = package.Report.Summary;
        var ws = wb.Worksheets.Add("ملخص المبيعات");
        ws.RightToLeft = true;
        WriteKv(ws, 1, "الكمية", s.Quantity);
        WriteKv(ws, 2, "إيراد إجمالي", s.GrossRevenue, money: true);
        WriteKv(ws, 3, "خصم", s.Discount, money: true);
        WriteKv(ws, 4, "ضريبة", s.Tax, money: true);
        WriteKv(ws, 5, "صافي الإيراد", s.NetRevenue, money: true);
        WriteKv(ws, 6, "تكلفة البضاعة", s.CostOfGoodsSold, money: true);
        WriteKv(ws, 7, "ربح إجمالي", s.GrossProfit, money: true);
        WriteKv(ws, 8, "مرتجعات", s.ReturnsAmount, money: true);
        WriteKv(ws, 9, "كمية مرتجعات", s.ReturnsQuantity);
        WriteKv(ws, 10, "عدد الأسطر", s.LineCount);
        WriteKv(ws, 11, "عدد الفواتير", s.InvoiceCount);
        ws.Columns().AdjustToContents();
    }

    private static void BuildProductPurchaseSummarySheet(XLWorkbook wb, ProductReportWorkbookPackageDto package)
    {
        var s = package.Report.PurchaseSummary;
        var ws = wb.Worksheets.Add("ملخص المشتريات");
        ws.RightToLeft = true;
        WriteKv(ws, 1, "الكمية", s.Quantity);
        WriteKv(ws, 2, "إنفاق إجمالي", s.GrossSpend, money: true);
        WriteKv(ws, 3, "ضريبة", s.Tax, money: true);
        WriteKv(ws, 4, "صافي الإنفاق", s.NetSpend, money: true);
        WriteKv(ws, 5, "مرتجعات", s.ReturnsAmount, money: true);
        WriteKv(ws, 6, "كمية مرتجعات", s.ReturnsQuantity);
        WriteKv(ws, 7, "عدد الأسطر", s.LineCount);
        WriteKv(ws, 8, "عدد الفواتير", s.InvoiceCount);
        ws.Columns().AdjustToContents();
    }

    private static void BuildProductStockSheet(XLWorkbook wb, ProductReportWorkbookPackageDto package)
    {
        var s = package.Report.Stock;
        var ws = wb.Worksheets.Add("الرصيد الحالي");
        ws.RightToLeft = true;
        WriteKv(ws, 1, "الكمية", s.QuantityOnHand);
        WriteKv(ws, 2, "متوسط التكلفة", s.WeightedAvgCost, money: true);
        WriteKv(ws, 3, "قيمة المخزون", s.StockValue, money: true);
        WriteKv(ws, 4, "الحد الأدنى", s.MinStockLevel);
        WriteKv(ws, 5, "النقص", s.ShortageQuantity);
        WriteKv(ws, 6, "الحالة", s.StatusLabel);
        ws.Columns().AdjustToContents();
    }

    private static ReportSheetChartSpec? BuildProductSalesTrendSheet(XLWorkbook wb, ProductReportWorkbookPackageDto package)
    {
        var trend = package.Report.Trend;
        var ws = wb.Worksheets.Add("اتجاه المبيعات");
        ws.RightToLeft = true;
        ws.Cell(1, 1).Value = "التاريخ";
        ws.Cell(1, 2).Value = "الإيراد";
        ws.Cell(1, 3).Value = "الكمية";
        ws.Cell(1, 4).Value = "مرتجعات";
        ws.Range(1, 1, 1, 4).Style.Font.Bold = true;
        var r = 2;
        foreach (var t in trend)
        {
            ws.Cell(r, 1).Value = t.Date.ToString("yyyy-MM-dd", N2);
            SetMoney(ws.Cell(r, 2), t.Revenue);
            ws.Cell(r, 3).Value = t.Quantity;
            SetMoney(ws.Cell(r, 4), t.Returns);
            r++;
        }
        ws.Columns().AdjustToContents();
        if (r <= 2) return null;
        return new ReportSheetChartSpec(ws.Name, ReportChartKind.Line, 2, r - 1, 1, 2, "اتجاه مبيعات الصنف");
    }

    private static ReportSheetChartSpec? BuildProductPurchaseTrendSheet(XLWorkbook wb, ProductReportWorkbookPackageDto package)
    {
        var trend = package.Report.PurchaseTrend;
        var ws = wb.Worksheets.Add("اتجاه المشتريات");
        ws.RightToLeft = true;
        ws.Cell(1, 1).Value = "التاريخ";
        ws.Cell(1, 2).Value = "الإنفاق";
        ws.Cell(1, 3).Value = "مرتجعات";
        ws.Range(1, 1, 1, 3).Style.Font.Bold = true;
        var r = 2;
        foreach (var t in trend)
        {
            ws.Cell(r, 1).Value = t.Date.ToString("yyyy-MM-dd", N2);
            SetMoney(ws.Cell(r, 2), t.NetPurchases);
            SetMoney(ws.Cell(r, 3), t.Returns);
            r++;
        }
        ws.Columns().AdjustToContents();
        if (r <= 2) return null;
        return new ReportSheetChartSpec(ws.Name, ReportChartKind.Line, 2, r - 1, 1, 2, "اتجاه مشتريات الصنف");
    }

    private static void BuildProductMovementSummarySheet(XLWorkbook wb, ProductReportWorkbookPackageDto package)
    {
        var ws = wb.Worksheets.Add("ملخص حركة المخزون");
        ws.RightToLeft = true;
        ws.Cell(1, 1).Value = "نوع الحركة";
        ws.Cell(1, 2).Value = "عدد القيود";
        ws.Cell(1, 3).Value = "صافي الكمية";
        ws.Range(1, 1, 1, 3).Style.Font.Bold = true;
        var r = 2;
        foreach (var m in package.Report.MovementSummary)
        {
            ws.Cell(r, 1).Value = m.TransactionTypeLabel;
            ws.Cell(r, 2).Value = m.Count;
            ws.Cell(r, 3).Value = m.QuantityDelta;
            r++;
        }
        ws.Columns().AdjustToContents();
    }

    private static void BuildProductMovementDetailsSheet(XLWorkbook wb, ProductReportWorkbookPackageDto package)
    {
        var ws = wb.Worksheets.Add("حركة الصنف");
        ws.RightToLeft = true;
        var headers = new[] { "التاريخ", "الوقت", "نوع الحركة", "المرجع", "وارد", "صادر", "الرصيد بعد", "تكلفة الوحدة", "إجمالي التكلفة", "ملاحظة" };
        for (var c = 0; c < headers.Length; c++)
            ws.Cell(1, c + 1).Value = headers[c];
        ws.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
        var r = 2;
        foreach (var m in package.Report.MovementDetails)
        {
            ws.Cell(r, 1).Value = m.Date.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, 2).Value = m.Time;
            ws.Cell(r, 3).Value = m.TransactionTypeLabel;
            ws.Cell(r, 4).Value = m.ReferenceLabel;
            ws.Cell(r, 5).Value = m.Inbound;
            ws.Cell(r, 6).Value = m.Outbound;
            ws.Cell(r, 7).Value = m.QuantityAfter;
            SetMoney(ws.Cell(r, 8), m.UnitCost);
            SetMoney(ws.Cell(r, 9), m.TotalCost);
            ws.Cell(r, 10).Value = m.Notes ?? "";
            r++;
        }
        ws.Columns().AdjustToContents();
    }

    private static void BuildProductSalesDetailsSheet(XLWorkbook wb, ProductReportWorkbookPackageDto package)
    {
        var ws = wb.Worksheets.Add("تفاصيل المبيعات");
        ws.RightToLeft = true;
        WriteDetailHeaders(ws, "التاريخ", "رقم الفاتورة", "العميل", "القناة", "الكمية", "سعر الوحدة", "خصم", "إجمالي السطر");
        var r = 2;
        foreach (var l in package.Report.SalesLines)
        {
            ws.Cell(r, 1).Value = l.InvoiceDate.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, 2).Value = l.InvoiceNumber;
            ws.Cell(r, 3).Value = l.CustomerName ?? "—";
            ws.Cell(r, 4).Value = l.ChannelLabel;
            ws.Cell(r, 5).Value = l.Quantity;
            SetMoney(ws.Cell(r, 6), l.UnitPrice);
            SetMoney(ws.Cell(r, 7), l.DiscountAmount);
            SetMoney(ws.Cell(r, 8), l.LineTotal);
            r++;
        }
        ws.Columns().AdjustToContents();
    }

    private static void BuildProductPurchaseDetailsSheet(XLWorkbook wb, ProductReportWorkbookPackageDto package)
    {
        var ws = wb.Worksheets.Add("تفاصيل المشتريات");
        ws.RightToLeft = true;
        WriteDetailHeaders(ws, "التاريخ", "رقم الفاتورة", "المورد", "الكمية", "تكلفة الوحدة", "ضريبة", "إجمالي السطر");
        var r = 2;
        foreach (var l in package.Report.PurchaseLines)
        {
            ws.Cell(r, 1).Value = l.InvoiceDate.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, 2).Value = l.InvoiceNumber;
            ws.Cell(r, 3).Value = l.SupplierName;
            ws.Cell(r, 4).Value = l.Quantity;
            SetMoney(ws.Cell(r, 5), l.UnitCost);
            SetMoney(ws.Cell(r, 6), l.TaxAmount);
            SetMoney(ws.Cell(r, 7), l.LineTotal);
            r++;
        }
        ws.Columns().AdjustToContents();
    }

    private static void BuildProductTopCustomersSheet(XLWorkbook wb, ProductReportWorkbookPackageDto package)
    {
        var ws = wb.Worksheets.Add("أعلى العملاء");
        ws.RightToLeft = true;
        WriteDetailHeaders(ws, "العميل", "الإيراد", "الكمية", "عدد الفواتير");
        var r = 2;
        foreach (var c in package.Report.TopCustomers)
        {
            ws.Cell(r, 1).Value = c.CustomerName;
            SetMoney(ws.Cell(r, 2), c.Revenue);
            ws.Cell(r, 3).Value = c.Quantity;
            ws.Cell(r, 4).Value = c.InvoiceCount;
            r++;
        }
        ws.Columns().AdjustToContents();
    }

    private static void BuildProductTopSuppliersSheet(XLWorkbook wb, ProductReportWorkbookPackageDto package)
    {
        var ws = wb.Worksheets.Add("أعلى الموردين");
        ws.RightToLeft = true;
        WriteDetailHeaders(ws, "المورد", "الإنفاق", "الكمية", "عدد الفواتير");
        var r = 2;
        foreach (var s in package.Report.TopSuppliers)
        {
            ws.Cell(r, 1).Value = s.SupplierName;
            SetMoney(ws.Cell(r, 2), s.Spend);
            ws.Cell(r, 3).Value = s.Quantity;
            ws.Cell(r, 4).Value = s.InvoiceCount;
            r++;
        }
        ws.Columns().AdjustToContents();
    }

    private static void BuildProductChannelsSheet(XLWorkbook wb, ProductReportWorkbookPackageDto package)
    {
        var ch = package.Report.Channels;
        var ws = wb.Worksheets.Add("قنوات البيع");
        ws.RightToLeft = true;
        WriteDetailHeaders(ws, "القناة", "الإيراد", "الكمية", "عدد الأسطر");
        void Row(int row, string name, decimal rev, decimal qty, int lines)
        {
            ws.Cell(row, 1).Value = name;
            SetMoney(ws.Cell(row, 2), rev);
            ws.Cell(row, 3).Value = qty;
            ws.Cell(row, 4).Value = lines;
        }
        Row(2, "نقطة البيع", ch.PosRevenue, ch.PosQuantity, ch.PosLineCount);
        Row(3, "أمر صيانة", ch.ServiceOrderRevenue, ch.ServiceOrderQuantity, ch.ServiceOrderLineCount);
        Row(4, "قياسي", ch.StandardRevenue, ch.StandardQuantity, ch.StandardLineCount);
        ws.Columns().AdjustToContents();
    }

    private static void BuildProductPaymentGroupsSheet(XLWorkbook wb, ProductReportWorkbookPackageDto package)
    {
        var ws = wb.Worksheets.Add("طرق التحصيل");
        ws.RightToLeft = true;
        WriteDetailHeaders(ws, "المجموعة", "المبلغ", "عدد العمليات");
        var r = 2;
        foreach (var g in package.Report.PaymentGroups)
        {
            ws.Cell(r, 1).Value = g.NameAr;
            SetMoney(ws.Cell(r, 2), g.Amount);
            ws.Cell(r, 3).Value = g.Count;
            r++;
        }
        ws.Columns().AdjustToContents();
    }

    private static void WriteKv(IXLWorksheet ws, int row, string label, decimal value, bool money = false)
    {
        ws.Cell(row, 1).Value = label;
        ws.Cell(row, 1).Style.Font.Bold = true;
        if (money)
            SetMoney(ws.Cell(row, 2), value);
        else
            ws.Cell(row, 2).Value = value;
    }

    private static void WriteKv(IXLWorksheet ws, int row, string label, int value)
    {
        ws.Cell(row, 1).Value = label;
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 2).Value = value;
    }

    private static void WriteKv(IXLWorksheet ws, int row, string label, string value)
    {
        ws.Cell(row, 1).Value = label;
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 2).Value = value;
    }

    private static void WriteDetailHeaders(IXLWorksheet ws, params string[] headers)
    {
        for (var c = 0; c < headers.Length; c++)
            ws.Cell(1, c + 1).Value = headers[c];
        ws.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
    }
}
