"use client";

import type { PosReceipt } from "@/lib/api/pos";
import { formatCurrency, formatNumber } from "@/lib/utils";

export function ReceiptPrint({ receipt }: { receipt: PosReceipt }) {
  const lines = receipt.lines ?? [];
  const payments = receipt.payments ?? [];
  const paidAmount = receipt.paidAmount ?? 0;
  const grandTotal = receipt.grandTotal ?? 0;
  const balanceDue = Math.max(0, grandTotal - paidAmount);

  return (
    <div id="pos-receipt" className="hidden print:block print:w-[80mm] print:text-[11px] print:text-black print:bg-white">
      <div className="text-center font-bold text-sm mb-2">{receipt.branchName}</div>
      <div className="text-center text-xs mb-3">فاتورة نقطة بيع</div>
      <div className="flex justify-between text-xs mb-1">
        <span>{receipt.invoiceNumber}</span>
        <span>{receipt.invoiceDate}</span>
      </div>
      {receipt.customerName && (
        <div className="text-xs mb-1">العميل: {receipt.customerName}</div>
      )}
      {receipt.vehiclePlate && (
        <div className="text-xs mb-2">المركبة: {receipt.vehiclePlate}</div>
      )}
      <hr className="border-dashed border-black my-2" />
      <table className="w-full text-xs">
        <tbody>
          {lines.map((l, i) => (
            <tr key={i}>
              <td className="py-0.5">
                <div>{l.description}</div>
                <div className="text-[10px] opacity-80">
                  {formatNumber(l.quantity, 0)} × {formatCurrency(l.unitPrice)}
                </div>
              </td>
              <td className="text-left align-top py-0.5">{formatCurrency(l.lineTotal)}</td>
            </tr>
          ))}
        </tbody>
      </table>
      <hr className="border-dashed border-black my-2" />
      <div className="text-xs space-y-0.5">
        <div className="flex justify-between">
          <span>المجموع</span>
          <span>{formatCurrency(receipt.subtotal)}</span>
        </div>
        {receipt.discountAmount > 0 && (
          <div className="flex justify-between">
            <span>خصم</span>
            <span>-{formatCurrency(receipt.discountAmount)}</span>
          </div>
        )}
        <div className="flex justify-between">
          <span>ضريبة</span>
          <span>{formatCurrency(receipt.taxAmount)}</span>
        </div>
        <div className="flex justify-between font-bold text-sm mt-1">
          <span>الإجمالي</span>
          <span>{formatCurrency(receipt.grandTotal)}</span>
        </div>
      </div>
      {payments.length > 0 && (
        <>
          <hr className="border-dashed border-black my-2" />
          <div className="text-xs font-semibold mb-1">طرق الدفع</div>
          {payments.map((p, i) => (
            <div key={i} className="flex justify-between text-xs gap-2">
              <span className="min-w-0">
                {p.methodName}
                {p.referenceNumber ? (
                  <span className="block text-[10px] opacity-80" dir="ltr">
                    {p.referenceNumber}
                  </span>
                ) : null}
              </span>
              <span className="shrink-0">{formatCurrency(p.amount)}</span>
            </div>
          ))}
        </>
      )}
      <hr className="border-dashed border-black my-2" />
      <div className="text-xs space-y-0.5">
        <div className="flex justify-between">
          <span>المدفوع</span>
          <span>{formatCurrency(paidAmount)}</span>
        </div>
        {balanceDue > 0.01 && (
          <div className="flex justify-between font-semibold">
            <span>المتبقي</span>
            <span>{formatCurrency(balanceDue)}</span>
          </div>
        )}
      </div>
      <div className="text-center text-[10px] mt-4">شكراً لزيارتكم</div>
    </div>
  );
}

export function printReceipt() {
  window.print();
}
