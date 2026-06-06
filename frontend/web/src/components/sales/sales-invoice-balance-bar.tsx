"use client";

import { AlertCircle, CreditCard } from "lucide-react";
import { Button } from "@/components/ui/button";
import { formatCurrency } from "@/lib/utils";

type Props = {
  balanceDue: number;
  onPay: () => void;
};

export function SalesInvoiceBalanceBar({ balanceDue, onPay }: Props) {
  if (balanceDue <= 0.01) return null;

  return (
    <div className="flex flex-col gap-3 rounded-lg border border-amber-500/40 bg-amber-500/10 px-4 py-3 sm:flex-row sm:items-center sm:justify-between">
      <div className="flex items-start gap-2 text-amber-800 dark:text-amber-300">
        <AlertCircle className="h-5 w-5 shrink-0 mt-0.5" />
        <div>
          <p className="font-semibold">متبقي {formatCurrency(balanceDue)}</p>
          <p className="text-sm opacity-90">الفاتورة غير مسددة بالكامل</p>
        </div>
      </div>
      <Button type="button" onClick={onPay} className="shrink-0">
        <CreditCard className="h-4 w-4 ml-2" />
        تسجيل دفعة
      </Button>
    </div>
  );
}
