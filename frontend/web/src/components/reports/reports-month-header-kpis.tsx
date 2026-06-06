"use client";

import { memo, useMemo } from "react";
import { useQuery } from "@tanstack/react-query";
import { reportsApi } from "@/lib/api/reports";
import { headerDashboardApiParams } from "@/lib/reports/report-filters";
import { todayIso } from "@/lib/sales/date-presets";
import { queryKeys } from "@/lib/query/keys";
import { useAuthStore } from "@/store/auth-store";
import { ReportsHeaderKpis } from "@/components/reports/reports-header-kpis";

/** يُحمَّل مرة واحدة للشهر الحالي — لا يتأثر بتغيير فلاتر التصفية */
function ReportsMonthHeaderKpisInner() {
  const user = useAuthStore((s) => s.user);
  const canFetch = useAuthStore((s) => s.isAuthenticated());

  const monthKey = useMemo(() => todayIso().slice(0, 7), []);
  const apiParams = useMemo(
    () =>
      headerDashboardApiParams({
        branchId: user?.branchId,
        isGlobalAdmin: user?.isGlobalAdmin,
      }),
    [user?.branchId, user?.isGlobalAdmin],
  );

  const { data, isLoading, isError } = useQuery({
    queryKey: queryKeys.reports.headerMonthDashboard(monthKey, user?.branchId, user?.isGlobalAdmin),
    queryFn: () => reportsApi.dashboard(apiParams),
    enabled: canFetch,
    staleTime: 10 * 60 * 1000,
    gcTime: 30 * 60 * 1000,
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
  });

  return (
    <>
      <ReportsHeaderKpis dashboard={data} loading={isLoading && !data} />
      {isError && (
        <p className="mt-2 text-xs text-destructive">تعذّر تحميل ملخص الشهر الحالي.</p>
      )}
    </>
  );
}

export const ReportsMonthHeaderKpis = memo(ReportsMonthHeaderKpisInner);
