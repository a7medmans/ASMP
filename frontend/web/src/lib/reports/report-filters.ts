import type { ReportFilters } from "@/lib/api/reports";
import { parseReportCategoryFilter } from "@/lib/reports/product-categories";
import { getSalesDateRange, todayIso, toLocalIsoDate } from "@/lib/sales/date-presets";

export type ReportGroupBy = "day" | "month";

export type ReportFiltersState = {
  from: string;
  to: string;
  branchId: string;
  groupBy: ReportGroupBy;
  categoryFilter: string;
  supplierId: string;
};

/** آخر 30 يوم — تقويم العمل (Asia/Riyadh) */
export const defaultReportFrom = () => {
  const to = todayIso();
  const [y, m, d] = to.split("-").map(Number);
  const fromDate = new Date(y, m - 1, d);
  fromDate.setDate(fromDate.getDate() - 30);
  return toLocalIsoDate(fromDate);
};

export const defaultReportTo = () => todayIso();

/** أول يوم في الشهر الحالي → اليوم (تقويم العمل، بدون UTC) */
export function currentMonthDateRange(): { from: string; to: string } {
  return getSalesDateRange("month");
}

/** معاملات dashboard العلوي — شهر حالي + فرع المستخدم (بدون فلاتر التبويب) */
export function headerDashboardApiParams(options: {
  branchId?: number | null;
  isGlobalAdmin?: boolean;
}): { from: string; to: string; branchId?: number } {
  const { from, to } = currentMonthDateRange();
  const branchId = options.isGlobalAdmin ? undefined : (options.branchId ?? undefined);
  return { from, to, branchId };
}

/** للمدير العام: لا نثبّت فرعاً افتراضياً حتى تُعرض كل الفروع (مهم مع بيانات البذر على HQ). */
export function createDefaultReportFilters(
  branchId?: number | null,
  options?: { isGlobalAdmin?: boolean },
): ReportFiltersState {
  const useBranch = options?.isGlobalAdmin ? undefined : branchId;
  return {
    from: defaultReportFrom(),
    to: defaultReportTo(),
    branchId: useBranch ? String(useBranch) : "",
    groupBy: "day",
    categoryFilter: "",
    supplierId: "",
  };
}

/** يحوّل حالة الفلاتر إلى معاملات API الموحّدة */
export function toReportApiParams(state: ReportFiltersState): ReportFilters & { groupBy: ReportGroupBy } {
  const category = parseReportCategoryFilter(state.categoryFilter);
  return {
    from: state.from,
    to: state.to,
    branchId: state.branchId ? Number(state.branchId) : undefined,
    groupBy: state.groupBy,
    supplierId: state.supplierId ? Number(state.supplierId) : undefined,
    ...category,
  };
}

export function groupByLabel(groupBy: ReportGroupBy): string {
  return groupBy === "month" ? "شهري" : "يومي";
}

/** يضمن أن «من» لا يتجاوز «إلى» */
export function normalizeReportDateRange(from: string, to: string): { from: string; to: string } {
  if (!from || !to) return { from, to };
  if (from <= to) return { from, to };
  return { from: to, to: from };
}

export function applyReportFilterPatch(
  prev: ReportFiltersState,
  patch: Partial<ReportFiltersState>,
): ReportFiltersState {
  const next = { ...prev, ...patch };
  if (patch.from !== undefined || patch.to !== undefined) {
    const normalized = normalizeReportDateRange(next.from, next.to);
    next.from = normalized.from;
    next.to = normalized.to;
  }
  return next;
}
