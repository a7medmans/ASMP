export type SalesCollectionFilter = "all" | "follow-up" | "overdue" | "due-today";

export const salesCollectionFilterLabels: Record<SalesCollectionFilter, string> = {
  all: "الكل",
  "follow-up": "تحتاج متابعة",
  overdue: "متأخرة",
  "due-today": "مستحقة اليوم",
};

export function collectionToApiParams(filter: SalesCollectionFilter) {
  return {
    outstandingOnly: filter === "follow-up",
    overdueOnly: filter === "overdue",
    dueTodayOnly: filter === "due-today",
  };
}

export function isCollectionActive(filter: SalesCollectionFilter): boolean {
  return filter !== "all";
}
