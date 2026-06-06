"use client";

import { AlertTriangle } from "lucide-react";
import { formatCurrency } from "@/lib/utils";
import type { PurchasePriceVariance } from "@/lib/api/purchases";

const sourceLabels: Record<string, string> = {
  last_purchase: "آخر شراء",
  weighted_avg: "متوسط مرجّح",
  cost_price: "سعر التكلفة",
};

type Props = {
  variances: PurchasePriceVariance[];
};

export function PurchasePriceVarianceBanner({ variances }: Props) {
  if (variances.length === 0) return null;

  return (
    <div className="rounded-lg border border-amber-500/40 bg-amber-50 dark:bg-amber-950/20 p-3 space-y-2">
      <p className="text-sm font-medium text-amber-800 dark:text-amber-300 flex items-center gap-1.5">
        <AlertTriangle className="h-4 w-4 shrink-0" />
        تنبيه: فرق سعر أكثر من 10% عن المرجع
      </p>
      <ul className="text-xs space-y-1 text-amber-900 dark:text-amber-200">
        {variances.map((v) => (
          <li key={v.productId}>
            {v.productName}: {formatCurrency(v.newCost)} مقابل {formatCurrency(v.baselineCost)} (
            {sourceLabels[v.baselineSource] ?? v.baselineSource}) — فرق {v.variancePercent}%
          </li>
        ))}
      </ul>
    </div>
  );
}
