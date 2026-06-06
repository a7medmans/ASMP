"use client";

import { useRouter } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { Car, User } from "lucide-react";
import { vehiclesApi, type VehicleLookupItem } from "@/lib/api/vehicles";
import { queryKeys } from "@/lib/query/keys";
import { useDebounce } from "@/hooks/use-debounce";
import { cn } from "@/lib/utils";
import { SearchInput } from "@/components/shared";

type VehicleLookupProps = {
  value: string;
  onChange: (value: string) => void;
  onSelect?: (item: VehicleLookupItem) => void;
  placeholder?: string;
  className?: string;
};

export function VehicleLookup({
  value,
  onChange,
  onSelect,
  placeholder = "بحث سريع باللوحة أو VIN أو اسم العميل...",
  className,
}: VehicleLookupProps) {
  const router = useRouter();
  const debounced = useDebounce(value, 250);
  const showResults = debounced.length >= 2;

  const { data: results, isFetching } = useQuery({
    queryKey: queryKeys.vehicles.lookup(debounced),
    queryFn: () => vehiclesApi.lookup(debounced),
    enabled: showResults,
  });

  const handleSelect = (item: VehicleLookupItem) => {
    onChange("");
    if (onSelect) {
      onSelect(item);
    } else {
      router.push(`/vehicles/${item.id}`);
    }
  };

  return (
    <div className={cn("relative", className)}>
      <SearchInput
        value={value}
        onChange={onChange}
        placeholder={placeholder}
        aria-label="بحث سريع عن مركبة"
      />
      {showResults && (
        <div className="absolute z-50 top-full mt-1 w-full rounded-md border bg-popover shadow-lg overflow-hidden" role="listbox">
          {isFetching && (
            <div className="px-4 py-3 text-sm text-muted-foreground">جارٍ البحث...</div>
          )}
          {!isFetching && results?.length === 0 && (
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
                <Car className="size-4" />
              </div>
              <div className="flex-1 min-w-0">
                <p className="font-medium font-mono" dir="ltr">{item.plateNumber}</p>
                <p className="text-xs text-muted-foreground truncate">
                  {[item.makeName, item.modelName, item.modelYear].filter(Boolean).join(" · ")}
                </p>
                <p className="text-xs text-muted-foreground flex items-center gap-1 mt-0.5">
                  <User className="size-3" />
                  {item.customerName}
                </p>
              </div>
            </button>
          ))}
        </div>
      )}
    </div>
  );
}
