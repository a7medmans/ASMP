export type SalesProfitInputs = {
  netSales: number;
  taxTotal: number;
  cogsTotal: number;
  returnsTotal: number;
};

/** إيراد بعد الضريبة والمرتجعات والتكلفة — متوافق مع تقارير التصدير. */
export function estimateSalesGrossProfit(row: SalesProfitInputs): number {
  const netSales = toAmount(row.netSales);
  const taxTotal = toAmount(row.taxTotal);
  const cogsTotal = toAmount(row.cogsTotal);
  const returnsTotal = toAmount(row.returnsTotal);
  return netSales - taxTotal - cogsTotal - returnsTotal;
}

export function salesRevenueExTax(row: Pick<SalesProfitInputs, "netSales" | "taxTotal">): number {
  return toAmount(row.netSales) - toAmount(row.taxTotal);
}

function toAmount(value: unknown): number {
  const n = Number(value);
  return Number.isFinite(n) ? n : 0;
}
