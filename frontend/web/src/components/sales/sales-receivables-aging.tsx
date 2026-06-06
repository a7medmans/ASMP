"use client";

import { formatCurrency } from "@/lib/utils";
import type { ReceivablesAgingReport } from "@/lib/api/sales";
import { cn } from "@/lib/utils";

type Props = {
  report: ReceivablesAgingReport | undefined;
  isLoading: boolean;
  onBucketClick?: (bucketKey: string) => void;
};

const bucketFilterMap: Record<string, "follow-up" | "overdue" | "due-today" | null> = {
  current: "follow-up",
  "1-30": "overdue",
  "31-60": "overdue",
  "61-90": "overdue",
  "90+": "overdue",
  "no-date": "follow-up",
};

export function getAgingBucketFilter(bucketKey: string) {
  return bucketFilterMap[bucketKey] ?? "follow-up";
}

export function SalesReceivablesAging({ report, isLoading, onBucketClick }: Props) {
  if (isLoading || !report || report.buckets.length === 0) return null;

  return (
    <div className="rounded-lg border bg-card p-4 space-y-3">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div>
          <p className="font-medium text-sm">أعمار الذمم المدينة</p>
          <p className="text-xs text-muted-foreground">
            {report.totalInvoices} فاتورة · إجمالي {formatCurrency(report.totalOutstanding)}
          </p>
        </div>
      </div>
      <div className="grid gap-2 sm:grid-cols-2 lg:grid-cols-3">
        {report.buckets.map((b) => (
          <button
            key={b.key}
            type="button"
            className={cn(
              "rounded-md border p-3 text-right text-sm transition-colors hover:bg-muted/50",
              onBucketClick && "cursor-pointer",
            )}
            onClick={() => onBucketClick?.(b.key)}
          >
            <p className="font-medium">{b.label}</p>
            <p className="text-xs text-muted-foreground mt-0.5">{b.invoiceCount} فاتورة</p>
            <p className="text-base font-semibold tabular-nums mt-1">{formatCurrency(b.totalBalance)}</p>
          </button>
        ))}
      </div>
    </div>
  );
}
