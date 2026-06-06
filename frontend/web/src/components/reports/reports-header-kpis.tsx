"use client";

import { memo } from "react";
import { BarChart3, Package, TrendingUp, Wallet } from "lucide-react";
import { KpiCard } from "@/components/shared";
import { ReportKpiStrip } from "@/components/reports/report-kpi-strip";
import type { DashboardKpis } from "@/lib/api/reports";
import { formatCurrency } from "@/lib/utils";

type Props = {
  dashboard?: DashboardKpis;
  loading?: boolean;
};

/** ثمانية مؤشرات للشهر الحالي — مستقلة عن فلاتر التصفية تحت التبويبات */
function ReportsHeaderKpisInner({ dashboard, loading }: Props) {
  const branchNote = dashboard?.branchName ? dashboard.branchName : null;
  const periodNote =
    dashboard?.periodFrom && dashboard?.periodTo
      ? `${dashboard.periodFrom} — ${dashboard.periodTo}`
      : null;

  return (
    <section aria-label="مؤشرات الشهر الحالي">
      <div className="mb-2 flex flex-wrap items-baseline gap-x-2 gap-y-0.5">
        <h2 className="text-sm font-semibold text-foreground">ملخص الشهر الحالي</h2>
        {periodNote && (
          <span dir="ltr" className="text-xs tabular-nums text-muted-foreground">
            {periodNote}
          </span>
        )}
        {branchNote && (
          <>
            <span className="text-xs text-muted-foreground opacity-50">·</span>
            <span className="text-xs text-muted-foreground">{branchNote}</span>
          </>
        )}
      </div>
      <p className="mb-3 text-[11px] text-muted-foreground">
        هذه المؤشرات ثابتة على الشهر الجاري. التقارير والمخططات تحت التبويبات تتبع فلاتر التصفية.
      </p>
      <ReportKpiStrip columns={4}>
        <KpiCard
          title="مبيعات الشهر"
          value={formatCurrency(dashboard?.periodSales ?? 0)}
          icon={TrendingUp}
          accent="emerald"
          loading={loading}
        />
        <KpiCard
          title="فواتير الشهر"
          value={dashboard?.periodInvoiceCount ?? 0}
          icon={BarChart3}
          accent="blue"
          loading={loading}
        />
        <KpiCard
          title="مرتجعات الشهر"
          value={formatCurrency(dashboard?.periodReturns ?? 0)}
          icon={BarChart3}
          accent="amber"
          loading={loading}
        />
        <KpiCard
          title="ربح تقديري (الشهر)"
          value={formatCurrency(dashboard?.periodGrossProfitEstimate ?? 0)}
          icon={TrendingUp}
          accent="violet"
          loading={loading}
        />
        <KpiCard
          title="مبيعات اليوم"
          value={formatCurrency(dashboard?.todaySales ?? 0)}
          icon={TrendingUp}
          accent="blue"
          loading={loading}
        />
        <KpiCard
          title="مشتريات الشهر"
          value={formatCurrency(dashboard?.periodPurchases ?? 0)}
          icon={Package}
          accent="amber"
          loading={loading}
        />
        <KpiCard
          title="قيمة المخزون"
          value={formatCurrency(dashboard?.inventoryValue ?? 0)}
          icon={Package}
          accent="violet"
          loading={loading}
        />
        <KpiCard
          title="ذمم العملاء"
          value={formatCurrency(dashboard?.accountsReceivable ?? 0)}
          icon={Wallet}
          accent="blue"
          loading={loading}
        />
      </ReportKpiStrip>
    </section>
  );
}

export const ReportsHeaderKpis = memo(ReportsHeaderKpisInner);
