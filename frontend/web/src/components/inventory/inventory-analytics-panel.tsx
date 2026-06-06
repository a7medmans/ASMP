"use client";

import { useMemo, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { ArrowDownLeft, ArrowUpRight, ChevronDown, ClipboardList } from "lucide-react";
import Link from "next/link";
import { reportsApi } from "@/lib/api/reports";
import { queryKeys } from "@/lib/query/keys";
import { getSalesDateRange, type SalesDatePreset } from "@/lib/sales/date-presets";
import { cn } from "@/lib/utils";
import { ContentCard, EmptyState, KpiCard, StatsGrid } from "@/components/shared";
import { Button } from "@/components/ui/button";
import { ReportBarChart } from "@/components/reports/report-chart";
import { SalesDatePresets } from "@/components/sales/sales-date-presets";
import { Package } from "lucide-react";
import {
  inventoryMovementSummaryLabel,
  inventoryPeriodInboundQuantity,
  inventoryPeriodMovementCount,
  inventoryPeriodNetQuantity,
  inventoryPeriodOutboundQuantity,
} from "@/lib/inventory/inventory-analytics-display";

const initialRange = getSalesDateRange("month");

function formatSignedQuantity(value: number): string {
  const formatted = Math.abs(value).toLocaleString();
  if (value > 0) return `+${formatted}`;
  if (value < 0) return `-${formatted}`;
  return formatted;
}

export function InventoryAnalyticsPanel() {
  const [open, setOpen] = useState(true);
  const [preset, setPreset] = useState<SalesDatePreset>("month");
  const [dateFrom, setDateFrom] = useState(initialRange.from);
  const [dateTo, setDateTo] = useState(initialRange.to);

  const { data, isLoading } = useQuery({
    queryKey: queryKeys.reports.inventory({ from: dateFrom, to: dateTo }),
    queryFn: () => reportsApi.inventory({ from: dateFrom, to: dateTo }),
    enabled: open,
  });

  const periodKpis = useMemo(() => {
    if (!data) return null;
    return {
      movementCount: inventoryPeriodMovementCount(data.movements),
      netQuantity: inventoryPeriodNetQuantity(data.movements),
      inbound: inventoryPeriodInboundQuantity(data.movements),
      outbound: inventoryPeriodOutboundQuantity(data.movements),
    };
  }, [data]);

  return (
    <ContentCard
      title="تحليل المخزون"
      toolbar={
        <div className="flex flex-wrap items-center gap-2">
          <Button type="button" variant="ghost" size="sm" asChild>
            <Link href="/reports?tab=inventory">التقارير</Link>
          </Button>
          <Button type="button" variant="ghost" size="sm" onClick={() => setOpen((v) => !v)}>
            {open ? "إخفاء" : "عرض"}
            <ChevronDown className={cn("h-4 w-4 mr-1 transition-transform", open && "rotate-180")} />
          </Button>
        </div>
      }
      contentClassName={open ? "space-y-4" : "hidden"}
    >
      <SalesDatePresets
        preset={preset}
        dateFrom={dateFrom}
        dateTo={dateTo}
        onPresetChange={(p) => {
          setPreset(p);
          if (p !== "custom") {
            const range = getSalesDateRange(p);
            setDateFrom(range.from);
            setDateTo(range.to);
          }
        }}
        onDateFromChange={(v) => {
          setDateFrom(v);
          setPreset("custom");
        }}
        onDateToChange={(v) => {
          setDateTo(v);
          setPreset("custom");
        }}
      />

      {isLoading ? (
        <p className="text-sm text-muted-foreground py-4">جارٍ تحميل التحليل...</p>
      ) : data && periodKpis ? (
        <>
          <StatsGrid columns={4}>
            <KpiCard
              title="قيمة المخزون الحالي"
              value={data.totalValue.toLocaleString("ar-SA", { style: "currency", currency: "SAR" })}
              icon={Package}
              accent="emerald"
            />
            <KpiCard title="عدد الأصناف" value={data.productCount} icon={Package} accent="blue" />
            <KpiCard title="منخفض المخزون" value={data.lowStockCount} icon={Package} accent="amber" />
            <KpiCard title="نفد المخزون" value={data.outOfStockCount} icon={Package} accent="violet" />
          </StatsGrid>
          <StatsGrid columns={4}>
            <KpiCard
              title="حركات الفترة"
              value={periodKpis.movementCount.toLocaleString()}
              icon={ClipboardList}
              accent="blue"
              subtitle="عدد القيود في الفترة المحددة"
            />
            <KpiCard
              title="صافي الكمية"
              value={formatSignedQuantity(periodKpis.netQuantity)}
              icon={Package}
              accent={periodKpis.netQuantity >= 0 ? "emerald" : "rose"}
              subtitle="مجموع الزيادة والنقص"
            />
            <KpiCard
              title="وارد"
              value={periodKpis.inbound.toLocaleString()}
              icon={ArrowDownLeft}
              accent="emerald"
              subtitle="زيادات المخزون"
            />
            <KpiCard
              title="صادر"
              value={periodKpis.outbound.toLocaleString()}
              icon={ArrowUpRight}
              accent="amber"
              subtitle="خصومات المخزون"
            />
          </StatsGrid>

          <div className="grid lg:grid-cols-2 gap-4">
            <div className="rounded-lg border p-4">
              <h3 className="font-semibold mb-4 text-sm">حركات الفترة (كمية)</h3>
              {data.movements.length ? (
                <ReportBarChart
                  data={data.movements.map((m) => ({
                    label: inventoryMovementSummaryLabel(String(m.transactionTypeId), m.transactionTypeLabel),
                    value: Math.abs(m.quantityDelta),
                  }))}
                  valueLabel="الكمية"
                />
              ) : (
                <EmptyState title="لا حركات في هذه الفترة" icon={Package} />
              )}
            </div>
            <div className="rounded-lg border p-4">
              <h3 className="font-semibold mb-4 text-sm">أعلى 10 أصناف قيمة</h3>
              {data.topByValue.length ? (
                <ReportBarChart
                  data={data.topByValue.map((p) => ({
                    label: p.name.slice(0, 18),
                    value: p.value,
                  }))}
                  valueLabel="القيمة"
                />
              ) : (
                <EmptyState title="لا بيانات" icon={Package} />
              )}
            </div>
          </div>
        </>
      ) : null}
    </ContentCard>
  );
}
