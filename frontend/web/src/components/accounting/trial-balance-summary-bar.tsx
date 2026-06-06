"use client";

import { AlertTriangle, CheckCircle2 } from "lucide-react";
import { formatCurrency } from "@/lib/utils";
import type { TrialBalanceTotals } from "@/lib/accounting/trial-balance";
import { cn } from "@/lib/utils";

type Props = {
  totals: TrialBalanceTotals;
  asOf: string;
  className?: string;
};

export function TrialBalanceSummaryBar({ totals, asOf, className }: Props) {
  return (
    <div
      className={cn(
        "flex flex-col gap-3 rounded-lg border bg-muted/30 p-4 sm:flex-row sm:flex-wrap sm:items-center sm:justify-between",
        className,
      )}
    >
      <div className="text-sm text-muted-foreground">
        ميزان المراجعة <span className="font-medium text-foreground">كما في {asOf}</span>
        <span className="mx-2">·</span>
        {totals.lineCount} حساب
      </div>
      <div className="flex flex-wrap items-center gap-4 text-sm tabular-nums">
        <span>
          <span className="text-muted-foreground">إجمالي المدين: </span>
          <span className="font-semibold">{formatCurrency(totals.totalDebit)}</span>
        </span>
        <span>
          <span className="text-muted-foreground">إجمالي الدائن: </span>
          <span className="font-semibold">{formatCurrency(totals.totalCredit)}</span>
        </span>
        <span
          className={cn(
            "flex items-center gap-1.5 font-medium",
            totals.isBalanced ? "text-emerald-600" : "text-rose-600",
          )}
        >
          {totals.isBalanced ? (
            <>
              <CheckCircle2 className="size-4" aria-hidden />
              متوازن
            </>
          ) : (
            <>
              <AlertTriangle className="size-4" aria-hidden />
              فرق: {formatCurrency(Math.abs(totals.difference))}
            </>
          )}
        </span>
      </div>
    </div>
  );
}
