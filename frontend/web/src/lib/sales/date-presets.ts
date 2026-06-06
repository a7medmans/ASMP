export type SalesDatePreset = "today" | "yesterday" | "week" | "month" | "custom";

export const salesDatePresetLabels: Record<SalesDatePreset, string> = {
  today: "اليوم",
  yesterday: "أمس",
  week: "هذا الأسبوع",
  month: "هذا الشهر",
  custom: "مخصص",
};

/** Business calendar (Asia/Riyadh) — matches backend AppDates. */
function businessNow(): Date {
  return new Date(new Date().toLocaleString("en-US", { timeZone: "Asia/Riyadh" }));
}

/** ISO date YYYY-MM-DD in business timezone (Riyadh). */
export function toLocalIsoDate(d: Date): string {
  const y = d.getFullYear();
  const m = String(d.getMonth() + 1).padStart(2, "0");
  const day = String(d.getDate()).padStart(2, "0");
  return `${y}-${m}-${day}`;
}

/** Returns ISO date range for quick filters (inclusive, business calendar). */
export function getSalesDateRange(preset: SalesDatePreset): { from: string; to: string } {
  const now = businessNow();
  const today = toLocalIsoDate(now);

  switch (preset) {
    case "today":
      return { from: today, to: today };
    case "yesterday": {
      const y = new Date(now);
      y.setDate(y.getDate() - 1);
      const iso = toLocalIsoDate(y);
      return { from: iso, to: iso };
    }
    case "week": {
      const from = new Date(now);
      from.setDate(from.getDate() - 6);
      return { from: toLocalIsoDate(from), to: today };
    }
    case "month": {
      const from = new Date(now.getFullYear(), now.getMonth(), 1);
      return { from: toLocalIsoDate(from), to: today };
    }
    default:
      return { from: "", to: "" };
  }
}

export function todayIso(): string {
  return toLocalIsoDate(businessNow());
}
