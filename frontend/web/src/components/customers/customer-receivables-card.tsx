"use client";

import Link from "next/link";
import { AlertTriangle, CreditCard, Wallet } from "lucide-react";
import type { CustomerReceivablesSummary } from "@/lib/api/customers";
import { formatCurrency } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";

type Props = {
  customerId: number;
  creditLimit: number;
  receivables: CustomerReceivablesSummary;
  onRecordPayment?: () => void;
};

export function CustomerReceivablesCard({
  customerId,
  creditLimit,
  receivables,
  onRecordPayment,
}: Props) {
  const { glBalance, openInvoiceCount, overdueBalance, overdueInvoiceCount, availableCredit } =
    receivables;
  const hasDebt = glBalance > 0.01;
  const hasCredit = glBalance < -0.01;
  const isClear = !hasDebt && !hasCredit;

  return (
    <div
      className={cn(
        "rounded-xl border p-5 space-y-4",
        hasDebt && "border-amber-500/40 bg-amber-500/5",
        hasCredit && "border-emerald-500/30 bg-emerald-500/5",
        isClear && "bg-card",
      )}
    >
      <div className="flex flex-col gap-4 sm:flex-row sm:items-start sm:justify-between">
        <div className="space-y-1">
          <div className="flex items-center gap-2 text-sm font-medium text-muted-foreground">
            <Wallet className="h-4 w-4" />
            ذمم العميل
          </div>
          {hasDebt && (
            <p className="text-2xl font-bold tabular-nums text-amber-700 dark:text-amber-400">
              عليه {formatCurrency(glBalance)}
              <span className="text-sm font-normal text-muted-foreground mr-2">(مدين)</span>
            </p>
          )}
          {hasCredit && (
            <p className="text-2xl font-bold tabular-nums text-emerald-700 dark:text-emerald-400">
              له {formatCurrency(Math.abs(glBalance))}
              <span className="text-sm font-normal text-muted-foreground mr-2">(دائن)</span>
            </p>
          )}
          {isClear && (
            <p className="text-lg font-semibold text-emerald-700 dark:text-emerald-400">
              لا توجد ذمم مستحقة
            </p>
          )}
        </div>

        <div className="flex flex-wrap gap-2 shrink-0">
          <Button asChild variant="ghost" size="sm">
            <Link href="/accounting?tab=journal">عرض في المحاسبة</Link>
          </Button>
          {openInvoiceCount > 0 && onRecordPayment && (
            <Button size="sm" onClick={onRecordPayment}>
              <CreditCard className="h-4 w-4 ml-1" />
              تسجيل دفعة
            </Button>
          )}
          {openInvoiceCount > 0 && (
            <Button asChild variant="outline" size="sm">
              <Link href={`/sales?customerId=${customerId}&collection=follow-up`}>
                الفواتير المفتوحة ({openInvoiceCount})
              </Link>
            </Button>
          )}
        </div>
      </div>

      <div className="grid grid-cols-2 lg:grid-cols-4 gap-4 pt-2 border-t border-border/60">
        <MiniStat label="حد ائتماني" value={formatCurrency(creditLimit)} />
        <MiniStat label="متاح للبيع على الآجل" value={formatCurrency(availableCredit)} />
        <MiniStat
          label="رصيد فواتير مفتوحة"
          value={formatCurrency(receivables.openInvoicesBalance)}
        />
        <MiniStat
          label="متأخر"
          value={
            overdueInvoiceCount > 0
              ? `${formatCurrency(overdueBalance)} (${overdueInvoiceCount})`
              : "—"
          }
          warn={overdueInvoiceCount > 0}
        />
      </div>

      {overdueInvoiceCount > 0 && (
        <p className="text-xs text-amber-700 dark:text-amber-400 flex items-center gap-1.5">
          <AlertTriangle className="h-3.5 w-3.5 shrink-0" />
          {overdueInvoiceCount} فاتورة متأخرة بإجمالي {formatCurrency(overdueBalance)}
        </p>
      )}
    </div>
  );
}

function MiniStat({
  label,
  value,
  warn,
}: {
  label: string;
  value: string;
  warn?: boolean;
}) {
  return (
    <div>
      <p className="text-xs text-muted-foreground mb-0.5">{label}</p>
      <p
        className={cn(
          "text-sm font-semibold tabular-nums",
          warn && "text-amber-700 dark:text-amber-400",
        )}
      >
        {value}
      </p>
    </div>
  );
}
