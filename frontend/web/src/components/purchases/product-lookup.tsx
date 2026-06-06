"use client";

import { useQuery } from "@tanstack/react-query";
import { Package, PackagePlus, Plus } from "lucide-react";
import { productsApi, type ProductListItem } from "@/lib/api/inventory";
import { queryKeys } from "@/lib/query/keys";
import { useDebounce } from "@/hooks/use-debounce";
import { cn } from "@/lib/utils";
import { productDisplayName } from "@/lib/inventory/product-display";
import { SearchInput } from "@/components/shared";
import { Button } from "@/components/ui/button";

type Props = {
  value: string;
  onChange: (value: string) => void;
  onSelect: (item: ProductListItem) => void;
  onRequestAdd?: (query: string) => void;
  placeholder?: string;
  className?: string;
  enabled?: boolean;
};
export function ProductLookup({
  value,
  onChange,
  onSelect,
  onRequestAdd,
  placeholder = "ابحث بالاسم أو SKU أو الباركود...",
  className,
  enabled = true,
}: Props) {
  const debounced = useDebounce(value, 250);
  const showResults = enabled && debounced.length >= 1;
  const canAdd = Boolean(onRequestAdd);

  const { data: results, isFetching } = useQuery({
    queryKey: [...queryKeys.inventory.all, "product-lookup", debounced],
    queryFn: () => productsApi.lookup(debounced),
    enabled: showResults,
  });

  const handleSelect = (item: ProductListItem) => {
    onChange("");
    onSelect(item);
  };

  const handleAddNew = (query?: string) => {
    onRequestAdd?.(query ?? value.trim());
    onChange("");
  };

  const noResults = showResults && !isFetching && results?.length === 0;

  return (
    <div className={cn("relative", className)}>
      <div className="flex gap-2">
        <SearchInput
          value={value}
          onChange={onChange}
          placeholder={placeholder}
          aria-label="بحث عن منتج"
          className="flex-1"
        />
        {canAdd && (
          <Button
            type="button"
            variant="outline"
            size="icon"
            className="shrink-0 size-10"
            aria-label="إضافة منتج جديد"
            title="إضافة منتج جديد"
            onClick={() => handleAddNew()}
          >
            <Plus className="size-5" />
          </Button>
        )}
      </div>

      {showResults && (
        <div
          className="absolute z-50 top-full mt-1 w-full rounded-md border bg-popover shadow-lg overflow-hidden"
          role="listbox"
        >
          {isFetching && (
            <div className="px-4 py-3 text-sm text-muted-foreground">جارٍ البحث...</div>
          )}

          {noResults && canAdd && (
            <button
              type="button"
              role="option"
              className="w-full flex items-center gap-3 px-4 py-3 text-sm hover:bg-accent text-start transition-colors border-b"
              onClick={() => handleAddNew(debounced)}
            >
              <div className="p-1.5 rounded-md bg-primary/10 text-primary shrink-0">
                <PackagePlus className="size-4" />
              </div>
              <div className="flex-1 min-w-0">
                <p className="font-medium text-primary">إضافة منتج جديد</p>
                <p className="text-xs text-muted-foreground truncate">
                  لم يُعثر على «{debounced}» — اضغط للإضافة السريعة
                </p>
              </div>
            </button>
          )}

          {noResults && !canAdd && (
            <div className="px-4 py-3 text-sm text-muted-foreground">لا يوجد منتج مطابق</div>
          )}

          {results?.map((item) => (
            <button
              key={item.id}
              type="button"
              role="option"
              className="w-full flex items-center gap-3 px-4 py-3 text-sm hover:bg-accent text-start transition-colors"
              onClick={() => handleSelect(item)}
            >
              <div className="p-1.5 rounded-md bg-muted shrink-0">
                <Package className="size-4" />
              </div>
              <div className="flex-1 min-w-0">
                <p className="font-medium truncate">{productDisplayName(item)}</p>
                <p className="text-xs text-muted-foreground" dir="ltr">
                  {item.sku}
                  {item.barcode ? ` · ${item.barcode}` : ""}
                  {item.quantityOnHand != null ? ` · رصيد ${item.quantityOnHand.toLocaleString()}` : ""}
                </p>
              </div>
            </button>
          ))}
        </div>
      )}
    </div>
  );
}
