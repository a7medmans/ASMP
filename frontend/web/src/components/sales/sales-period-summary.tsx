"use client";

import { useState } from "react";
import { BarChart3, ChevronDown, Receipt, TrendingUp, CreditCard } from "lucide-react";
import { ContentCard, KpiCard, StatsGrid, LoadingState } from "@/components/shared";
import { Button } from "@/components/ui/button";
import { SalesTrendChart } from "@/components/sales/sales-trend-chart";
import { toSalesTrendPoint } from "@/lib/sales/sales-trend-mapper";
import { formatCurrency } from "@/lib/utils";
import type { DailySalesReport } from "@/lib/api/sales";
import { cn } from "@/lib/utils";

type Props = {
  report: DailySalesReport | undefined;
  isLoading: boolean;
  dateFrom: string;
  dateTo: string;
  onDayClick?: (date: string) => void;
};

export function SalesPeriodSummary({ report, isLoading, dateFrom, dateTo, onDayClick }: Props) {
  const [chartOpen, setChartOpen] = useState(true);
  const [tableOpen, setTableOpen] = useState(false);

  if (isLoading) {
    return <LoadingState label="جارٍ تحميل ملخص الفترة..." className="py-8" />;
  }
  if (!report) return null;

  const chartData = report.rows.map(toSalesTrendPoint);

  return (
    <div className="space-y-3">
      <div className="flex items-center justify-between gap-2">
        <p className="text-sm text-muted-foreground">
          ملخص الفترة {dateFrom} — {dateTo} · {report.totalInvoices} فاتورة
        </p>
      </div>

      <StatsGrid columns={4}>
        <KpiCard title="إجمالي المبيعات" value={formatCurrency(report.totalGross)} icon={BarChart3} accent="blue" />
        <KpiCard title="الضريبة" value={formatCurrency(report.totalTax)} icon={Receipt} accent="violet" />
        <KpiCard title="المرتجعات" value={formatCurrency(report.totalReturns)} icon={CreditCard} accent="amber" />
        <KpiCard
          title="صافي"
          value={formatCurrency(report.totalNet - report.totalReturns)}
          icon={TrendingUp}
          accent="emerald"
        />
      </StatsGrid>

      {report.rows.length > 0 && (
        <ContentCard
          title="اتجاه المبيعات"
          description="صافي وإجمالي المبيعات مقابل المرتجعات يومياً"
          toolbar={
            <Button type="button" variant="ghost" size="sm" onClick={() => setChartOpen((v) => !v)}>
              {chartOpen ? "إخفاء" : "عرض"}
              <ChevronDown className={cn("h-4 w-4 mr-1 transition-transform", chartOpen && "rotate-180")} />
            </Button>
          }
          contentClassName={chartOpen ? undefined : "hidden"}
        >
          <SalesTrendChart data={chartData} onDayClick={onDayClick} />
        </ContentCard>
      )}

      {report.rows.length > 0 && (
        <div className="rounded-lg border bg-card shadow-sm">
          <button
            type="button"
            className="flex w-full items-center justify-between gap-3 p-4 text-right hover:bg-muted/40"
            onClick={() => setTableOpen((v) => !v)}
          >
            <span className="font-medium text-sm">تفاصيل يومية</span>
            <ChevronDown className={cn("h-4 w-4 text-muted-foreground transition-transform", tableOpen && "rotate-180")} />
          </button>
          {tableOpen && (
            <div className="border-t overflow-x-auto">
              <table className="w-full text-sm">
                <thead>
                  <tr className="border-b bg-muted/30 text-muted-foreground">
                    <th className="text-right py-2 px-4">التاريخ</th>
                    <th className="text-right py-2 px-4">فواتير</th>
                    <th className="text-right py-2 px-4">POS</th>
                    <th className="text-right py-2 px-4">إجمالي</th>
                    <th className="text-right py-2 px-4">ضريبة</th>
                    <th className="text-right py-2 px-4">مرتجعات</th>
                  </tr>
                </thead>
                <tbody>
                  {report.rows.map((row) => (
                    <tr
                      key={row.date}
                      className={cn(
                        "border-b last:border-0",
                        onDayClick && "cursor-pointer hover:bg-muted/40",
                      )}
                      onClick={() => onDayClick?.(row.date)}
                    >
                      <td className="py-2 px-4">{row.date}</td>
                      <td className="py-2 px-4">{row.invoiceCount}</td>
                      <td className="py-2 px-4">{row.posCount}</td>
                      <td className="py-2 px-4 tabular-nums">{formatCurrency(row.grossSales)}</td>
                      <td className="py-2 px-4 tabular-nums">{formatCurrency(row.taxTotal)}</td>
                      <td className="py-2 px-4 tabular-nums">{formatCurrency(row.returnsTotal)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}
    </div>
  );
}
