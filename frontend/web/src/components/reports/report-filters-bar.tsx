"use client";

import type { ReactNode } from "react";
import Link from "next/link";
import { Download, FileSpreadsheet, SlidersHorizontal } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { ReportCategoryFilter } from "@/components/reports/report-category-filter";
import type { ReportFiltersState } from "@/lib/reports/report-filters";
import { groupByLabel, type ReportGroupBy } from "@/lib/reports/report-filters";
import { useAuthStore } from "@/store/auth-store";
import { cn } from "@/lib/utils";

type ExportAction = {
  label: string;
  format: "csv" | "pdf" | "xlsx";
  onExport: () => void;
};

type Props = {
  filters: ReportFiltersState;
  onChange: (patch: Partial<ReportFiltersState>) => void;
  showCategory?: boolean;
  showGroupBy?: boolean;
  exports?: ExportAction[];
  extra?: ReactNode;
  extraLabel?: string;
  branchLabel?: string;
  activeCategoryLabel?: string | null;
  activeSupplierLabel?: string | null;
  isError?: boolean;
  showEmptyHint?: boolean;
  emptyHintText?: string;
  uncategorizedProducts?: number;
};

const fieldClass = "h-8 text-sm";
const triggerClass = "h-8 w-full min-w-[7rem] text-sm";

function FilterField({
  label,
  children,
  className,
}: {
  label: string;
  children: ReactNode;
  className?: string;
}) {
  return (
    <div className={cn("flex flex-col gap-1 min-w-0", className)}>
      <Label className="text-[11px] font-medium text-muted-foreground leading-none">{label}</Label>
      {children}
    </div>
  );
}

function FilterDivider() {
  return <div className="hidden sm:block w-px h-8 bg-border/70 self-end shrink-0" aria-hidden />;
}

export function ReportFiltersBar({
  filters,
  onChange,
  showCategory = true,
  showGroupBy = true,
  exports = [],
  extra,
  extraLabel = "المنتج",
  branchLabel,
  activeCategoryLabel,
  activeSupplierLabel,
  isError,
  showEmptyHint,
  emptyHintText = "لا مبيعات للفترة والفرع المحدّدين في التصفية. جرّب توسيع التواريخ أو تغيير الفرع.",
  uncategorizedProducts,
}: Props) {
  const user = useAuthStore((s) => s.user);
  const branches = user?.branches ?? [];
  const showBranch = branches.length > 1 || user?.isGlobalAdmin;

  const hasAlerts = isError || showEmptyHint || (uncategorizedProducts != null && uncategorizedProducts > 0);

  return (
    <section
      dir="rtl"
      className="rounded-lg border border-border/80 bg-muted/20 px-3 py-2.5 shadow-sm"
      aria-label="فلاتر التقارير"
    >
      {/* ملخص سريع — يقرأ من اليمين */}
      <div className="flex flex-wrap items-center gap-x-2 gap-y-1 text-[11px] text-muted-foreground pb-2 mb-2 border-b border-border/60">
        <SlidersHorizontal className="size-3.5 shrink-0 opacity-70" aria-hidden />
        <span className="font-medium text-foreground/80">التصفية</span>
        <span className="opacity-40">|</span>
        <span>{branchLabel ?? "—"}</span>
        <span className="opacity-40">|</span>
        <span>
          <span className="text-foreground/70">من </span>
          <span dir="ltr" className="tabular-nums">{filters.from}</span>
          <span className="text-foreground/70"> إلى </span>
          <span dir="ltr" className="tabular-nums">{filters.to}</span>
        </span>
        {activeCategoryLabel && (
          <>
            <span className="opacity-40">|</span>
            <span className="rounded bg-primary/10 text-primary px-1.5 py-0.5">{activeCategoryLabel}</span>
          </>
        )}
        {activeSupplierLabel && (
          <>
            <span className="opacity-40">|</span>
            <span className="rounded bg-primary/10 text-primary px-1.5 py-0.5">{activeSupplierLabel}</span>
          </>
        )}
      </div>

      {hasAlerts && (
        <div className="space-y-1 text-[11px] mb-2 pb-2 border-b border-border/60">
          {isError && (
            <p className="text-destructive">تعذّر تحميل بيانات التقرير للفترة المحدّدة — تحقق من الفرع أو أعد تشغيل الخادم.</p>
          )}
          {showEmptyHint && (
            <p className="text-amber-700 dark:text-amber-400">{emptyHintText}</p>
          )}
          {uncategorizedProducts != null && uncategorizedProducts > 0 && (
            <p className="text-amber-700 dark:text-amber-400">
              {uncategorizedProducts} منتجاً بدون فئة —{" "}
              <Link href="/inventory?tab=products" className="underline font-medium">
                المخزون → المنتجات
              </Link>
            </p>
          )}
        </div>
      )}

      {/* صف الفلاتر: من اليمين → اليسار */}
      <div className="flex flex-wrap items-end gap-x-3 gap-y-2">
        {showBranch && (
          <FilterField label="الفرع" className="w-[9.5rem]">
            <Select
              value={filters.branchId || "default"}
              onValueChange={(v) => onChange({ branchId: v === "default" ? "" : v })}
            >
              <SelectTrigger className={triggerClass}>
                <SelectValue placeholder="الافتراضي" />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="default">الفرع الافتراضي</SelectItem>
                {branches.map((b) => (
                  <SelectItem key={b.id} value={String(b.id)}>
                    {b.name}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </FilterField>
        )}

        <FilterField label="من" className="w-[8.5rem]">
          <Input
            type="date"
            value={filters.from}
            max={filters.to || undefined}
            onChange={(e) => onChange({ from: e.target.value })}
            className={cn(fieldClass, "tabular-nums")}
            dir="ltr"
          />
        </FilterField>

        <FilterField label="إلى" className="w-[8.5rem]">
          <Input
            type="date"
            value={filters.to}
            min={filters.from || undefined}
            onChange={(e) => onChange({ to: e.target.value })}
            className={cn(fieldClass, "tabular-nums")}
            dir="ltr"
          />
        </FilterField>

        {(showGroupBy || showCategory || extra) && <FilterDivider />}

        {showGroupBy && (
          <FilterField label="التجميع" className="w-[6.5rem]">
            <Select
              value={filters.groupBy}
              onValueChange={(v) => onChange({ groupBy: v as ReportGroupBy })}
            >
              <SelectTrigger className={triggerClass}>
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="day">{groupByLabel("day")}</SelectItem>
                <SelectItem value="month">{groupByLabel("month")}</SelectItem>
              </SelectContent>
            </Select>
          </FilterField>
        )}

        {showCategory && (
          <FilterField label="فئة المنتج" className="w-[10rem]">
            <ReportCategoryFilter
              value={filters.categoryFilter}
              onChange={(categoryFilter) => onChange({ categoryFilter })}
              className={triggerClass}
            />
          </FilterField>
        )}

        {extra && (
          <>
            <FilterDivider />
            <FilterField label={extraLabel} className="min-w-[11rem] flex-1 max-w-md">
              {extra}
            </FilterField>
          </>
        )}

        {exports.length > 0 && (
          <div className="flex flex-wrap items-center gap-1.5 ms-auto pt-1 sm:pt-0">
            {exports.map((ex) => (
              <Button
                key={`${ex.format}-${ex.label}`}
                variant="outline"
                size="sm"
                className="h-8 text-xs px-2.5"
                onClick={ex.onExport}
              >
                {(ex.format === "csv" || ex.format === "xlsx") ? (
                  <FileSpreadsheet className="size-3.5 ms-1" />
                ) : (
                  <Download className="size-3.5 ms-1" />
                )}
                {ex.label}
              </Button>
            ))}
          </div>
        )}
      </div>
    </section>
  );
}
