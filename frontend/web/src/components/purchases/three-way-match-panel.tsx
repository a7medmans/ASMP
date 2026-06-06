"use client";

import { AlertTriangle, CheckCircle2 } from "lucide-react";
import { ContentCard } from "@/components/shared";
import type { ThreeWayMatchReport } from "@/lib/api/purchases";
import { formatCurrency } from "@/lib/utils";

type Props = {
  match: ThreeWayMatchReport | null | undefined;
};

export function ThreeWayMatchPanel({ match }: Props) {
  if (!match || match.lines.length === 0) return null;

  return (
    <ContentCard title="المطابقة الثلاثية (PO — GRN — فاتورة)" className="space-y-3">
      <div className="flex items-center gap-2 text-sm">
        {match.isFullyMatched ? (
          <>
            <CheckCircle2 className="h-4 w-4 text-emerald-600" />
            <span className="text-emerald-700 dark:text-emerald-400">مطابقة كاملة</span>
          </>
        ) : (
          <>
            <AlertTriangle className="h-4 w-4 text-amber-600" />
            <span className="text-amber-700 dark:text-amber-400">توجد فروقات</span>
          </>
        )}
        {match.orderNumber && <span className="text-muted-foreground">· {match.orderNumber}</span>}
        {match.grnNumber && <span className="text-muted-foreground">· {match.grnNumber}</span>}
      </div>

      {match.alerts.length > 0 && (
        <ul className="text-sm text-amber-800 dark:text-amber-200 bg-amber-50 dark:bg-amber-950/30 rounded-md p-3 space-y-1">
          {match.alerts.map((a, i) => (
            <li key={i}>• {a}</li>
          ))}
        </ul>
      )}

      <div className="overflow-x-auto">
        <table className="w-full text-sm">
          <thead>
            <tr className="border-b text-muted-foreground">
              <th className="text-right py-2">المنتج</th>
              <th className="text-right py-2">أمر</th>
              <th className="text-right py-2">استلام</th>
              <th className="text-right py-2">فاتورة</th>
              <th className="text-right py-2">سعر الأمر</th>
              <th className="text-right py-2">سعر الفاتورة</th>
            </tr>
          </thead>
          <tbody>
            {match.lines.map((l) => (
              <tr key={l.poLineId} className={`border-b ${l.qtyMismatch || l.priceMismatch ? "bg-amber-50/50 dark:bg-amber-950/10" : ""}`}>
                <td className="py-2">{l.productName}</td>
                <td className="py-2 tabular-nums">{l.orderedQty}</td>
                <td className="py-2 tabular-nums">{l.receivedQty}</td>
                <td className="py-2 tabular-nums">{l.invoicedQty}</td>
                <td className="py-2 tabular-nums">{formatCurrency(l.poUnitCost)}</td>
                <td className="py-2 tabular-nums">{formatCurrency(l.invoiceUnitCost)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </ContentCard>
  );
}
