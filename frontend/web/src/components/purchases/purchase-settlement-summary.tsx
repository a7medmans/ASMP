"use client";

import { cn, formatCurrency } from "@/lib/utils";
import type { SupplierCreditBreakdown } from "@/lib/purchases/purchase-payment";

type Props = {
  totalDue: number;
  availableCredit: number;
  breakdown: SupplierCreditBreakdown;
  className?: string;
};

export function PurchaseSettlementSummary({ totalDue, availableCredit, breakdown, className }: Props) {
  return (
    <div className={cn("rounded-lg border bg-muted/30 text-sm overflow-hidden", className)}>
      <div className="grid divide-y">
        <Row label="المستحق" value={formatCurrency(totalDue)} />
        <Row label="رصيد مسترد متاح" value={formatCurrency(availableCredit)} tone="credit" />
        <Row label="يُطبَّق من الرصيد" value={formatCurrency(breakdown.creditAmount)} tone="success" highlight />
        {breakdown.remainder > 0.01 ? (
          <Row label="المتبقي" value={formatCurrency(breakdown.remainder)} tone="warning" highlight />
        ) : (
          <Row label="الحالة" value="يُغطى بالكامل من الرصيد" tone="success" highlight />
        )}
      </div>
    </div>
  );
}

function Row({
  label,
  value,
  tone = "default",
  highlight = false,
}: {
  label: string;
  value: string;
  tone?: "default" | "credit" | "success" | "warning";
  highlight?: boolean;
}) {
  const valueClass =
    tone === "credit"
      ? "text-emerald-700 dark:text-emerald-400"
      : tone === "success"
        ? "text-emerald-700 dark:text-emerald-400 font-semibold"
        : tone === "warning"
          ? "text-amber-700 dark:text-amber-400 font-semibold"
          : highlight
            ? "font-semibold"
            : "";

  return (
    <div className={cn("flex items-center justify-between gap-3 px-3 py-2.5", highlight && "bg-background/50")}>
      <span className="text-muted-foreground">{label}</span>
      <span className={cn("tabular-nums", valueClass)}>{value}</span>
    </div>
  );
}
