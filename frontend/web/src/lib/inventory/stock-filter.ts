export type InventoryStockFilter = "all" | "low" | "out";

export const inventoryStockFilterLabels: Record<InventoryStockFilter, string> = {
  all: "الكل",
  low: "منخفض فقط",
  out: "نفد فقط",
};

export function stockFilterToParams(filter: InventoryStockFilter): {
  lowStock?: boolean;
  outOfStock?: boolean;
} {
  switch (filter) {
    case "low":
      return { lowStock: true };
    case "out":
      return { outOfStock: true };
    default:
      return {};
  }
}

export function stockFilterFromSearchParams(searchParams: URLSearchParams): InventoryStockFilter {
  const filter = searchParams.get("filter");
  if (filter === "low" || filter === "out") return filter;
  return "all";
}

export function stockFilterToQueryParam(filter: InventoryStockFilter): string | null {
  if (filter === "all") return null;
  return filter;
}
