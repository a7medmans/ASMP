"use client";

import { cn, formatCurrency } from "@/lib/utils";
import {
  formatPurchaseBalanceDue,
  formatPurchasePaidAmount,
  purchaseBalanceDueTone,
  isPurchaseDraft,
} from "@/lib/purchases/purchase-invoice-display";

function balanceDueLabel(status: number, balanceDue: number, supplierCreditAmount?: number): string {
  if (isPurchaseDraft(status)) return "المتبقي";
  if ((supplierCreditAmount ?? 0) > 0.01 || balanceDue < -0.01) return "رصيد مسترد";
  return "المتبقي";
}

type Props = {
  subtotal: number;
  taxAmount: number;
  grandTotal: number;
  paidAmount: number;
  balanceDue: number;
  supplierCreditAmount?: number;
  status: number;
};

type Tone = "default" | "emphasis" | "success" | "warning" | "muted" | "credit";

function valueTone(tone: Tone): string {
  switch (tone) {
    case "emphasis":
      return "text-foreground font-bold";
    case "success":
      return "text-emerald-700 dark:text-emerald-400 font-semibold";
    case "credit":
      return "text-sky-700 dark:text-sky-400 font-semibold";
    case "warning":
      return "text-amber-700 dark:text-amber-400 font-semibold";
    case "muted":
      return "text-muted-foreground font-medium";
    default:
      return "font-semibold";
  }
}

export function PurchaseInvoiceAmountsBar({
  subtotal,
  taxAmount,
  grandTotal,
  paidAmount,
  balanceDue,
  supplierCreditAmount = 0,
  status,
}: Props) {
  const isDraft = status === 1;
  const balanceTone = purchaseBalanceDueTone(status, balanceDue);
  const balanceLabel = balanceDueLabel(status, balanceDue, supplierCreditAmount);

  const items: { label: string; value: string; tone: Tone; highlight?: boolean }[] = [
    { label: "المجموع", value: formatCurrency(subtotal), tone: "default" },
    { label: "الضريبة", value: formatCurrency(taxAmount), tone: "default" },
    { label: "الإجمالي", value: formatCurrency(grandTotal), tone: "emphasis", highlight: true },
    {
      label: "المدفوع",
      value: formatPurchasePaidAmount(status, paidAmount),
      tone: isDraft ? "muted" : paidAmount > 0.01 ? "success" : "muted",
    },
    {
      label: balanceLabel,
      value: formatPurchaseBalanceDue(status, balanceDue),
      tone: balanceTone === "due" ? "warning" : balanceTone === "credit" ? "credit" : "muted",
    },
  ];

  return (
    <div className="rounded-xl border bg-card shadow-sm overflow-hidden">
      <div className="flex divide-x divide-border rtl:divide-x-reverse overflow-x-auto">
        {items.map((item) => (
          <div
            key={item.label}
            className={cn(
              "flex-1 min-w-[5.5rem] px-3 py-3 sm:px-4 sm:py-3.5 text-center",
              item.highlight && "bg-muted/40",
            )}
          >
            <p className="text-[11px] sm:text-xs text-muted-foreground truncate">{item.label}</p>
            <p className={cn("text-sm sm:text-base tabular-nums mt-1 truncate", valueTone(item.tone))}>
              {item.value}
            </p>
          </div>
        ))}
      </div>
    </div>
  );
}
