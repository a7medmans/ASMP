"use client";

import { useQuery } from "@tanstack/react-query";
import { productsApi } from "@/lib/api/inventory";
import { queryKeys } from "@/lib/query/keys";
import { brandDisplayName, brandSecondaryName } from "@/lib/inventory/brand-display";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";

type Props = {
  value: string;
  onChange: (value: string) => void;
  className?: string;
  placeholder?: string;
};

export function BrandFilterSelect({
  value,
  onChange,
  className,
  placeholder = "كل العلامات",
}: Props) {
  const { data: brands = [] } = useQuery({
    queryKey: queryKeys.inventory.brands(),
    queryFn: () => productsApi.brands(),
  });

  return (
    <Select value={value || "all"} onValueChange={(v) => onChange(v === "all" ? "" : v)}>
      <SelectTrigger className={className ?? "w-[180px]"}>
        <SelectValue placeholder={placeholder} />
      </SelectTrigger>
      <SelectContent className="max-h-72">
        <SelectItem value="all">{placeholder}</SelectItem>
        {brands.map((b) => (
          <SelectItem key={b.id} value={b.name}>
            <span className="flex flex-col items-start gap-0.5">
              <span>{brandDisplayName(b)}</span>
              {brandSecondaryName(b) && (
                <span className="text-xs text-muted-foreground" dir="ltr">
                  {brandSecondaryName(b)}
                </span>
              )}
            </span>
          </SelectItem>
        ))}
      </SelectContent>
    </Select>
  );
}
