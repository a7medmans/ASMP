export type AccountingDatePreset = "today" | "yesterday" | "week" | "month" | "custom";

export const accountingDatePresetLabels: Record<AccountingDatePreset, string> = {
  today: "اليوم",
  yesterday: "أمس",
  week: "هذا الأسبوع",
  month: "هذا الشهر",
  custom: "مخصص",
};

export {
  getSalesDateRange as getAccountingDateRange,
  toLocalIsoDate,
  todayIso,
} from "@/lib/sales/date-presets";
