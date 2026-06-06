"use client";

import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Button } from "@/components/ui/button";
import {
  getSalesDateRange,
  salesDatePresetLabels,
  type SalesDatePreset,
} from "@/lib/sales/date-presets";
import { cn } from "@/lib/utils";

const PRESETS: SalesDatePreset[] = ["today", "yesterday", "week", "month"];

type Props = {
  preset: SalesDatePreset;
  dateFrom: string;
  dateTo: string;
  onPresetChange: (preset: SalesDatePreset) => void;
  onDateFromChange: (value: string) => void;
  onDateToChange: (value: string) => void;
  className?: string;
};

export function SalesDatePresets({
  preset,
  dateFrom,
  dateTo,
  onPresetChange,
  onDateFromChange,
  onDateToChange,
  className,
}: Props) {
  const selectPreset = (p: SalesDatePreset) => {
    onPresetChange(p);
    if (p !== "custom") {
      const { from, to } = getSalesDateRange(p);
      onDateFromChange(from);
      onDateToChange(to);
    }
  };

  return (
    <div className={cn("flex flex-col gap-2 sm:flex-row sm:flex-wrap sm:items-end", className)}>
      <div className="flex flex-wrap gap-1.5">
        {PRESETS.map((p) => (
          <Button
            key={p}
            type="button"
            size="sm"
            variant={preset === p ? "default" : "outline"}
            onClick={() => selectPreset(p)}
          >
            {salesDatePresetLabels[p]}
          </Button>
        ))}
        <Button
          type="button"
          size="sm"
          variant={preset === "custom" ? "default" : "outline"}
          onClick={() => onPresetChange("custom")}
        >
          {salesDatePresetLabels.custom}
        </Button>
      </div>

      {preset === "custom" && (
        <div className="flex flex-wrap items-end gap-2">
          <div className="space-y-1">
            <Label className="text-xs text-muted-foreground">من</Label>
            <Input
              type="date"
              value={dateFrom}
              onChange={(e) => onDateFromChange(e.target.value)}
              className="h-9 w-[140px]"
            />
          </div>
          <div className="space-y-1">
            <Label className="text-xs text-muted-foreground">إلى</Label>
            <Input
              type="date"
              value={dateTo}
              onChange={(e) => onDateToChange(e.target.value)}
              className="h-9 w-[140px]"
            />
          </div>
        </div>
      )}
    </div>
  );
}
