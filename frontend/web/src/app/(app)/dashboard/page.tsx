"use client";

import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import {
  Users,
  TrendingUp,
  Package,
  Wallet,
  ShoppingCart,
  BarChart3,
  ArrowLeft,
  Calculator,
} from "lucide-react";

import { customersApi } from "@/lib/api/customers";
import { accountingApi } from "@/lib/api/accounting";
import { reportsApi } from "@/lib/api/reports";
import { queryKeys } from "@/lib/query/keys";
import { accountingQueryKeys } from "@/lib/query/accounting-keys";
import { getAccountingDateRange, todayIso } from "@/lib/accounting/date-presets";
import { usePermissions } from "@/hooks/use-permissions";
import { useAuthStore } from "@/store/auth-store";
import { formatCurrency } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import {
  PageShell,
  KpiCard,
  StatsGrid,
  WidgetGrid,
  DashboardWidget,
} from "@/components/shared";

export default function DashboardPage() {
  const canFetch = useAuthStore((s) => s.isAuthenticated());
  const { canReadAccounting } = usePermissions();
  const monthRange = getAccountingDateRange("month");

  const { data: stats, isLoading: customersLoading } = useQuery({
    queryKey: queryKeys.customers.stats,
    queryFn: customersApi.stats,
    enabled: canFetch,
  });

  const { data: kpis, isLoading: kpisLoading } = useQuery({
    queryKey: queryKeys.reports.dashboard({ from: monthRange.from, to: monthRange.to }),
    queryFn: () => reportsApi.dashboard({ from: monthRange.from, to: monthRange.to }),
    enabled: canFetch,
  });

  const { data: monthPl, isLoading: plLoading } = useQuery({
    queryKey: accountingQueryKeys.profitLoss(monthRange.from, monthRange.to),
    queryFn: () => accountingApi.reports.profitLoss(monthRange.from, monthRange.to),
    enabled: canFetch && canReadAccounting,
  });

  const { data: financialSummary, isLoading: fsLoading } = useQuery({
    queryKey: accountingQueryKeys.financialSummary(todayIso()),
    queryFn: () => accountingApi.reports.financialSummary(todayIso()),
    enabled: canFetch && canReadAccounting,
  });

  return (
    <PageShell title="لوحة التحكم" description={kpis?.branchName ? `فرع: ${kpis.branchName}` : "نظرة عامة على نشاط مركز الخدمة"}>
      <StatsGrid>
        <KpiCard
          title="مبيعات اليوم"
          value={formatCurrency(kpis?.todaySales ?? 0)}
          icon={TrendingUp}
          accent="blue"
          loading={kpisLoading}
        />
        <KpiCard
          title="مبيعات الشهر"
          value={formatCurrency(kpis?.periodSales ?? 0)}
          icon={ShoppingCart}
          accent="emerald"
          loading={kpisLoading}
        />
        <KpiCard
          title="فواتير الشهر"
          value={kpis?.periodInvoiceCount ?? 0}
          icon={BarChart3}
          accent="amber"
          loading={kpisLoading}
        />
        <Link
          href="/inventory?tab=stock"
          className="text-start rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring block"
        >
          <KpiCard
            title="قيمة المخزون"
            value={formatCurrency(kpis?.inventoryValue ?? 0)}
            icon={Package}
            accent="violet"
            loading={kpisLoading}
            subtitle="اضغط لعرض المخزون"
            className="h-full transition-colors hover:border-violet-500/50"
          />
        </Link>
        <KpiCard
          title="إجمالي العملاء"
          value={stats?.totalCustomers ?? kpis?.customerCount ?? 0}
          icon={Users}
          accent="blue"
          loading={customersLoading}
        />
        <KpiCard
          title="ربح تقديري (شهر)"
          value={formatCurrency(kpis?.periodGrossProfitEstimate ?? 0)}
          icon={TrendingUp}
          accent="emerald"
          loading={kpisLoading}
        />
        {canReadAccounting ? (
          <Link
            href="/accounting?tab=pl"
            className="text-start rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring block"
          >
            <KpiCard
              title="صافي الربح (شهر)"
              value={formatCurrency(monthPl?.netProfit ?? 0)}
              icon={Calculator}
              accent={(monthPl?.netProfit ?? 0) >= 0 ? "emerald" : "rose"}
              loading={plLoading}
              subtitle="من قائمة الدخل — المحاسبة"
              className="h-full transition-colors hover:border-emerald-500/50"
            />
          </Link>
        ) : (
          <KpiCard
            title="ذمم العملاء"
            value={formatCurrency(kpis?.accountsReceivable ?? 0)}
            icon={Wallet}
            accent="amber"
            loading={kpisLoading}
          />
        )}
        {canReadAccounting && (
          <Link
            href="/accounting"
            className="text-start rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring block"
          >
            <KpiCard
              title="النقد والبنوك"
              value={formatCurrency(financialSummary?.cashBalance ?? 0)}
              icon={Wallet}
              accent="blue"
              loading={fsLoading}
              subtitle="ملخص مالي — المحاسبة"
              className="h-full transition-colors hover:border-blue-500/50"
            />
          </Link>
        )}
        <Link
          href="/inventory?tab=stock&filter=low"
          className="text-start rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring block"
        >
          <KpiCard
            title="تنبيه مخزون"
            value={kpis?.lowStockCount ?? 0}
            icon={Package}
            accent="violet"
            loading={kpisLoading}
            subtitle="أصناف منخفضة"
            className="h-full transition-colors hover:border-violet-500/50"
          />
        </Link>
      </StatsGrid>

      <WidgetGrid>
        <DashboardWidget title="الإجراءات السريعة" description="أكثر العمليات استخداماً">
          <div className="flex flex-wrap gap-3">
            <Button asChild>
              <Link href="/pos">
                <ShoppingCart className="size-4" />
                نقطة البيع
                <ArrowLeft className="size-4" />
              </Link>
            </Button>
            <Button asChild variant="outline">
              <Link href="/reports">
                <BarChart3 className="size-4" />
                التقارير
                <ArrowLeft className="size-4" />
              </Link>
            </Button>
            {canReadAccounting && (
              <Button asChild variant="outline">
                <Link href="/accounting">
                  <Calculator className="size-4" />
                  المحاسبة
                  <ArrowLeft className="size-4" />
                </Link>
              </Button>
            )}
            <Button asChild variant="outline">
              <Link href="/customers">
                <Users className="size-4" />
                العملاء
              </Link>
            </Button>
          </div>
        </DashboardWidget>

        <DashboardWidget title="ملخص مالي" description="الشهر الحالي">
          <div className="space-y-2 text-sm">
            <div className="flex justify-between">
              <span className="text-muted-foreground">المشتريات</span>
              <span className="font-medium">{formatCurrency(kpis?.periodPurchases ?? 0)}</span>
            </div>
            <div className="flex justify-between">
              <span className="text-muted-foreground">المرتجعات</span>
              <span className="font-medium text-red-600">{formatCurrency(kpis?.periodReturns ?? 0)}</span>
            </div>
            <div className="flex justify-between">
              <span className="text-muted-foreground">ذمم الموردين</span>
              <span className="font-medium">{formatCurrency(kpis?.accountsPayable ?? 0)}</span>
            </div>
            {canReadAccounting && monthPl && (
              <>
                <div className="flex justify-between border-t pt-2">
                  <span className="text-muted-foreground">إيرادات مرحّلة (GL)</span>
                  <span className="font-medium text-emerald-600">{formatCurrency(monthPl.totalRevenue)}</span>
                </div>
                <div className="flex justify-between">
                  <span className="text-muted-foreground">صافي الربح (GL)</span>
                  <span className="font-medium">{formatCurrency(monthPl.netProfit)}</span>
                </div>
              </>
            )}
          </div>
          {canReadAccounting && (
            <Button asChild variant="link" size="sm" className="mt-2 px-0">
              <Link href="/accounting?tab=pl">قائمة الدخل الكاملة</Link>
            </Button>
          )}
        </DashboardWidget>
      </WidgetGrid>
    </PageShell>
  );
}
