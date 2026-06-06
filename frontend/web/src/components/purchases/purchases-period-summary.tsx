"use client";

import { useState } from "react";
import Link from "next/link";
import { BarChart3, ChevronDown, Receipt, ShoppingBag, TrendingUp } from "lucide-react";
import { ContentCard, KpiCard, StatsGrid, LoadingState } from "@/components/shared";
import { Button } from "@/components/ui/button";
import { PurchasesTrendChart } from "@/components/purchases/purchases-trend-chart";
import { formatCurrency } from "@/lib/utils";
import { cn } from "@/lib/utils";

export type PurchaseReportData = {
  totalInvoices: number;
  totalPurchases: number;
  totalTax: number;
  totalPaid: number;
  rows: { date: string; invoiceCount: number; totalPurchases: number; taxTotal: number; paidTotal: number }[];
  topSuppliers: { supplierId: number; supplierName: string; totalPurchases: number }[];
};

type Props = {
  report: PurchaseReportData | undefined;
  isLoading: boolean;
  dateFrom: string;
  dateTo: string;
  onDayClick?: (date: string) => void;
};

export function PurchasesPeriodSummary({ report, isLoading, dateFrom, dateTo, onDayClick }: Props) {
  const [chartOpen, setChartOpen] = useState(true);
  const [tableOpen, setTableOpen] = useState(false);

  if (isLoading) {
    return <LoadingState label="جارٍ تحميل ملخص الفترة..." className="py-8" />;
  }
  if (!report) return null;

  const chartData = report.rows.map((r) => ({
    date: r.date,
    purchases: r.totalPurchases,
    paid: r.paidTotal,
    invoiceCount: r.invoiceCount,
  }));

  return (
    <div className="space-y-3">
      <p className="text-sm text-muted-foreground">
        ملخص الفترة {dateFrom} — {dateTo} · {report.totalInvoices} فاتورة
      </p>

      <StatsGrid columns={4}>
        <KpiCard title="إجمالي المشتريات" value={formatCurrency(report.totalPurchases)} icon={ShoppingBag} accent="blue" />
        <KpiCard title="الضريبة" value={formatCurrency(report.totalTax)} icon={Receipt} accent="violet" />
        <KpiCard title="المدفوع" value={formatCurrency(report.totalPaid)} icon={BarChart3} accent="emerald" />
        <KpiCard
          title="متوسط/فاتورة"
          value={formatCurrency(report.totalInvoices > 0 ? report.totalPurchases / report.totalInvoices : 0)}
          icon={TrendingUp}
          accent="slate"
        />
      </StatsGrid>

      {report.rows.length > 0 && (
        <ContentCard
          title="اتجاه المشتريات"
          description="مقارنة إجمالي الشراء مع المدفوع يومياً"
          toolbar={
            <Button type="button" variant="ghost" size="sm" onClick={() => setChartOpen((v) => !v)}>
              {chartOpen ? "إخفاء" : "عرض"}
              <ChevronDown className={cn("h-4 w-4 mr-1 transition-transform", chartOpen && "rotate-180")} />
            </Button>
          }
          contentClassName={chartOpen ? undefined : "hidden"}
        >
          <PurchasesTrendChart data={chartData} onDayClick={onDayClick} />
        </ContentCard>
      )}

      {report.topSuppliers.length > 0 && (
        <ContentCard title="أكثر الموردين شراءً" className="p-4">
          <ul className="divide-y">
            {report.topSuppliers.slice(0, 5).map((s) => (
              <li key={s.supplierId} className="flex justify-between py-2 text-sm">
                <Link href={`/purchases/suppliers/${s.supplierId}`} className="text-primary hover:underline">
                  {s.supplierName}
                </Link>
                <span className="font-medium">{formatCurrency(s.totalPurchases)}</span>
              </li>
            ))}
          </ul>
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
                    <th className="text-right py-2 px-4">إجمالي</th>
                    <th className="text-right py-2 px-4">ضريبة</th>
                    <th className="text-right py-2 px-4">مدفوع</th>
                  </tr>
                </thead>
                <tbody>
                  {report.rows.map((row) => (
                    <tr
                      key={row.date}
                      className={cn("border-b last:border-0", onDayClick && "cursor-pointer hover:bg-muted/40")}
                      onClick={() => onDayClick?.(row.date)}
                    >
                      <td className="py-2 px-4">{row.date}</td>
                      <td className="py-2 px-4">{row.invoiceCount}</td>
                      <td className="py-2 px-4 tabular-nums">{formatCurrency(row.totalPurchases)}</td>
                      <td className="py-2 px-4 tabular-nums">{formatCurrency(row.taxTotal)}</td>
                      <td className="py-2 px-4 tabular-nums">{formatCurrency(row.paidTotal)}</td>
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
