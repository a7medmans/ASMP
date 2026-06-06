"use client";

import { useRouter } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { Phone, User, Building2, UserPlus, Plus } from "lucide-react";
import { customersApi, type CustomerLookupItem } from "@/lib/api/customers";
import { queryKeys } from "@/lib/query/keys";
import { useDebounce } from "@/hooks/use-debounce";
import { cn } from "@/lib/utils";
import { SearchInput } from "@/components/shared";
import { Button } from "@/components/ui/button";

type CustomerLookupProps = {
  value: string;
  onChange: (value: string) => void;
  onSelect?: (item: CustomerLookupItem) => void;
  /** عند عدم وجود نتائج أو الضغط على + */
  onRequestAdd?: (query: string) => void;
  placeholder?: string;
  className?: string;
};

export function CustomerLookup({
  value,
  onChange,
  onSelect,
  onRequestAdd,
  placeholder = "بحث سريع بالاسم أو الجوال...",
  className,
}: CustomerLookupProps) {
  const router = useRouter();
  const debounced = useDebounce(value, 250);
  const showResults = debounced.length >= 2;
  const canAdd = Boolean(onRequestAdd);

  const { data: results, isFetching } = useQuery({
    queryKey: queryKeys.customers.lookup(debounced),
    queryFn: () => customersApi.lookup(debounced),
    enabled: showResults,
  });

  const handleSelect = (item: CustomerLookupItem) => {
    onChange("");
    if (onSelect) {
      onSelect(item);
    } else {
      router.push(`/customers/${item.id}`);
    }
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
          aria-label="بحث سريع عن عميل"
          className="flex-1"
        />
        {canAdd && (
          <Button
            type="button"
            variant="outline"
            size="icon"
            className="shrink-0 size-10"
            aria-label="إضافة عميل جديد"
            title="إضافة عميل جديد"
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
                <p className="font-medium text-primary">إضافة عميل جديد</p>
                <p className="text-xs text-muted-foreground truncate">
                  لم يُعثر على «{debounced}» — اضغط للإضافة السريعة
                </p>
              </div>
            </button>
          )}

          {noResults && !canAdd && (
            <div className="px-4 py-3 text-sm text-muted-foreground">لا توجد نتائج</div>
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
                {item.type === 1 ? (
                  <User className="size-4" />
                ) : (
                  <Building2 className="size-4" />
                )}
              </div>
              <div className="flex-1 min-w-0">
                <p className="font-medium truncate">{item.displayName}</p>
                {item.phone && (
                  <p className="text-xs text-muted-foreground flex items-center gap-1">
                    <Phone className="size-3" />
                    <span dir="ltr">{item.phone}</span>
                  </p>
                )}
              </div>
            </button>
          ))}
        </div>
      )}
    </div>
  );
}
