import type { AdjustmentReason, AdjustmentStatus } from "@/lib/api/inventory";

export const adjustmentReasonLabels: Record<AdjustmentReason, string> = {
  1: "جرد فعلي",
  2: "تلف",
  3: "انتهاء صلاحية",
  4: "أخرى",
};

export const adjustmentStatusLabels: Record<AdjustmentStatus, string> = {
  1: "مسودة",
  2: "مُرحّلة",
};

export function adjustmentDeltaTone(delta: number): string {
  if (delta > 0) return "text-emerald-600 dark:text-emerald-400";
  if (delta < 0) return "text-red-600 dark:text-red-400";
  return "text-muted-foreground";
}

/** جرد فعلي = رصيد بعد العد؛ تلف/صلاحية/أخرى = كمية تُخصم من الرصيد */
export type AdjustmentQuantityMode = "count" | "deduct";

export function adjustmentQuantityMode(reason: AdjustmentReason): AdjustmentQuantityMode {
  return reason === 1 ? "count" : "deduct";
}

export function adjustmentQuantityFieldLabel(reason: AdjustmentReason): string {
  return adjustmentQuantityMode(reason) === "count" ? "الكمية المعدودة" : "كمية الخصم";
}

export function adjustmentFormDescription(reason: AdjustmentReason): string {
  if (reason === 1) {
    return "أدخل الرصيد الفعلي بعد الجرد — الفرق يُحسب تلقائياً مقارنة برصيد النظام";
  }
  return "أدخل الكمية المراد خصمها (تالف / منتهي / فاقد) — يُطرح من رصيد النظام";
}

export function computeAdjustmentCountedQuantity(
  systemQuantity: number,
  inputQuantity: number,
  reason: AdjustmentReason,
): number {
  if (adjustmentQuantityMode(reason) === "count") return inputQuantity;
  return Math.max(0, systemQuantity - inputQuantity);
}

export function adjustmentLinePreview(
  systemQuantity: number,
  inputQuantity: number,
  reason: AdjustmentReason,
): { counted: number; delta: number } {
  const counted = computeAdjustmentCountedQuantity(systemQuantity, inputQuantity, reason);
  return { counted, delta: counted - systemQuantity };
}

export function adjustmentDetailQuantityHeader(reason: AdjustmentReason): string {
  return adjustmentQuantityMode(reason) === "count" ? "المعدود" : "بعد التسوية";
}
