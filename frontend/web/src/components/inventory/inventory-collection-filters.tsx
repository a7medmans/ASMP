"use client";

import { Button } from "@/components/ui/button";
import {
  inventoryStockFilterLabels,
  type InventoryStockFilter,
} from "@/lib/inventory/stock-filter";

type Props = {
  stockFilter: InventoryStockFilter;
  onStockFilterChange: (filter: InventoryStockFilter) => void;
  onClearFilters: () => void;
};

export function InventoryCollectionFilters({
  stockFilter,
  onStockFilterChange,
  onClearFilters,
}: Props) {
  const quickFilters: InventoryStockFilter[] = ["low", "out"];
  const hasFilter = stockFilter !== "all";

  return (
    <div className="flex flex-wrap gap-2 items-center">
      {quickFilters.map((f) => (
        <Button
          key={f}
          type="button"
          size="sm"
          variant={stockFilter === f ? "default" : "outline"}
          onClick={() => onStockFilterChange(stockFilter === f ? "all" : f)}
        >
          {inventoryStockFilterLabels[f]}
        </Button>
      ))}
      {hasFilter && (
        <Button type="button" size="sm" variant="ghost" onClick={onClearFilters}>
          إلغاء الفلتر
        </Button>
      )}
    </div>
  );
}
