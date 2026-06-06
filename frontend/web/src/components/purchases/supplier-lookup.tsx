"use client";

import { useQuery } from "@tanstack/react-query";
import { Truck, UserPlus, Plus } from "lucide-react";
import { purchasesApi, type SupplierLookupItem } from "@/lib/api/purchases";
import { queryKeys } from "@/lib/query/keys";
import { useDebounce } from "@/hooks/use-debounce";
import { cn } from "@/lib/utils";
import { SearchInput } from "@/components/shared";
import { Button } from "@/components/ui/button";
import { supplierDisplayName } from "@/lib/purchases/supplier-display-name";

type Props = {
  value: string;
  onChange: (value: string) => void;
  onSelect: (item: SupplierLookupItem) => void;
  /** عند عدم وجود نتائج أو الضغط على + */
  onRequestAdd?: (query: string) => void;
  placeholder?: string;
  className?: string;
};

export function SupplierLookup({
  value,
  onChange,
  onSelect,
  onRequestAdd,
  placeholder = "ابحث عن مورد بالاسم أو الرمز أو الجوال...",
  className,
}: Props) {
  const debounced = useDebounce(value, 250);
  const showResults = debounced.length >= 2;
  const canAdd = Boolean(onRequestAdd);

  const { data: results, isFetching } = useQuery({
    queryKey: [...queryKeys.purchases.all, "supplier-lookup", debounced],
    queryFn: () => purchasesApi.suppliers.lookup(debounced),
    enabled: showResults,
  });

  const handleSelect = (item: SupplierLookupItem) => {
    onChange(supplierDisplayName(item));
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
          aria-label="بحث عن مورد"
          className="flex-1"
        />
        {canAdd && (
          <Button
            type="button"
            variant="outline"
            size="icon"
            className="shrink-0 size-10"
            aria-label="إضافة مورد جديد"
            title="إضافة مورد جديد"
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
                <UserPlus className="size-4" />
              </div>
              <div className="flex-1 min-w-0">
                <p className="font-medium text-primary">إضافة مورد جديد</p>
                <p className="text-xs text-muted-foreground truncate">
                  لم يُعثر على «{debounced}» — اضغط للإضافة السريعة
                </p>
              </div>
            </button>
          )}

          {noResults && !canAdd && (
            <div className="px-4 py-3 text-sm text-muted-foreground">لا يوجد مورد مطابق</div>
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
                <Truck className="size-4" />
              </div>
              <div className="flex-1 min-w-0">
                <p className="font-medium truncate">{supplierDisplayName(item)}</p>
                <p className="text-xs text-muted-foreground">{item.code}</p>
                {item.phone && (
                  <p className="text-xs text-muted-foreground tabular-nums" dir="ltr">
                    {item.phone}
                  </p>
                )}
                {item.nameAr && item.name && item.name !== item.nameAr && (
                  <p className="text-xs text-muted-foreground truncate" dir="ltr">{item.name}</p>
                )}
              </div>
            </button>
          ))}
        </div>
      )}
    </div>
  );
}
