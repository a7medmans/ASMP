export const salesReturnReasonCodes = [
  { code: "DEFECT", label: "عيب في المنتج" },
  { code: "WRONG_PART", label: "قطعة خاطئة" },
  { code: "CUSTOMER_CHANGE", label: "تغيير رأي العميل" },
  { code: "WARRANTY", label: "ضمان" },
  { code: "OTHER", label: "أخرى" },
] as const;

export function formatReturnReason(reason?: string | null) {
  if (!reason?.trim()) return null;
  const match = salesReturnReasonCodes.find((r) => r.code === reason.trim());
  if (match) return match.label;
  return reason.trim();
}

export function buildReturnReason(code: string, customText?: string) {
  if (code === "OTHER") return customText?.trim() || "OTHER";
  const match = salesReturnReasonCodes.find((r) => r.code === code);
  return match?.code ?? code;
}
