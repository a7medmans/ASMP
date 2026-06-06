import { formatCurrency } from "@/lib/utils";

/** مسودة — لم يُرحّل بعد، فلا ذمة ولا مدفوعات */
export function isPurchaseDraft(status: number): boolean {
  return status === 1;
}

export function formatPurchasePaidAmount(status: number, paidAmount: number): string {
  if (isPurchaseDraft(status)) return "—";
  return formatCurrency(paidAmount);
}

export function formatPurchaseBalanceDue(status: number, balanceDue: number): string {
  if (isPurchaseDraft(status)) return "—";
  if (balanceDue < -0.01) return formatCurrency(Math.abs(balanceDue));
  return formatCurrency(balanceDue);
}

export function purchaseBalanceDueLabel(status: number, balanceDue: number, supplierCreditAmount?: number): string {
  if (isPurchaseDraft(status)) return "المتبقي";
  if ((supplierCreditAmount ?? 0) > 0.01 || balanceDue < -0.01) return "رصيد مسترد";
  return "المتبقي";
}

export function purchaseBalanceDueTone(status: number, balanceDue: number): "due" | "credit" | "muted" {
  if (isPurchaseDraft(status)) return "muted";
  if (balanceDue < -0.01) return "credit";
  if (balanceDue <= 0.01) return "muted";
  return "due";
}
