import type { DashboardKpis } from "./reports";

/** يدعم استجابة الـ API القديمة (monthSales) والجديدة (periodSales) */
export function normalizeDashboardKpis(raw: Record<string, unknown>): DashboardKpis {
  const num = (key: string, legacy?: string) => {
    const v = raw[key] ?? (legacy ? raw[legacy] : undefined);
    return typeof v === "number" ? v : Number(v) || 0;
  };
  const str = (key: string) => (typeof raw[key] === "string" ? (raw[key] as string) : "");

  return {
    branchId: (raw.branchId as number | null | undefined) ?? null,
    branchName: (raw.branchName as string | null | undefined) ?? null,
    periodFrom: str("periodFrom") || str("from"),
    periodTo: str("periodTo") || str("to"),
    todaySales: num("todaySales"),
    periodSales: num("periodSales", "monthSales"),
    periodInvoiceCount: num("periodInvoiceCount", "monthInvoiceCount"),
    periodPurchases: num("periodPurchases", "monthPurchases"),
    inventoryValue: num("inventoryValue"),
    lowStockCount: num("lowStockCount"),
    customerCount: num("customerCount"),
    periodReturns: num("periodReturns", "monthReturns"),
    periodGrossProfitEstimate: num("periodGrossProfitEstimate", "grossProfitEstimate"),
    accountsReceivable: num("accountsReceivable"),
    accountsPayable: num("accountsPayable"),
  };
}
