"use client";

import { useQuery } from "@tanstack/react-query";
import { productsApi } from "@/lib/api/inventory";
import { queryKeys } from "@/lib/query/keys";
import { buildCategoryOptions } from "@/lib/inventory/category-display";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { cn } from "@/lib/utils";

type Props = {
  value: string;
  onChange: (value: string) => void;
  className?: string;
  placeholder?: string;
};

export function CategoryFilterSelect({
  value,
  onChange,
  className,
  placeholder = "كل الفئات",
}: Props) {
  const { data: categories = [] } = useQuery({
    queryKey: queryKeys.inventory.categories,
    queryFn: productsApi.categories,
  });

  const options = buildCategoryOptions(categories);

  return (
    <Select value={value || "all"} onValueChange={(v) => onChange(v === "all" ? "" : v)}>
      <SelectTrigger className={className ?? "w-[180px]"}>
        <SelectValue placeholder={placeholder} />
      </SelectTrigger>
      <SelectContent className="max-h-72">
        <SelectItem value="all">{placeholder}</SelectItem>
        {options.map((opt) => (
          <SelectItem key={opt.id} value={opt.id.toString()}>
            <span
              className={cn("block", !opt.isActive && "text-muted-foreground")}
              style={{ paddingInlineStart: opt.depth > 0 ? `${opt.depth * 0.75}rem` : undefined }}
            >
              {opt.depth > 0 ? "↳ " : ""}
              {opt.label}
            </span>
          </SelectItem>
        ))}
      </SelectContent>
    </Select>
  );
}
