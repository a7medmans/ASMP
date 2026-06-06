"use client";

import { ArrowDown, ArrowUp, Minus } from "lucide-react";
import { ContentCard } from "@/components/shared";
import type { ProfitLossResult } from "@/lib/api/accounting";
import { formatVariancePercent, variancePercent } from "@/lib/accounting/period-comparison";
import { cn, formatCurrency } from "@/lib/utils";

type Props = {
  current?: ProfitLossResult;
  previous?: ProfitLossResult;
  priorFrom?: string;
  priorTo?: string;
  loading?: boolean;
};

type MetricKey = "totalRevenue" | "totalExpenses" | "netProfit";

const metricLabels: Record<MetricKey, string> = {
  totalRevenue: "إجمالي الإيرادات",
  totalExpenses: "المصروفات والتكلفة",
  netProfit: "صافي الربح / الخسارة",
};

function MetricDelta({ current, previous, invertGood }: { current: number; previous: number; invertGood?: boolean }) {
  const delta = current - previous;
  const pct = variancePercent(current, previous);
  const improved = invertGood ? delta <= 0 : delta >= 0;
  const Icon = delta > 0 ? ArrowUp : delta < 0 ? ArrowDown : Minus;

  return (
    <div className="flex flex-wrap items-center gap-2 text-xs mt-2">
      <span
        className={cn(
          "inline-flex items-center gap-0.5 font-medium tabular-nums",
          improved ? "text-emerald-600" : delta === 0 ? "text-muted-foreground" : "text-rose-600",
        )}
      >
        <Icon className="size-3.5" />
        {delta >= 0 ? "+" : ""}
        {formatCurrency(delta)}
      </span>
      <span className="text-muted-foreground">({formatVariancePercent(pct)} عن الفترة السابقة)</span>
    </div>
  );
}

export function AccountingPlPeriodComparison({ current, previous, priorFrom, priorTo, loading }: Props) {
  if (loading) {
    return (
      <ContentCard title="مقارنة الفترات" className="p-4">
        <p className="text-sm text-muted-foreground">جاري تحميل مقارنة الفترة السابقة…</p>
      </ContentCard>
    );
  }

  if (!current) return null;

  const priorLabel =
    previous && priorFrom && priorTo ? `الفترة السابقة: ${priorFrom} → ${priorTo}` : "لا توجد بيانات للفترة السابقة";

  return (
    <ContentCard title="مقارنة الفترات" className="p-4">
      <p className="text-xs text-muted-foreground mb-4">{priorLabel}</p>
      <div className="grid gap-4 md:grid-cols-3">
        {(Object.keys(metricLabels) as MetricKey[]).map((key) => {
          const cur = current[key];
          const prev = previous?.[key] ?? 0;
          const invertGood = key === "totalExpenses";
          return (
            <div key={key} className="rounded-lg border bg-card/50 p-3">
              <p className="text-sm text-muted-foreground">{metricLabels[key]}</p>
              <p className="text-lg font-semibold tabular-nums mt-1">{formatCurrency(cur)}</p>
              {previous ? (
                <>
                  <p className="text-xs text-muted-foreground mt-1 tabular-nums">كان: {formatCurrency(prev)}</p>
                  <MetricDelta current={cur} previous={prev} invertGood={invertGood} />
                </>
              ) : (
                <p className="text-xs text-muted-foreground mt-2">—</p>
              )}
            </div>
          );
        })}
      </div>
    </ContentCard>
  );
}
