"use client";

import { Button } from "@/components/ui/button";
import {
  purchaseCollectionFilterLabels,
  type PurchaseCollectionFilter,
} from "@/lib/purchases/collection-filter";

const PAYABLES_FILTERS: PurchaseCollectionFilter[] = [
  "follow-up",
  "overdue",
  "due-today",
  "due-soon",
];

type Props = {
  collectionFilter: PurchaseCollectionFilter;
  onCollectionFilterChange: (filter: PurchaseCollectionFilter) => void;
  onClearFilters: () => void;
  agingBucket?: string | null;
  onClearAgingBucket?: () => void;
  trailing?: React.ReactNode;
};

export function PurchasesCollectionFilters({
  collectionFilter,
  onCollectionFilterChange,
  onClearFilters,
  agingBucket,
  onClearAgingBucket,
  trailing,
}: Props) {
  const hasFilter = collectionFilter !== "all" || !!agingBucket;

  return (
    <div className="flex flex-wrap gap-2 items-center">
      {PAYABLES_FILTERS.map((f) => (
        <Button
          key={f}
          type="button"
          size="sm"
          variant={collectionFilter === f ? "default" : "outline"}
          onClick={() => onCollectionFilterChange(collectionFilter === f ? "all" : f)}
        >
          {purchaseCollectionFilterLabels[f]}
        </Button>
      ))}
      {hasFilter && (
        <Button type="button" size="sm" variant="ghost" onClick={onClearFilters}>
          إلغاء الفلتر
        </Button>
      )}
      {agingBucket && onClearAgingBucket && (
        <Button type="button" size="sm" variant="ghost" onClick={onClearAgingBucket}>
          إلغاء فترة العمر
        </Button>
      )}
      {trailing}
    </div>
  );
}
