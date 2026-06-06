"use client";

import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Label } from "@/components/ui/label";
import { cn } from "@/lib/utils";

export type FilterOption = {
  value: string;
  label: string;
};

type SelectFilterProps = {
  label: string;
  value: string;
  onChange: (value: string) => void;
  options: FilterOption[];
  placeholder?: string;
  className?: string;
  id?: string;
  allLabel?: string;
};

export function SelectFilter({
  label,
  value,
  onChange,
  options,
  placeholder = "الكل",
  className,
  id,
  allLabel = "الكل",
}: SelectFilterProps) {
  const selectId = id ?? `filter-${label}`;

  return (
    <div className={cn("flex flex-col gap-1.5 min-w-[140px]", className)}>
      <Label htmlFor={selectId} className="text-xs text-muted-foreground">
        {label}
      </Label>
      <Select value={value} onValueChange={onChange}>
        <SelectTrigger id={selectId} className="h-9" aria-label={label}>
          <SelectValue placeholder={placeholder} />
        </SelectTrigger>
        <SelectContent>
          <SelectItem value="all">{allLabel}</SelectItem>
          {options.map((opt) => (
            <SelectItem key={opt.value} value={opt.value}>
              {opt.label}
            </SelectItem>
          ))}
        </SelectContent>
      </Select>
    </div>
  );
}
