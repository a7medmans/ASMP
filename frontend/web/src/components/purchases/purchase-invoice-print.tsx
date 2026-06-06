"use client";

import { formatCurrency } from "@/lib/utils";
import { purchaseStatusLabels, type PurchaseInvoiceDetail } from "@/lib/api/purchases";

export function printPurchaseInvoice(inv: PurchaseInvoiceDetail) {
  const linesHtml = inv.lines
    .map(
      (l) =>
        `<tr>
          <td>${l.productName}</td>
          <td dir="ltr">${l.sku ?? "—"}</td>
          <td>${l.quantity}</td>
          <td>${formatCurrency(l.unitCost)}</td>
          <td>${formatCurrency(l.taxAmount ?? 0)}</td>
          <td>${formatCurrency(l.lineTotal)}</td>
        </tr>`,
    )
    .join("");

  const html = `<!DOCTYPE html>
<html dir="rtl" lang="ar">
<head>
  <meta charset="utf-8"/>
  <title>فاتورة شراء ${inv.invoiceNumber}</title>
  <style>
    body { font-family: Tahoma, Arial, sans-serif; padding: 24px; color: #111; }
    h1 { font-size: 1.25rem; margin: 0 0 4px; }
    .meta { color: #555; font-size: 0.875rem; margin-bottom: 16px; }
    table { width: 100%; border-collapse: collapse; font-size: 0.875rem; }
    th, td { border: 1px solid #ddd; padding: 8px; text-align: right; }
    th { background: #f5f5f5; }
    .totals { margin-top: 16px; max-width: 280px; margin-right: auto; }
    .totals div { display: flex; justify-content: space-between; padding: 4px 0; }
    .totals .grand { font-weight: bold; border-top: 1px solid #ccc; padding-top: 8px; margin-top: 4px; }
  </style>
</head>
<body>
  <h1>فاتورة شراء ${inv.invoiceNumber}</h1>
  <div class="meta">
    ${inv.supplierName}${inv.supplierInvoiceNumber ? ` · مرجع المورد: ${inv.supplierInvoiceNumber}` : ""}<br/>
    التاريخ: ${inv.invoiceDate}${inv.dueDate ? ` · الاستحقاق: ${inv.dueDate}` : ""}<br/>
    الحالة: ${purchaseStatusLabels[inv.status] ?? inv.status}
  </div>
  <table>
    <thead>
      <tr>
        <th>المنتج</th><th>SKU</th><th>الكمية</th><th>التكلفة</th><th>الضريبة</th><th>الإجمالي</th>
      </tr>
    </thead>
    <tbody>${linesHtml}</tbody>
  </table>
  <div class="totals">
    <div><span>المجموع</span><span>${formatCurrency(inv.subtotal)}</span></div>
    <div><span>الضريبة</span><span>${formatCurrency(inv.taxAmount)}</span></div>
    <div class="grand"><span>الإجمالي</span><span>${formatCurrency(inv.grandTotal)}</span></div>
    <div><span>المدفوع</span><span>${formatCurrency(inv.paidAmount)}</span></div>
    <div><span>المتبقي</span><span>${formatCurrency(inv.balanceDue)}</span></div>
  </div>
  ${inv.notes ? `<p style="margin-top:16px;font-size:0.875rem"><strong>ملاحظات:</strong> ${inv.notes}</p>` : ""}
  <script>window.onload = () => { window.print(); window.onafterprint = () => window.close(); };</script>
</body>
</html>`;

  const w = window.open("", "_blank", "width=800,height=600");
  if (!w) return;
  w.document.write(html);
  w.document.close();
}
