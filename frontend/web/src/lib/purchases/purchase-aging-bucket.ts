export const PURCHASE_AGING_BUCKET_LABELS: Record<string, string> = {
  current: "ضمن الموعد",
  "1-30": "متأخرة حتى 30 يوم",
  "31-60": "متأخرة 31–60 يوم",
  "61-90": "متأخرة 61–90 يوم",
  "90+": "متأخرة أكثر من 90 يوم",
  "no-date": "بدون تاريخ استحقاق",
};

export function purchaseAgingBucketLabel(key: string): string {
  return PURCHASE_AGING_BUCKET_LABELS[key] ?? key;
}
