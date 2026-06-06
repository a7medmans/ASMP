export type PurchaseCollectionFilter = "all" | "follow-up" | "overdue" | "due-today" | "due-soon";

export const purchaseCollectionFilterLabels: Record<PurchaseCollectionFilter, string> = {
  all: "الكل",
  "follow-up": "مستحقات فقط",
  overdue: "متأخرة",
  "due-today": "مستحقة اليوم",
  "due-soon": "مستحقة خلال 3 أيام",
};

export function purchaseCollectionToApiParams(filter: PurchaseCollectionFilter) {
  return {
    outstandingOnly: filter === "follow-up",
    overdueOnly: filter === "overdue",
    dueTodayOnly: filter === "due-today",
    dueSoonOnly: filter === "due-soon",
  };
}

export function isPurchaseCollectionActive(filter: PurchaseCollectionFilter): boolean {
  return filter !== "all";
}
