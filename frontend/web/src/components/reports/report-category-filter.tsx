"use client";

import { useQuery } from "@tanstack/react-query";
import { productsApi } from "@/lib/api/inventory";
import { reportsApi } from "@/lib/api/reports";
import { buildCategoryOptions } from "@/lib/inventory/category-display";
import { UNCATEGORIZED_FILTER_VALUE, UNCATEGORIZED_LABEL } from "@/lib/reports/product-categories";
import { queryKeys } from "@/lib/query/keys";
import { usePermissions } from "@/hooks/use-permissions";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { cn } from "@/lib/utils";

type Props = {
  value: string;
  onChange: (value: string) => void;
  className?: string;
  placeholder?: string;
};

/**
 * نفس قائمة فئات المخزون (`/products/categories`) مع خيار «غير مصنف».
 * يُفضَّل مسار المخزون عند توفر صلاحية inventory:read (مشاركة الكاش مع شاشة المخزون).
 */
export function ReportCategoryFilter({
  value,
  onChange,
  className,
  placeholder = "كل الفئات",
}: Props) {
  const { canReadInventory, canReadReports } = usePermissions();
  const useInventoryCategories = canReadInventory;

  const {
    data: categories = [],
    isLoading,
    isError,
  } = useQuery({
    queryKey: useInventoryCategories
      ? queryKeys.inventory.categories
      : queryKeys.reports.productCategories,
    queryFn: async () => {
      if (useInventoryCategories) {
        const raw = await productsApi.categories();
        if (Array.isArray(raw) && raw.length > 0) return raw;
      }
      if (canReadReports) {
        return reportsApi.productCategories();
      }
      return [];
    },
    enabled: useInventoryCategories || canReadReports,
  });

  const options = buildCategoryOptions(categories);

  return (
    <div className="space-y-0">
      <Select
        value={value || "all"}
        onValueChange={(v) => onChange(v === "all" ? "" : v)}
        disabled={isLoading}
      >
        <SelectTrigger className={className ?? "w-[220px]"}>
          <SelectValue placeholder={isLoading ? "جارٍ التحميل..." : placeholder} />
        </SelectTrigger>
        <SelectContent className="max-h-72">
          <SelectItem value="all">{placeholder}</SelectItem>
          <SelectItem value={UNCATEGORIZED_FILTER_VALUE}>{UNCATEGORIZED_LABEL}</SelectItem>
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
      {isError && (
        <p className="text-xs text-destructive">تعذّر تحميل الفئات — حدّث الصفحة أو تحقق من الصلاحيات</p>
      )}
      {!isLoading && !isError && options.length === 0 && (
        <p className="text-xs text-muted-foreground">
          لا توجد فئات في النظام. أضفها من المخزون → المنتجات.
        </p>
      )}
    </div>
  );
}
