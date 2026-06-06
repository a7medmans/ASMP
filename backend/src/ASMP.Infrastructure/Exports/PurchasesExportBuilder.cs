using System.Globalization;
using System.Text;
using ASMP.Application.Abstractions.Persistence;
using ASMP.Application.Modules.Purchases.Dtos;
using ClosedXML.Excel;

namespace ASMP.Infrastructure.Exports;

internal sealed partial class PurchasesExportBuilder : IPurchasesExportBuilder
{
    private static readonly CultureInfo N2 = CultureInfo.InvariantCulture;

    public byte[] BuildExcel(PurchaseInvoicesExportBundleDto bundle)
    {
        using var wb = new XLWorkbook();
        BuildSummarySheet(wb, bundle);
        BuildInvoicesSheet(wb, bundle);
        BuildLinesSheet(wb, bundle);
        BuildPaymentsSheet(wb, bundle);
        if (bundle.Returns.Count > 0)
        {
            BuildReturnsSheet(wb, bundle);
            if (bundle.ReturnLines.Count > 0)
                BuildReturnLinesSheet(wb, bundle);
        }
        BuildSupplierSummarySheet(wb, bundle);
        if (bundle.OpenInvoices.Count > 0)
            BuildOpenApSheet(wb, bundle);
        BuildAgingSheet(wb, bundle);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] BuildPdfHtml(PurchaseInvoicesExportBundleDto bundle)
    {
        var period = FormatPeriod(bundle.DateFrom, bundle.DateTo);
        var inv = bundle.Invoices;
        var totals = CalcTotals(inv);

        var sb = new StringBuilder();
        sb.Append("""
            <!DOCTYPE html><html dir="rtl" lang="ar"><head><meta charset="utf-8"/>
            <title>تقرير فواتير الشراء</title>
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

        sb.Append("<h1>تقرير فواتير الشراء (AP)</h1>");
        sb.Append($"<div class=\"meta\">{bundle.BranchName} · الفترة: {period} · ");
        sb.Append($"معروض {bundle.ExportedCount} من {bundle.TotalMatched} فاتورة</div>");

        sb.Append("<div class=\"summary\">");
        AppendSummaryCard(sb, "إجمالي المشتريات", totals.GrandTotal);
        AppendSummaryCard(sb, "ضريبة المدخلات", totals.TaxAmount);
        AppendSummaryCard(sb, "المدفوع", totals.PaidAmount);
        AppendSummaryCard(sb, "المرتجعات", totals.ReturnsTotal);
        AppendSummaryCard(sb, "صافي بعد المرتجعات", totals.NetAfterReturns);
        AppendSummaryCard(sb, "المتبقي AP", totals.BalanceDue);
        sb.Append("</div>");

        sb.Append("<h2>ملخص الفواتير</h2><table><tr>");
        foreach (var h in new[]
        {
            "الفاتورة", "مرجع المورد", "المورد", "التاريخ", "الاستحقاق", "قبل الضريبة", "ضريبة",
            "إجمالي", "مدفوع", "مرتجعات", "متبقي", "حالة", "دفع"
        })
            sb.Append($"<th>{h}</th>");
        sb.Append("</tr>");

        foreach (var i in inv)
        {
            sb.Append("<tr>")
                .Append(Td(i.InvoiceNumber)).Append(Td(i.SupplierInvoiceNumber)).Append(Td(i.SupplierName))
                .Append(Td(i.InvoiceDate)).Append(Td(i.DueDate))
                .Append(TdNum(i.Subtotal)).Append(TdNum(i.TaxAmount)).Append(TdNum(i.GrandTotal))
                .Append(TdNum(i.PaidAmount)).Append(TdNum(i.ReturnsTotal)).Append(TdNum(i.BalanceDue))
                .Append(Td(StatusLabel(i.Status))).Append(Td(i.PaymentStatusLabel))
                .Append("</tr>");
        }
        sb.Append("</table>");

        if (bundle.Lines.Count > 0)
        {
            sb.Append("<h2>تفاصيل البنود</h2><table><tr>");
            foreach (var h in new[] { "الفاتورة", "SKU", "المنتج", "كمية", "تكلفة", "قبل ض", "ض%", "ضريبة", "إجمالي" })
                sb.Append($"<th>{h}</th>");
            sb.Append("</tr>");
            foreach (var l in bundle.Lines.Take(2000))
            {
                sb.Append("<tr>")
                    .Append(Td(l.InvoiceNumber)).Append(Td(l.Sku)).Append(Td(l.ProductName))
                    .Append(TdNum(l.Quantity, 0)).Append(TdNum(l.UnitCost)).Append(TdNum(l.LineSubtotal))
                    .Append(TdNum(l.TaxRate)).Append(TdNum(l.TaxAmount)).Append(TdNum(l.LineTotal))
                    .Append("</tr>");
            }
            sb.Append("</table>");
        }

        sb.Append("<script>window.print()</script></body></html>");
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static void BuildSummarySheet(XLWorkbook wb, PurchaseInvoicesExportBundleDto bundle)
    {
        var ws = wb.Worksheets.Add("ملخص");
        ws.RightToLeft = true;
        var totals = CalcTotals(bundle.Invoices);

        ws.Cell(1, 1).Value = "تقرير مشتريات / الذمم الدائنة (AP)";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;

        ws.Cell(2, 1).Value = "الفرع";
        ws.Cell(2, 2).Value = bundle.BranchName;
        ws.Cell(3, 1).Value = "الفترة";
        ws.Cell(3, 2).Value = FormatPeriod(bundle.DateFrom, bundle.DateTo);
        ws.Cell(4, 1).Value = "تاريخ التصدير (UTC)";
        ws.Cell(4, 2).Value = bundle.ExportedAtUtc.ToString("yyyy-MM-dd HH:mm", N2);
        ws.Cell(5, 1).Value = "عدد الفواتير المُصدّرة";
        ws.Cell(5, 2).Value = bundle.ExportedCount;
        ws.Cell(6, 1).Value = "إجمالي مطابق للفلتر";
        ws.Cell(6, 2).Value = bundle.TotalMatched;

        var r = 8;
        ws.Cell(r, 1).Value = "البيان";
        ws.Cell(r, 2).Value = "القيمة";
        ws.Range(r, 1, r, 2).Style.Font.Bold = true;
        r++;

        void MoneyRow(string label, decimal value)
        {
            ws.Cell(r, 1).Value = label;
            SetMoney(ws.Cell(r, 2), value);
            r++;
        }

        void CountRow(string label, int value)
        {
            ws.Cell(r, 1).Value = label;
            ws.Cell(r, 2).Value = value;
            r++;
        }

        MoneyRow("المجموع قبل الضريبة", totals.Subtotal);
        MoneyRow("ضريبة القيمة المضافة (مدخلات)", totals.TaxAmount);
        MoneyRow("إجمالي المشتريات (شامل الضريبة)", totals.GrandTotal);
        MoneyRow("إجمالي المدفوع للموردين", totals.PaidAmount);
        MoneyRow("إجمالي مرتجعات المشتريات", totals.ReturnsTotal);
        MoneyRow("صافي المشتريات بعد المرتجعات", totals.NetAfterReturns);
        MoneyRow("إجمالي المتبقي (AP)", totals.BalanceDue);
        CountRow("عدد الفواتير المفتوحة", bundle.OpenInvoices.Count);
        CountRow("عدد الموردين", bundle.SupplierSummaries.Count);
        CountRow("عدد بنود الفواتير", bundle.Lines.Count);
        CountRow("عدد سجلات الدفع", bundle.Payments.Count);

        if (bundle.ApAging.Count > 0)
        {
            r += 1;
            ws.Cell(r, 1).Value = "AP Aging — ملخص";
            ws.Cell(r, 1).Style.Font.Bold = true;
            r++;
            ws.Cell(r, 1).Value = "الفترة";
            ws.Cell(r, 2).Value = "عدد الفواتير";
            ws.Cell(r, 3).Value = "الرصيد";
            ws.Range(r, 1, r, 3).Style.Font.Bold = true;
            r++;
            foreach (var b in bundle.ApAging)
            {
                ws.Cell(r, 1).Value = b.BucketLabel;
                ws.Cell(r, 2).Value = b.InvoiceCount;
                SetMoney(ws.Cell(r, 3), b.TotalBalance);
                r++;
            }
        }

        ws.Columns().AdjustToContents();
    }

    private static void BuildInvoicesSheet(XLWorkbook wb, PurchaseInvoicesExportBundleDto bundle)
    {
        var ws = wb.Worksheets.Add("الفواتير");
        ws.RightToLeft = true;
        var headers = new[]
        {
            "رقم الفاتورة", "مرجع فاتورة المورد", "تاريخ الفاتورة", "تاريخ الاستحقاق", "تاريخ الترحيل",
            "حالة الفاتورة", "حالة الدفع", "أيام التأخير",
            "رمز المورد", "اسم المورد", "الرقم الضريبي", "جوال المورد", "جهة الاتصال", "مدة السداد (يوم)",
            "المجموع قبل الضريبة", "ضريبة 15%", "الإجمالي", "المدفوع", "مرتجعات", "صافي بعد المرتجعات", "المتبقي AP",
            "أمر شراء", "GRN", "رقم القيد", "طرق الدفع", "رابط المرفق", "ملاحظات",
        };
        WriteHeaderRow(ws, headers);

        var r = 2;
        foreach (var i in bundle.Invoices)
        {
            var c = 1;
            ws.Cell(r, c++).Value = i.InvoiceNumber;
            ws.Cell(r, c++).Value = i.SupplierInvoiceNumber ?? "";
            ws.Cell(r, c++).Value = i.InvoiceDate.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, c++).Value = i.DueDate?.ToString("yyyy-MM-dd", N2) ?? "";
            ws.Cell(r, c++).Value = i.PostedAt?.ToString("yyyy-MM-dd HH:mm", N2) ?? "";
            ws.Cell(r, c++).Value = StatusLabel(i.Status);
            ws.Cell(r, c++).Value = i.PaymentStatusLabel;
            ws.Cell(r, c++).Value = i.DaysOverdue.HasValue ? i.DaysOverdue.Value : "";
            ws.Cell(r, c++).Value = i.SupplierCode;
            ws.Cell(r, c++).Value = i.SupplierName;
            ws.Cell(r, c++).Value = i.SupplierTaxNumber ?? "";
            ws.Cell(r, c++).Value = i.SupplierPhone ?? "";
            ws.Cell(r, c++).Value = i.SupplierContactPerson ?? "";
            ws.Cell(r, c++).Value = i.PaymentTermsDays;
            SetMoney(ws.Cell(r, c++), i.Subtotal);
            SetMoney(ws.Cell(r, c++), i.TaxAmount);
            SetMoney(ws.Cell(r, c++), i.GrandTotal);
            SetMoney(ws.Cell(r, c++), i.PaidAmount);
            SetMoney(ws.Cell(r, c++), i.ReturnsTotal);
            SetMoney(ws.Cell(r, c++), i.NetAfterReturns);
            SetMoney(ws.Cell(r, c++), i.BalanceDue);
            ws.Cell(r, c++).Value = i.OrderNumber ?? "";
            ws.Cell(r, c++).Value = i.GrnNumber ?? "";
            ws.Cell(r, c++).Value = i.JournalEntryId.HasValue ? i.JournalEntryId.Value : "";
            ws.Cell(r, c++).Value = i.PaymentMethodsSummary ?? "";
            ws.Cell(r, c++).Value = i.AttachmentUrl ?? "";
            ws.Cell(r, c).Value = i.Notes ?? "";
            r++;
        }

        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(1);
    }

    private static void BuildLinesSheet(XLWorkbook wb, PurchaseInvoicesExportBundleDto bundle)
    {
        var ws = wb.Worksheets.Add("بنود الفواتير");
        ws.RightToLeft = true;
        var headers = new[]
        {
            "رقم الفاتورة", "تاريخ الفاتورة", "المورد", "رمز المورد", "رقم السطر",
            "SKU", "باركود", "اسم المنتج", "اسم المنتج (عربي)", "الوحدة",
            "الكمية", "تكلفة الوحدة", "قبل الضريبة", "نسبة الضريبة %", "مبلغ الضريبة", "إجمالي السطر",
        };
        WriteHeaderRow(ws, headers);

        var r = 2;
        foreach (var l in bundle.Lines)
        {
            var c = 1;
            ws.Cell(r, c++).Value = l.InvoiceNumber;
            ws.Cell(r, c++).Value = l.InvoiceDate.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, c++).Value = l.SupplierName;
            ws.Cell(r, c++).Value = l.SupplierCode;
            ws.Cell(r, c++).Value = l.LineNumber;
            ws.Cell(r, c++).Value = l.Sku ?? "";
            ws.Cell(r, c++).Value = l.Barcode ?? "";
            ws.Cell(r, c++).Value = l.ProductName;
            ws.Cell(r, c++).Value = l.ProductNameAr ?? "";
            ws.Cell(r, c++).Value = l.UnitOfMeasure;
            ws.Cell(r, c++).Value = l.Quantity;
            SetMoney(ws.Cell(r, c++), l.UnitCost);
            SetMoney(ws.Cell(r, c++), l.LineSubtotal);
            ws.Cell(r, c++).Value = l.TaxRate;
            SetMoney(ws.Cell(r, c++), l.TaxAmount);
            SetMoney(ws.Cell(r, c), l.LineTotal);
            r++;
        }

        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(1);
    }

    private static void BuildPaymentsSheet(XLWorkbook wb, PurchaseInvoicesExportBundleDto bundle)
    {
        var ws = wb.Worksheets.Add("مدفوعات الموردين");
        ws.RightToLeft = true;
        WriteHeaderRow(ws, new[]
        {
            "رقم الدفع", "تاريخ الدفع", "رقم الفاتورة", "المورد", "طريقة الدفع", "المبلغ المخصص", "مرجع الدفع",
        });

        var r = 2;
        foreach (var p in bundle.Payments)
        {
            ws.Cell(r, 1).Value = p.PaymentNumber;
            ws.Cell(r, 2).Value = p.PaymentDate.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, 3).Value = p.InvoiceNumber;
            ws.Cell(r, 4).Value = p.SupplierName;
            ws.Cell(r, 5).Value = p.MethodName;
            SetMoney(ws.Cell(r, 6), p.Amount);
            ws.Cell(r, 7).Value = p.ReferenceNumber ?? "";
            r++;
        }

        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(1);
    }

    private static void BuildReturnsSheet(XLWorkbook wb, PurchaseInvoicesExportBundleDto bundle)
    {
        var ws = wb.Worksheets.Add("مرتجعات المشتريات");
        ws.RightToLeft = true;
        WriteHeaderRow(ws, new[]
        {
            "رقم المرتجع", "تاريخ المرتجع", "الفاتورة الأصلية", "المورد",
            "قبل الضريبة", "ضريبة", "الإجمالي", "السبب", "رقم القيد",
        });

        var r = 2;
        foreach (var ret in bundle.Returns)
        {
            ws.Cell(r, 1).Value = ret.ReturnNumber;
            ws.Cell(r, 2).Value = ret.ReturnDate.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, 3).Value = ret.InvoiceNumber;
            ws.Cell(r, 4).Value = ret.SupplierName;
            SetMoney(ws.Cell(r, 5), ret.Subtotal);
            SetMoney(ws.Cell(r, 6), ret.TaxAmount);
            SetMoney(ws.Cell(r, 7), ret.GrandTotal);
            ws.Cell(r, 8).Value = ret.Reason ?? "";
            ws.Cell(r, 9).Value = ret.JournalEntryId.HasValue ? ret.JournalEntryId.Value : "";
            r++;
        }

        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(1);
    }

    private static void BuildReturnLinesSheet(XLWorkbook wb, PurchaseInvoicesExportBundleDto bundle)
    {
        var ws = wb.Worksheets.Add("بنود المرتجعات");
        ws.RightToLeft = true;
        WriteHeaderRow(ws, new[]
        {
            "رقم المرتجع", "الفاتورة", "تاريخ المرتجع", "المورد", "سطر", "SKU", "المنتج",
            "الكمية", "تكلفة", "ضريبة", "إجمالي",
        });

        var r = 2;
        foreach (var l in bundle.ReturnLines)
        {
            ws.Cell(r, 1).Value = l.ReturnNumber;
            ws.Cell(r, 2).Value = l.InvoiceNumber;
            ws.Cell(r, 3).Value = l.ReturnDate.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, 4).Value = l.SupplierName;
            ws.Cell(r, 5).Value = l.LineNumber;
            ws.Cell(r, 6).Value = l.Sku ?? "";
            ws.Cell(r, 7).Value = l.ProductName;
            ws.Cell(r, 8).Value = l.Quantity;
            SetMoney(ws.Cell(r, 9), l.UnitCost);
            SetMoney(ws.Cell(r, 10), l.TaxAmount);
            SetMoney(ws.Cell(r, 11), l.LineTotal);
            r++;
        }

        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(1);
    }

    private static void BuildSupplierSummarySheet(XLWorkbook wb, PurchaseInvoicesExportBundleDto bundle)
    {
        var ws = wb.Worksheets.Add("ملخص الموردين");
        ws.RightToLeft = true;
        WriteHeaderRow(ws, new[]
        {
            "رمز المورد", "اسم المورد", "الرقم الضريبي", "عدد الفواتير",
            "قبل الضريبة", "ضريبة", "إجمالي المشتريات", "المدفوع", "مرتجعات", "المتبقي AP",
        });

        var r = 2;
        foreach (var s in bundle.SupplierSummaries)
        {
            ws.Cell(r, 1).Value = s.SupplierCode;
            ws.Cell(r, 2).Value = s.SupplierName;
            ws.Cell(r, 3).Value = s.SupplierTaxNumber ?? "";
            ws.Cell(r, 4).Value = s.InvoiceCount;
            SetMoney(ws.Cell(r, 5), s.Subtotal);
            SetMoney(ws.Cell(r, 6), s.TaxAmount);
            SetMoney(ws.Cell(r, 7), s.GrandTotal);
            SetMoney(ws.Cell(r, 8), s.PaidAmount);
            SetMoney(ws.Cell(r, 9), s.ReturnsTotal);
            SetMoney(ws.Cell(r, 10), s.BalanceDue);
            r++;
        }

        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(1);
    }

    private static void BuildOpenApSheet(XLWorkbook wb, PurchaseInvoicesExportBundleDto bundle)
    {
        var ws = wb.Worksheets.Add("فواتير AP مفتوحة");
        ws.RightToLeft = true;
        WriteHeaderRow(ws, new[]
        {
            "رقم الفاتورة", "المورد", "الرقم الضريبي", "تاريخ الفاتورة", "الاستحقاق",
            "أيام التأخير", "الإجمالي", "المدفوع", "مرتجعات", "المتبقي", "حالة",
        });

        var r = 2;
        foreach (var o in bundle.OpenInvoices)
        {
            ws.Cell(r, 1).Value = o.InvoiceNumber;
            ws.Cell(r, 2).Value = o.SupplierName;
            ws.Cell(r, 3).Value = o.SupplierTaxNumber ?? "";
            ws.Cell(r, 4).Value = o.InvoiceDate.ToString("yyyy-MM-dd", N2);
            ws.Cell(r, 5).Value = o.DueDate?.ToString("yyyy-MM-dd", N2) ?? "";
            ws.Cell(r, 6).Value = o.DaysOverdue.HasValue ? o.DaysOverdue.Value : "";
            SetMoney(ws.Cell(r, 7), o.GrandTotal);
            SetMoney(ws.Cell(r, 8), o.PaidAmount);
            SetMoney(ws.Cell(r, 9), o.ReturnsTotal);
            SetMoney(ws.Cell(r, 10), o.BalanceDue);
            ws.Cell(r, 11).Value = StatusLabel(o.Status);
            r++;
        }

        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(1);
    }

    private static void BuildAgingSheet(XLWorkbook wb, PurchaseInvoicesExportBundleDto bundle)
    {
        var ws = wb.Worksheets.Add("AP Aging");
        ws.RightToLeft = true;
        WriteHeaderRow(ws, new[] { "فترة Aging", "عدد الفواتير", "إجمالي الرصيد" });

        var r = 2;
        foreach (var b in bundle.ApAging)
        {
            ws.Cell(r, 1).Value = b.BucketLabel;
            ws.Cell(r, 2).Value = b.InvoiceCount;
            SetMoney(ws.Cell(r, 3), b.TotalBalance);
            r++;
        }

        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(1);
    }

    private static void WriteHeaderRow(IXLWorksheet ws, string[] headers)
    {
        for (var i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#E8EEF7");
        }
    }

    private static void SetMoney(IXLCell cell, decimal? value)
    {
        cell.Value = value ?? 0;
        cell.Style.NumberFormat.Format = "#,##0.00";
    }

    private static ExportTotals CalcTotals(IReadOnlyList<PurchaseInvoiceExportHeaderDto> inv) =>
        new(
            inv.Sum(i => i.Subtotal),
            inv.Sum(i => i.TaxAmount),
            inv.Sum(i => i.GrandTotal),
            inv.Sum(i => i.PaidAmount),
            inv.Sum(i => i.ReturnsTotal),
            inv.Sum(i => i.NetAfterReturns),
            inv.Sum(i => i.BalanceDue));

    private sealed record ExportTotals(
        decimal Subtotal,
        decimal TaxAmount,
        decimal GrandTotal,
        decimal PaidAmount,
        decimal ReturnsTotal,
        decimal NetAfterReturns,
        decimal BalanceDue);

    private static string FormatPeriod(DateOnly? from, DateOnly? to) =>
        from.HasValue || to.HasValue
            ? $"{from?.ToString("yyyy-MM-dd", N2) ?? "…"} — {to?.ToString("yyyy-MM-dd", N2) ?? "…"}"
            : "كل الفترات";

    private static string StatusLabel(byte status) => status switch
    {
        1 => "مسودة",
        2 => "مُرحّلة",
        3 => "مدفوعة جزئياً",
        4 => "مدفوعة",
        5 => "ملغاة",
        6 => "مرتجعة",
        _ => "—",
    };

    private static void AppendSummaryCard(StringBuilder sb, string label, decimal value)
    {
        sb.Append("<div class=\"card\"><b>").Append(label).Append("</b><span class=\"num\">")
            .Append(value.ToString("N2", N2)).Append("</span></div>");
    }

    private static string Td(object? v) => $"<td>{System.Net.WebUtility.HtmlEncode(v?.ToString() ?? "—")}</td>";

    private static string TdNum(decimal v, int decimals = 2) =>
        $"<td class=\"num\">{v.ToString(decimals == 0 ? "N0" : "N2", N2)}</td>";
}
