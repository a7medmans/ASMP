"use client";

import { Badge } from "@/components/ui/badge";
import { purchaseOrderStatusLabels } from "@/lib/api/purchases";
import { cn } from "@/lib/utils";

const styles: Record<number, string> = {
  1: "bg-slate-100 text-slate-700 dark:bg-slate-800 dark:text-slate-300",
  2: "bg-blue-100 text-blue-800 dark:bg-blue-950 dark:text-blue-300",
  3: "bg-amber-100 text-amber-800 dark:bg-amber-950 dark:text-amber-300",
  4: "bg-emerald-100 text-emerald-800 dark:bg-emerald-950 dark:text-emerald-300",
  5: "bg-red-100 text-red-800 dark:bg-red-950 dark:text-red-300",
};

export function PurchaseOrderStatusChip({ status }: { status: number }) {
  return (
    <Badge variant="secondary" className={cn("font-normal", styles[status])}>
      {purchaseOrderStatusLabels[status] ?? status}
    </Badge>
  );
}

export function GrnStatusChip({ status }: { status: number }) {
  const labels: Record<number, string> = { 1: "مسودة", 2: "مُرحّل", 3: "ملغي" };
  return (
    <Badge variant="secondary" className={cn("font-normal", styles[status] ?? styles[1])}>
      {labels[status] ?? status}
    </Badge>
  );
}
