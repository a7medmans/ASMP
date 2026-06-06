"use client";

import { useEffect, useState } from "react";
import { Bookmark, X } from "lucide-react";
import { Button } from "@/components/ui/button";
import { toast } from "sonner";
import {
  allSalesFilters,
  deleteCustomSalesFilter,
  saveCustomSalesFilter,
  type SalesFilterState,
  type SalesSavedFilter,
} from "@/lib/sales/saved-filters";

type Props = {
  current: SalesFilterState;
  onApply: (state: SalesFilterState) => void;
};

export function SalesSavedFilters({ current, onApply }: Props) {
  const [filters, setFilters] = useState<SalesSavedFilter[]>([]);

  useEffect(() => {
    setFilters(allSalesFilters());
  }, []);

  const refresh = () => setFilters(allSalesFilters());

  const handleSave = () => {
    const label = window.prompt("اسم الفلتر المحفوظ:");
    if (!label?.trim()) return;
    const id = `custom-${Date.now()}`;
    saveCustomSalesFilter({ id, label: label.trim(), state: { ...current } });
    refresh();
    toast.success("تم حفظ الفلتر");
  };

  return (
    <div className="flex flex-wrap items-center gap-2">
      <span className="text-xs text-muted-foreground flex items-center gap-1">
        <Bookmark className="h-3.5 w-3.5" />
        فلاتر سريعة:
      </span>
      {filters.map((f) => (
        <div key={f.id} className="inline-flex items-center rounded-md border overflow-hidden">
          <Button
            type="button"
            size="sm"
            variant="ghost"
            className="h-8 rounded-none px-3"
            onClick={() => onApply(f.state)}
          >
            {f.label}
          </Button>
          {!f.builtin && (
            <button
              type="button"
              className="h-8 px-2 text-muted-foreground hover:bg-destructive/10 hover:text-destructive border-r"
              onClick={() => {
                deleteCustomSalesFilter(f.id);
                refresh();
                toast.success("تم حذف الفلتر");
              }}
              aria-label={`حذف ${f.label}`}
            >
              <X className="h-3.5 w-3.5" />
            </button>
          )}
        </div>
      ))}
      <Button type="button" size="sm" variant="ghost" className="h-8" onClick={handleSave}>
        حفظ الفلتر الحالي
      </Button>
    </div>
  );
}
