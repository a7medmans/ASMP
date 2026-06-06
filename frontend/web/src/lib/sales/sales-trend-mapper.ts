import type { DailySalesReport } from "@/lib/api/sales";
import type { SalesTrendPoint } from "@/components/sales/sales-trend-chart";

function toAmount(value: unknown): number {
  const n = Number(value);
  return Number.isFinite(n) ? n : 0;
}

function pickAmount(row: Record<string, unknown>, ...keys: string[]): number {
  for (const key of keys) {
    if (row[key] !== undefined && row[key] !== null) return toAmount(row[key]);
  }
  return 0;
}

export function toSalesTrendPoint(row: DailySalesReport["rows"][number]): SalesTrendPoint {
  const r = row as DailySalesReport["rows"][number] & Record<string, unknown>;
  const grossSales = pickAmount(r, "grossSales", "GrossSales");
  const netSales = pickAmount(r, "netSales", "NetSales");
  const taxTotal = pickAmount(r, "taxTotal", "TaxTotal");
  const returnsTotal = pickAmount(r, "returnsTotal", "ReturnsTotal");
  const cogsTotal = pickAmount(r, "cogsTotal", "CogsTotal");

  return {
    date: String(r.date),
    grossSales,
    netSales,
    taxTotal,
    returnsTotal,
    invoiceCount: pickAmount(r, "invoiceCount", "InvoiceCount"),
    posCount: pickAmount(r, "posCount", "PosCount"),
    cogsTotal,
  };
}
