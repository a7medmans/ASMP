using System.Globalization;
using System.Text;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Modules.Sales.Dtos;
using ClosedXML.Excel;

namespace ASMP.Infrastructure.Exports;

internal sealed partial class SalesExportBuilder : ISalesExportBuilder
{
    private static readonly CultureInfo N2 = CultureInfo.InvariantCulture;

    public byte[] BuildExcel(SalesInvoicesExportBundleDto bundle)
    {
        using var wb = new XLWorkbook();
        BuildSummarySheet(wb, bundle);
        BuildInvoicesSheet(wb, bundle);
        BuildLinesSheet(wb, bundle);
        BuildPaymentsSheet(wb, bundle);
        if (bundle.Returns.Count > 0)
            BuildReturnsSheet(wb, bundle);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] BuildPdfHtml(SalesInvoicesExportBundleDto bundle)
    {
        var period = FormatPeriod(bundle.DateFrom, bundle.DateTo);
        var inv = bundle.Invoices;
        var totals = CalcTotals(inv);

        var sb = new StringBuilder();
        sb.Append("""
            <!DOCTYPE html><html dir="rtl" lang="ar"><head><meta charset="utf-8"/>
            <title>تقرير فواتير المبيعات</title>
            <style>
            body{font-family:Tahoma,sans-serif;padding:24px;color:#111}
            h1,h2{margin:0 0 8px} .meta{color:#555;margin-bottom:16px;font-size:13px}
            .summary{display:grid;grid-template-columns:repeat(4,1fr);gap:8px;margin:16px 0}
            .card{border:1px solid #ddd;border-radius:8px;padding:10px;background:#fafafa}
            .card b{display:block;font-size:12px;color:#666}.card span{font-size:15px;font-weight:700}
            table{width:100%;border-collapse:collapse;font-size:11px;margin-top:12px}
            th,td{border:1px solid #ccc;padding:5px;text-align:right;vertical-align:top}
            th{background:#f0f0f0} .num{direction:ltr;text-align:left}
            </style></head><body>
            """);

        sb.Append($"<h1>تقرير فواتير المبيعات</h1>");
        sb.Append($"<div class=\"meta\">{bundle.BranchName} · الفترة: {period} · ");
        sb.Append($"معروض {bundle.ExportedCount} من {bundle.TotalMatched} فاتورة</div>");

        sb.Append("<div class=\"summary\">");
        AppendSummaryCard(sb, "إجمالي المبيعات", totals.GrandTotal);
        AppendSummaryCard(sb, "ضريبة 15%", totals.TaxAmount);
        AppendSummaryCard(sb, "المدفوع", totals.PaidAmount);
        AppendSummaryCard(sb, "المتبقي (ذمم)", totals.BalanceDue);
        AppendSummaryCard(sb, "تكلفة البضاعة", totals.CogsTotal);
        AppendSummaryCard(sb, "إجمالي الربح", totals.GrossProfit);
        AppendSummaryCard(sb, "المرتجعات", totals.ReturnsTotal);
        AppendSummaryCard(sb, "عدد الفواتير", bundle.ExportedCount);
        sb.Append("</div>");

        sb.Append("<h2>ملخص الفواتير</h2><table><tr>");
        foreach (var h in new[]
        {
            "الفاتورة", "التاريخ", "الاستحقاق", "العميل", "الجوال", "الضريبي", "اللوحة",
            "النوع", "قبل الضريبة", "خصم", "ضريبة", "الإجمالي", "مدفوع", "متبقي", "COGS", "ربح", "دفع", "حالة"
        })
            sb.Append($"<th>{h}</th>");
        sb.Append("</tr>");

        foreach (var i in inv)
        {
            sb.Append("<tr>")
                .Append(Td(i.InvoiceNumber)).Append(Td(i.InvoiceDate)).Append(Td(i.DueDate))
                .Append(Td(i.CustomerName)).Append(Td(i.CustomerPhone)).Append(Td(i.CustomerTaxNumber))
                .Append(Td(i.VehiclePlate)).Append(Td(InvoiceTypeLabel(i.InvoiceType)))
                .Append(TdNum(i.Subtotal)).Append(TdNum(i.DiscountAmount)).Append(TdNum(i.TaxAmount))
                .Append(TdNum(i.GrandTotal)).Append(TdNum(i.PaidAmount)).Append(TdNum(i.BalanceDue))
                .Append(TdNum(i.CogsTotal)).Append(TdNum(i.GrossProfit))
                .Append(Td(i.PaymentMethodsSummary)).Append(Td($"{InvoiceStatusLabel(i.Status)} / {PaymentStatusLabel(i.PaymentStatus)}"))
                .Append("</tr>");
        }
        sb.Append("</table>");

        if (bundle.Lines.Count > 0)
        {
            sb.Append("<h2>تفاصيل البنود</h2><table><tr>");
            foreach (var h in new[]
            {
                "الفاتورة", "سطر", "SKU", "الوصف", "نوع", "كمية", "سعر", "خصم", "قبل ض", "ض%", "ضريبة", "إجمالي", "تكلفة", "ربح"
            })
                sb.Append($"<th>{h}</th>");
            sb.Append("</tr>");
            foreach (var l in bundle.Lines.Take(2000))
            {
                sb.Append("<tr>")
                    .Append(Td(l.InvoiceNumber)).Append(Td(l.LineNumber)).Append(Td(l.Sku)).Append(Td(l.Description))
                    .Append(Td(l.LineKind)).Append(TdNum(l.Quantity, 0)).Append(TdNum(l.UnitPrice))
                    .Append(TdNum(l.DiscountAmount)).Append(TdNum(l.LineSubtotal)).Append(TdNum(l.TaxRate))
                    .Append(TdNum(l.TaxAmount)).Append(TdNum(l.LineTotal))
                    .Append(TdNum(l.LineCost)).Append(TdNum(l.LineProfit))
                    .Append("</tr>");
            }
            if (bundle.Lines.Count > 2000)
                sb.Append($"<tr><td colspan=\"14\">… و {bundle.Lines.Count - 2000} سطر إضافي (راجع Excel)</td></tr>");
            sb.Append("</table>");
        }

        if (bundle.Payments.Count > 0)
        {
            sb.Append("<h2>المدفوعات</h2><table><tr>");
            foreach (var h in new[] { "رقم الدفع", "التاريخ", "الفاتورة", "العميل", "الطريقة", "المبلغ", "مرجع" })
                sb.Append($"<th>{h}</th>");
            sb.Append("</tr>");
            foreach (var p in bundle.Payments)
            {
                sb.Append("<tr>")
                    .Append(Td(p.PaymentNumber)).Append(Td(p.PaymentDate)).Append(Td(p.InvoiceNumber))
                    .Append(Td(p.CustomerName)).Append(Td(p.MethodName)).Append(TdNum(p.Amount))
                    .Append(Td(p.ReferenceNumber)).Append("</tr>");
            }
            sb.Append("</table>");
        }

        sb.Append("<script>window.print()</script></body></html>");
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static void BuildSummarySheet(XLWorkbook wb, SalesInvoicesExportBundleDto bundle)
    {
        var ws = wb.Worksheets.Add("ملخص");
        ws.RightToLeft = true;
        var totals = CalcTotals(bundle.Invoices);

        ws.Cell(1, 1).Value = "تقرير فواتير المبيعات";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Cell(2, 1).Value = "الفرع";
        ws.Cell(2, 2).Value = bundle.BranchName;
        ws.Cell(3, 1).Value = "الفترة";
        ws.Cell(3, 2).Value = FormatPeriod(bundle.DateFrom, bundle.DateTo);
        ws.Cell(4, 1).Value = "تاريخ التصدير";
        ws.Cell(4, 2).Value = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm", N2);
        ws.Cell(5, 1).Value = "عدد الفواتير";
        ws.Cell(5, 2).Value = bundle.ExportedCount;
        ws.Cell(6, 1).Value = "إجمالي مطابق للفلتر";
        ws.Cell(6, 2).Value = bundle.TotalMatched;

        var rows = new (string Label, decimal Value)[]
        {
            ("المجموع قبل الخصم والضريبة", totals.Subtotal),
            ("إجمالي الخصومات", totals.DiscountAmount),
            ("صافي قبل الضريبة", totals.NetExTax),
            ("ضريبة القيمة المضافة 15%", totals.TaxAmount),
            ("إجمالي المبيعات (شامل الضريبة)", totals.GrandTotal),
            ("إجمالي المدفوع", totals.PaidAmount),
            ("إجمالي المتبقي (ذمم مدينة)", totals.BalanceDue),
            ("تكلفة البضاعة المباعة (COGS)", totals.CogsTotal),
            ("إجمالي الربح الإجمالي", totals.GrossProfit),
            ("إجمالي المرتجعات", totals.ReturnsTotal),
            ("صافي المبيعات بعد المرتجعات", totals.GrandTotal - totals.ReturnsTotal),
        };

        var r = 8;
        ws.Cell(r, 1).Value = "البيان";
        ws.Cell(r, 2).Value = "المبلغ (ر.س)";
        ws.Range(r, 1, r, 2).Style.Font.Bold = true;
        r++;
        foreach (var row in rows)
        {
            ws.Cell(r, 1).Value = row.Label;
            ws.Cell(r, 2).Value = row.Value;
            ws.Cell(r, 2).Style.NumberFormat.Format = "#,##0.00";
            r++;
        }

        ws.Columns().AdjustToContents();
    }

    private static void BuildInvoicesSheet(XLWorkbook wb, SalesInvoicesExportBundleDto bundle)
    {
        var ws = wb.Worksheets.Add("الفواتير");
        ws.RightToLeft = true;
        var headers = new[]
        {
            "رقم الفاتورة", "تاريخ الفاتورة", "تاريخ الاستحقاق", "تاريخ الترحيل",
            "نوع الفاتورة", "حالة الفاتورة", "حالة الدفع",
            "رقم العميل", "اسم العميل", "جوال العميل", "الرقم الضريبي",
            "رقم المركبة", "لوحة المركبة", "رقم أمر الصيانة",
            "المجموع الفرعي", "خصم الفاتورة", "صافي قبل الضريبة", "ضريبة 15%", "الإجمالي",
            "المدفوع", "المتبقي", "تكلفة البضاعة", "إجمالي الربح", "هامش الربح %",
            "إجمالي المرتجعات", "طرق الدفع", "ملاحظات",
        };
        WriteHeaderRow(ws, headers);

        var r = 2;
        foreach (var i in bundle.Invoices)
        {
            var netExTax = i.Subtotal - i.DiscountAmount;
            var margin = netExTax > 0 ? i.GrossProfit / netExTax * 100 : 0;
            var c = 1;
            ws.Cell(r, c++).Value = i.InvoiceNumber;
            ws.Cell(r, c++).Value = i.InvoiceDate.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, c++).Value = i.DueDate?.ToString("yyyy-MM-dd", N2) ?? "";
            ws.Cell(r, c++).Value = i.PostedAt?.ToString("yyyy-MM-dd HH:mm", N2) ?? "";
            ws.Cell(r, c++).Value = InvoiceTypeLabel(i.InvoiceType);
            ws.Cell(r, c++).Value = InvoiceStatusLabel(i.Status);
            ws.Cell(r, c++).Value = PaymentStatusLabel(i.PaymentStatus);
            ws.Cell(r, c++).Value = i.CustomerId;
            ws.Cell(r, c++).Value = i.CustomerName ?? "";
            ws.Cell(r, c++).Value = i.CustomerPhone ?? "";
            ws.Cell(r, c++).Value = i.CustomerTaxNumber ?? "";
            ws.Cell(r, c++).Value = i.VehicleId;
            ws.Cell(r, c++).Value = i.VehiclePlate ?? "";
            ws.Cell(r, c++).Value = i.ServiceOrderId;
            SetMoney(ws.Cell(r, c++), i.Subtotal);
            SetMoney(ws.Cell(r, c++), i.DiscountAmount);
            SetMoney(ws.Cell(r, c++), netExTax);
            SetMoney(ws.Cell(r, c++), i.TaxAmount);
            SetMoney(ws.Cell(r, c++), i.GrandTotal);
            SetMoney(ws.Cell(r, c++), i.PaidAmount);
            SetMoney(ws.Cell(r, c++), i.BalanceDue);
            SetMoney(ws.Cell(r, c++), i.CogsTotal);
            SetMoney(ws.Cell(r, c++), i.GrossProfit);
            ws.Cell(r, c++).Value = margin;
            ws.Cell(r, c - 1).Style.NumberFormat.Format = "0.00";
            SetMoney(ws.Cell(r, c++), i.ReturnsTotal);
            ws.Cell(r, c++).Value = i.PaymentMethodsSummary ?? "";
            ws.Cell(r, c).Value = i.Notes ?? "";
            r++;
        }

        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(1);
    }

    private static void BuildLinesSheet(XLWorkbook wb, SalesInvoicesExportBundleDto bundle)
    {
        var ws = wb.Worksheets.Add("بنود الفواتير");
        ws.RightToLeft = true;
        var headers = new[]
        {
            "رقم الفاتورة", "تاريخ الفاتورة", "رقم السطر", "SKU", "باركود", "الوصف", "نوع البند",
            "الكمية", "الوحدة", "سعر الوحدة", "خصم السطر", "قبل الضريبة", "نسبة الضريبة %",
            "مبلغ الضريبة", "إجمالي السطر", "تكلفة السطر", "ربح السطر",
        };
        WriteHeaderRow(ws, headers);

        var r = 2;
        foreach (var l in bundle.Lines)
        {
            var c = 1;
            ws.Cell(r, c++).Value = l.InvoiceNumber;
            ws.Cell(r, c++).Value = l.InvoiceDate.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, c++).Value = l.LineNumber;
            ws.Cell(r, c++).Value = l.Sku ?? "";
            ws.Cell(r, c++).Value = l.Barcode ?? "";
            ws.Cell(r, c++).Value = l.Description;
            ws.Cell(r, c++).Value = l.LineKind;
            ws.Cell(r, c++).Value = l.Quantity;
            ws.Cell(r, c++).Value = l.UnitOfMeasure;
            SetMoney(ws.Cell(r, c++), l.UnitPrice);
            SetMoney(ws.Cell(r, c++), l.DiscountAmount);
            SetMoney(ws.Cell(r, c++), l.LineSubtotal);
            ws.Cell(r, c++).Value = l.TaxRate;
            SetMoney(ws.Cell(r, c++), l.TaxAmount);
            SetMoney(ws.Cell(r, c++), l.LineTotal);
            SetMoney(ws.Cell(r, c++), l.LineCost);
            SetMoney(ws.Cell(r, c++), l.LineProfit);
            r++;
        }

        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(1);
    }

    private static void BuildPaymentsSheet(XLWorkbook wb, SalesInvoicesExportBundleDto bundle)
    {
        var ws = wb.Worksheets.Add("المدفوعات");
        ws.RightToLeft = true;
        WriteHeaderRow(ws, new[] { "رقم الدفع", "تاريخ الدفع", "رقم الفاتورة", "العميل", "طريقة الدفع", "المبلغ", "المرجع" });

        var r = 2;
        foreach (var p in bundle.Payments)
        {
            ws.Cell(r, 1).Value = p.PaymentNumber;
            ws.Cell(r, 2).Value = p.PaymentDate.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, 3).Value = p.InvoiceNumber;
            ws.Cell(r, 4).Value = p.CustomerName ?? "";
            ws.Cell(r, 5).Value = p.MethodName;
            SetMoney(ws.Cell(r, 6), p.Amount);
            ws.Cell(r, 7).Value = p.ReferenceNumber ?? "";
            r++;
        }

        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(1);
    }

    private static void BuildReturnsSheet(XLWorkbook wb, SalesInvoicesExportBundleDto bundle)
    {
        var ws = wb.Worksheets.Add("المرتجعات");
        ws.RightToLeft = true;
        WriteHeaderRow(ws, new[] { "رقم المرتجع", "تاريخ المرتجع", "الفاتورة الأصلية", "العميل", "المبلغ", "السبب", "الحالة" });

        var r = 2;
        foreach (var ret in bundle.Returns)
        {
            ws.Cell(r, 1).Value = ret.ReturnNumber;
            ws.Cell(r, 2).Value = ret.ReturnDate.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, 3).Value = ret.InvoiceNumber;
            ws.Cell(r, 4).Value = ret.CustomerName ?? "";
            SetMoney(ws.Cell(r, 5), ret.GrandTotal);
            ws.Cell(r, 6).Value = ret.Reason ?? "";
            ws.Cell(r, 7).Value = ret.Status == 2 ? "مُرحّل" : "مسودة";
            r++;
        }

        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(1);
    }

    private static void WriteHeaderRow(IXLWorksheet ws, string[] headers) =>
        WriteHeaderRowAt(ws, headers, 1);

    private static void SetMoney(IXLCell cell, decimal? value)
    {
        cell.Value = value ?? 0;
        cell.Style.NumberFormat.Format = "#,##0.00";
    }

    private static ExportTotals CalcTotals(IReadOnlyList<SalesInvoiceExportHeaderDto> inv) =>
        new(
            inv.Sum(i => i.Subtotal),
            inv.Sum(i => i.DiscountAmount),
            inv.Sum(i => i.Subtotal - i.DiscountAmount),
            inv.Sum(i => i.TaxAmount),
            inv.Sum(i => i.GrandTotal),
            inv.Sum(i => i.PaidAmount),
            inv.Sum(i => i.BalanceDue),
            inv.Sum(i => i.CogsTotal),
            inv.Sum(i => i.GrossProfit),
            inv.Sum(i => i.ReturnsTotal));

    private sealed record ExportTotals(
        decimal Subtotal,
        decimal DiscountAmount,
        decimal NetExTax,
        decimal TaxAmount,
        decimal GrandTotal,
        decimal PaidAmount,
        decimal BalanceDue,
        decimal CogsTotal,
        decimal GrossProfit,
        decimal ReturnsTotal);

    private static string FormatPeriod(DateOnly? from, DateOnly? to) =>
        from.HasValue || to.HasValue
            ? $"{from?.ToString("yyyy-MM-dd", N2) ?? "…"} — {to?.ToString("yyyy-MM-dd", N2) ?? "…"}"
            : "كل الفترات";

    private static void AppendSummaryCard(StringBuilder sb, string label, decimal value)
    {
        sb.Append("<div class=\"card\"><b>").Append(label).Append("</b><span class=\"num\">");
        sb.Append(value.ToString("N2", N2)).Append("</span></div>");
    }

    private static void AppendSummaryCard(StringBuilder sb, string label, int value)
    {
        sb.Append("<div class=\"card\"><b>").Append(label).Append("</b><span class=\"num\">");
        sb.Append(value).Append("</span></div>");
    }

    private static string Td(object? v) => $"<td>{System.Net.WebUtility.HtmlEncode(v?.ToString() ?? "—")}</td>";
    private static string TdNum(decimal? v, int d = 2) =>
        $"<td class=\"num\">{(v.HasValue ? v.Value.ToString($"N{d}", N2) : "—")}</td>";

    private static string InvoiceTypeLabel(byte t) => t switch
    {
        2 => "نقطة بيع",
        3 => "أمر خدمة",
        _ => "قياسية",
    };

    private static string InvoiceStatusLabel(byte s) => s switch
    {
        1 => "مسودة",
        2 => "مُرحّلة",
        3 => "مدفوعة جزئياً",
        4 => "مدفوعة",
        5 => "ملغاة",
        6 => "مُرجعة",
        _ => s.ToString(),
    };

    private static string PaymentStatusLabel(byte s) => s switch
    {
        1 => "غير مدفوعة",
        2 => "جزئي",
        3 => "مدفوعة",
        _ => s.ToString(),
    };
}
