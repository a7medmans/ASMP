export type InventoryTab = "stock" | "products" | "ledger" | "alerts" | "adjustments";

export const inventoryTabLabels: Record<InventoryTab, string> = {
  stock: "المخزون",
  products: "المنتجات",
  ledger: "الحركات",
  alerts: "التنبيهات",
  adjustments: "تسويات المخزون",
};

const VALID_TABS = new Set<string>(Object.keys(inventoryTabLabels));

export function inventoryTabFromSearchParams(searchParams: URLSearchParams): InventoryTab {
  const tab = searchParams.get("tab");
  if (tab && VALID_TABS.has(tab)) return tab as InventoryTab;
  return "stock";
}
