"use client";

import type { Category } from "@/lib/api/inventory";
import { buildCategoryOptions } from "@/lib/inventory/category-display";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { cn } from "@/lib/utils";

type Props = {
  id?: string;
  categories: Category[];
  value: string;
  onChange: (value: string) => void;
  placeholder?: string;
  /** إبقاء فئة غير نشطة عند تعديل منتج مرتبط بها */
  includeInactiveId?: number | null;
  className?: string;
};

export function CategorySelect({
  id,
  categories,
  value,
  onChange,
  placeholder = "اختر الفئة",
  includeInactiveId,
  className,
}: Props) {
  const options = buildCategoryOptions(categories, { includeInactiveId });

  return (
    <Select value={value || "none"} onValueChange={(v) => onChange(v === "none" ? "" : v)}>
      <SelectTrigger id={id} className={className}>
        <SelectValue placeholder={placeholder} />
      </SelectTrigger>
      <SelectContent className="max-h-72">
        <SelectItem value="none">بدون فئة</SelectItem>
        {options.map((opt) => (
          <SelectItem key={opt.id} value={opt.id.toString()}>
            <span
              className={cn("block", !opt.isActive && "text-muted-foreground")}
              style={{ paddingInlineStart: opt.depth > 0 ? `${opt.depth * 0.75}rem` : undefined }}
            >
              {opt.depth > 0 ? "↳ " : ""}
              {opt.label}
              {!opt.isActive ? " (غير نشطة)" : ""}
            </span>
          </SelectItem>
        ))}
      </SelectContent>
    </Select>
  );
}
