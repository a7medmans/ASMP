export const REPORT_TABS = [
  "sales",
  "purchases",
  "product",
  "inventory",
  "financial",
  "technicians",
  "branches",
] as const;

export type ReportTab = (typeof REPORT_TABS)[number];

export function reportTabFromSearchParams(searchParams: URLSearchParams): ReportTab {
  const tab = searchParams.get("tab");
  if (tab && (REPORT_TABS as readonly string[]).includes(tab)) {
    return tab as ReportTab;
  }
  return "sales";
}

export const reportTabLabels: Record<ReportTab, string> = {
  sales: "المبيعات",
  purchases: "مشتريات",
  product: "تقرير منتج",
  inventory: "المخزون",
  financial: "المالية",
  technicians: "أداء الفنيين",
  branches: "الفروع",
};
