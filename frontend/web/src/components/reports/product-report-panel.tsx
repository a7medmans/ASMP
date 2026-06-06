"use client";

import { AlertCircle, BarChart3, Box, Package, ShoppingCart, TrendingUp, Wallet, Warehouse } from "lucide-react";
import { useQueryClient } from "@tanstack/react-query";
import {
  EmptyState,
  KpiCard,
  type ColumnDef,
} from "@/components/shared";
import { Button } from "@/components/ui/button";
import { ReportBarChart, ReportLineChart, ReportPieChart } from "@/components/reports/report-chart";
import { ReportKpiStrip } from "@/components/reports/report-kpi-strip";
import { ReportPanel } from "@/components/reports/report-panel";
import { ReportDataTable } from "@/components/reports/report-data-table";
import { ApiError } from "@/lib/api/client";
import type { ProductListItem } from "@/lib/api/inventory";
import type {
  ProductMovementDetail,
  ProductPurchaseLineDetail,
  ProductReport,
  ProductSalesLineDetail,
  ProductTrendPoint,
  PurchaseTrendPoint,
} from "@/lib/api/reports";
import { formatCurrency } from "@/lib/utils";
import { groupByLabel, type ReportGroupBy } from "@/lib/reports/report-filters";
import { buildProductExportUrl, downloadReportWithAuth } from "@/lib/reports/report-export";
import type { ReportFilters } from "@/lib/api/reports";
import { queryKeys } from "@/lib/query/keys";
import { productDisplayName } from "@/lib/inventory/product-display";
import { inventoryMovementSummaryLabel } from "@/lib/inventory/inventory-analytics-display";

type Props = {
  selectedProduct: ProductListItem | null;
  report?: ProductReport;
  loading: boolean;
  isError: boolean;
  error: unknown;
  branchLabel: string;
  periodFrom: string;
  periodTo: string;
  groupBy: ReportGroupBy;
  apiParams: ReportFilters & { groupBy: ReportGroupBy };
  onClearProduct: () => void;
  onPickFromSales: () => void;
};

const trendCols: ColumnDef<ProductTrendPoint>[] = [
  { id: "date", header: "التاريخ", cell: (r) => r.date },
  { id: "rev", header: "الإيراد", cell: (r) => formatCurrency(r.revenue) },
  { id: "qty", header: "الكمية", cell: (r) => r.quantity.toLocaleString("ar-SA") },
  { id: "ret", header: "مرتجعات", cell: (r) => formatCurrency(r.returns) },
  { id: "inv", header: "فواتير", cell: (r) => r.invoiceCount },
];

const purchaseTrendCols: ColumnDef<PurchaseTrendPoint>[] = [
  { id: "date", header: "التاريخ", cell: (r) => r.date },
  { id: "net", header: "صافي المشتريات", cell: (r) => formatCurrency(r.netPurchases) },
  { id: "ret", header: "مرتجعات", cell: (r) => formatCurrency(r.returns) },
  { id: "cnt", header: "فواتير", cell: (r) => r.invoiceCount },
];

const salesLineCols: ColumnDef<ProductSalesLineDetail>[] = [
  { id: "date", header: "التاريخ", cell: (r) => r.invoiceDate },
  { id: "inv", header: "الفاتورة", cell: (r) => r.invoiceNumber },
  { id: "cust", header: "العميل", cell: (r) => r.customerName ?? "—" },
  { id: "ch", header: "القناة", cell: (r) => r.channelLabel },
  { id: "qty", header: "الكمية", cell: (r) => r.quantity.toLocaleString("ar-SA") },
  { id: "total", header: "الإجمالي", cell: (r) => formatCurrency(r.lineTotal) },
];

const purchaseLineCols: ColumnDef<ProductPurchaseLineDetail>[] = [
  { id: "date", header: "التاريخ", cell: (r) => r.invoiceDate },
  { id: "inv", header: "الفاتورة", cell: (r) => r.invoiceNumber },
  { id: "sup", header: "المورد", cell: (r) => r.supplierName },
  { id: "qty", header: "الكمية", cell: (r) => r.quantity.toLocaleString("ar-SA") },
  { id: "total", header: "الإجمالي", cell: (r) => formatCurrency(r.lineTotal) },
];

const movementCols: ColumnDef<ProductMovementDetail>[] = [
  { id: "date", header: "التاريخ", cell: (r) => r.date },
  { id: "time", header: "الوقت", cell: (r) => r.time },
  { id: "type", header: "نوع الحركة", cell: (r) => r.transactionTypeLabel },
  { id: "ref", header: "المرجع", cell: (r) => r.referenceLabel },
  { id: "in", header: "وارد", cell: (r) => r.inbound.toLocaleString("ar-SA") },
  { id: "out", header: "صادر", cell: (r) => r.outbound.toLocaleString("ar-SA") },
  { id: "bal", header: "الرصيد بعد", cell: (r) => r.quantityAfter.toLocaleString("ar-SA") },
];

function movementRowKey(row: ProductMovementDetail, index: number): string {
  const id = row.ledgerEntryId;
  if (id != null && id > 0) return `ledger-${id}`;
  return `mv-${index}-${row.date}-${row.time}-${row.transactionTypeId}-${row.inbound}-${row.outbound}-${row.quantityAfter}-${row.totalCost}`;
}

function reportHasData(r: ProductReport): boolean {
  return (
    r.summary.invoiceCount > 0 ||
    r.purchaseSummary.invoiceCount > 0 ||
    r.movementDetails.length > 0 ||
    r.stock.quantityOnHand > 0
  );
}

export function ProductReportPanel({
  selectedProduct,
  report,
  loading,
  isError,
  error,
  branchLabel,
  periodFrom,
  periodTo,
  groupBy,
  apiParams,
  onClearProduct,
  onPickFromSales,
}: Props) {
  const queryClient = useQueryClient();
  const isEmpty = report != null && !reportHasData(report);
  const isNotFound = error instanceof ApiError && error.status === 404;
  const isApiMissing = isNotFound && isError;

  const retry = () => {
    if (!selectedProduct) return;
    void queryClient.invalidateQueries({
      queryKey: queryKeys.reports.product(selectedProduct.id, {
        from: apiParams.from,
        to: apiParams.to,
        branchId: apiParams.branchId,
        groupBy: apiParams.groupBy,
      }),
    });
  };

  const exportXlsx = () => {
    if (!selectedProduct || !report) return;
    void downloadReportWithAuth(
      buildProductExportUrl(selectedProduct.id, apiParams, "xlsx"),
      `product-${report.sku}-${periodFrom}.xlsx`,
    );
  };

  const exportPrint = () => {
    if (!selectedProduct || !report) return;
    void downloadReportWithAuth(
      buildProductExportUrl(selectedProduct.id, apiParams, "pdf"),
      `product-${report.sku}-${periodFrom}.html`,
    );
  };

  if (!selectedProduct) {
    return (
      <EmptyState
        title="اختر منتجاً لبدء التقرير"
        description="ابحث في شريط الفلاتر أعلاه، أو اختر منتجاً من «أفضل المنتجات» في تبويب المبيعات"
        icon={Box}
        action={{ label: "الانتقال إلى المبيعات", onClick: onPickFromSales }}
      />
    );
  }

  if (loading && !report && !isError) {
    return (
      <div className="space-y-4" aria-busy="true">
        <div className="rounded-lg border p-4 animate-pulse h-16 bg-muted/40" />
        <ReportKpiStrip columns={4}>
          {[1, 2, 3, 4].map((i) => (
            <div key={i} className="h-24 rounded-xl bg-muted/40 animate-pulse" />
          ))}
        </ReportKpiStrip>
        <p className="text-sm text-muted-foreground text-center">
          جارٍ تحميل تقرير {productDisplayName(selectedProduct)}...
        </p>
      </div>
    );
  }

  if (isError) {
    return (
      <div className="space-y-3">
        <EmptyState
          title="تعذّر تحميل التقرير"
          description={
            isApiMissing
              ? "واجهة تقرير المنتج غير متوفرة على الخادم. أوقف عملية الخادم ثم شغّلها من جديد (بعد آخر تحديث للكود)."
              : error instanceof Error
                ? error.message
                : "تحقق من الاتصال والصلاحيات"
          }
          icon={AlertCircle}
          action={{ label: "إعادة المحاولة", onClick: retry }}
        />
        <div className="flex justify-center">
          <Button type="button" variant="outline" size="sm" onClick={onClearProduct}>
            اختيار منتج آخر
          </Button>
        </div>
      </div>
    );
  }

  if (isEmpty) {
    return (
      <EmptyState
        title="لا بيانات لهذا المنتج"
        description={`${productDisplayName(selectedProduct)} (${selectedProduct.sku}) · ${branchLabel} · ${periodFrom} → ${periodTo}. جرّب توسيع التواريخ أو تغيير الفرع.`}
        icon={Package}
        action={{ label: "تغيير المنتج", onClick: onClearProduct }}
      />
    );
  }

  if (!report) return null;

  const movementPreview = report.movementDetails.slice(0, 100);

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 rounded-lg border bg-card p-4">
        <div>
          <h3 className="font-semibold">{productDisplayName(report)}</h3>
          <p className="text-sm text-muted-foreground mt-0.5">
            رمز الصنف: {report.sku}
            {report.categoryName ? ` · ${report.categoryName}` : ""}
            {report.barcode ? ` · باركود: ${report.barcode}` : ""}
          </p>
          <p className="text-xs text-muted-foreground mt-1">
            {report.branchName ?? branchLabel} · {periodFrom} → {periodTo} · تجميع {groupByLabel(groupBy)}
            {!report.isActive ? " · غير نشط" : ""}
            {!report.isStockTracked ? " · غير متتبع مخزوناً" : ""}
          </p>
        </div>
        <div className="flex flex-wrap gap-2">
          <Button type="button" variant="default" size="sm" onClick={exportXlsx}>
            تصدير إكسل
          </Button>
          <Button type="button" variant="outline" size="sm" onClick={exportPrint}>
            تصدير للطباعة
          </Button>
          <Button type="button" variant="ghost" size="sm" onClick={onClearProduct}>
            تغيير المنتج
          </Button>
        </div>
      </div>

      <ReportKpiStrip columns={4}>
        <KpiCard title="صافي المبيعات" value={formatCurrency(report.summary.netRevenue)} icon={TrendingUp} accent="emerald" />
        <KpiCard title="صافي المشتريات" value={formatCurrency(report.purchaseSummary.netSpend)} icon={ShoppingCart} accent="amber" />
        <KpiCard title="قيمة المخزون" value={formatCurrency(report.stock.stockValue)} icon={Warehouse} accent="blue" />
        <KpiCard title="الكمية الحالية" value={report.stock.quantityOnHand.toLocaleString("ar-SA")} icon={Package} accent="violet" />
      </ReportKpiStrip>

      <ReportKpiStrip columns={4}>
        <KpiCard title="ربح إجمالي" value={formatCurrency(report.summary.grossProfit)} icon={BarChart3} accent="violet" />
        <KpiCard title="مرتجعات مبيعات" value={formatCurrency(report.summary.returnsAmount)} icon={BarChart3} accent="amber" />
        <KpiCard title="قيود الحركة" value={report.movementDetails.length} icon={Warehouse} accent="blue" />
        <KpiCard title="حالة المخزون" value={report.stock.statusLabel} icon={Package} accent="emerald" />
      </ReportKpiStrip>

      <div className="grid lg:grid-cols-2 gap-4">
        <ReportPanel title={`اتجاه المبيعات (${groupByLabel(groupBy)})`}>
          {report.trend.length > 0 ? (
            <ReportLineChart
              data={report.trend.map((t) => ({
                date: t.date,
                value: t.revenue,
                value2: t.returns,
              }))}
              label1="إيراد"
              label2="مرتجعات"
            />
          ) : (
            <EmptyState title="لا مبيعات في الفترة" icon={TrendingUp} />
          )}
        </ReportPanel>
        <ReportPanel title={`اتجاه المشتريات (${groupByLabel(groupBy)})`}>
          {report.purchaseTrend.length > 0 ? (
            <ReportLineChart
              data={report.purchaseTrend.map((t) => ({
                date: t.date,
                value: t.netPurchases,
                value2: t.returns,
              }))}
              label1="إنفاق"
              label2="مرتجعات"
            />
          ) : (
            <EmptyState title="لا مشتريات في الفترة" icon={ShoppingCart} />
          )}
        </ReportPanel>
      </div>

      <div className="grid lg:grid-cols-2 gap-4">
        <ReportPanel title="حركة المخزون حسب النوع">
          {report.movementSummary.length > 0 ? (
            <ReportBarChart
              data={report.movementSummary.map((m) => ({
                label: inventoryMovementSummaryLabel(String(m.transactionTypeId), m.transactionTypeLabel),
                value: Math.abs(m.quantityDelta),
              }))}
              valueLabel="الكمية"
            />
          ) : (
            <EmptyState title="لا حركة مخزون في الفترة" icon={Warehouse} />
          )}
        </ReportPanel>
        <ReportPanel title="مجموعات الدفع (حصة المنتج)">
          {report.paymentGroups.length > 0 ? (
            <ReportPieChart
              data={report.paymentGroups.map((p) => ({
                name: p.nameAr || p.name,
                value: p.amount,
              }))}
            />
          ) : (
            <EmptyState title="لا بيانات دفع" icon={Wallet} />
          )}
        </ReportPanel>
      </div>

      <ReportPanel title="حسب قناة البيع">
        <ReportBarChart
          data={[
            { label: "نقطة البيع", value: report.channels.posRevenue },
            { label: "أمر صيانة", value: report.channels.serviceOrderRevenue },
            { label: "قياسي", value: report.channels.standardRevenue },
          ].filter((x) => x.value > 0)}
          valueLabel="الإيراد"
        />
      </ReportPanel>

      {report.topCustomers.length > 0 && (
        <ReportPanel title="أعلى العملاء">
          <ReportBarChart
            data={report.topCustomers.map((c) => ({
              label: c.customerName.slice(0, 18),
              value: c.revenue,
            }))}
            valueLabel="الإيراد"
          />
        </ReportPanel>
      )}

      {report.topSuppliers.length > 0 && (
        <ReportPanel title="أعلى الموردين">
          <ReportBarChart
            data={report.topSuppliers.map((s) => ({
              label: s.supplierName.slice(0, 18),
              value: s.spend,
            }))}
            valueLabel="الإنفاق"
          />
        </ReportPanel>
      )}

      {report.salesLines.length > 0 && (
        <ReportDataTable
          title="تفاصيل المبيعات"
          description={`${report.salesLines.length} سطر — التفاصيل الكاملة في ملف الإكسل`}
          columns={salesLineCols}
          rows={report.salesLines.slice(0, 100)}
          getRowId={(r, i) => `${r.invoiceNumber}-${r.lineNumber}-${r.invoiceDate}-${i}`}
          csvFilename={`product-sales-${report.sku}-${periodFrom}.csv`}
          csvColumns={[
            { header: "التاريخ", cell: (r) => r.invoiceDate },
            { header: "الفاتورة", cell: (r) => r.invoiceNumber },
            { header: "العميل", cell: (r) => r.customerName ?? "" },
            { header: "الكمية", cell: (r) => r.quantity },
            { header: "الإجمالي", cell: (r) => r.lineTotal },
          ]}
        />
      )}

      {report.purchaseLines.length > 0 && (
        <ReportDataTable
          title="تفاصيل المشتريات"
          description={`${report.purchaseLines.length} سطر`}
          columns={purchaseLineCols}
          rows={report.purchaseLines.slice(0, 100)}
          getRowId={(r, i) => `${r.invoiceNumber}-${r.lineNumber}-${r.invoiceDate}-${i}`}
          csvFilename={`product-purchases-${report.sku}-${periodFrom}.csv`}
          csvColumns={[
            { header: "التاريخ", cell: (r) => r.invoiceDate },
            { header: "الفاتورة", cell: (r) => r.invoiceNumber },
            { header: "المورد", cell: (r) => r.supplierName },
            { header: "الكمية", cell: (r) => r.quantity },
            { header: "الإجمالي", cell: (r) => r.lineTotal },
          ]}
        />
      )}

      {movementPreview.length > 0 && (
        <ReportDataTable
          title="حركة الصنف"
          description={
            report.movementDetails.length > 100
              ? `عرض أول 100 من ${report.movementDetails.length} قيد — الباقي في الإكسل`
              : `${report.movementDetails.length} قيد`
          }
          columns={movementCols}
          rows={movementPreview}
          getRowId={(r, i) => movementRowKey(r, i ?? 0)}
          csvFilename={`product-movement-${report.sku}-${periodFrom}.csv`}
          csvColumns={[
            { header: "التاريخ", cell: (r) => r.date },
            { header: "النوع", cell: (r) => r.transactionTypeLabel },
            { header: "وارد", cell: (r) => r.inbound },
            { header: "صادر", cell: (r) => r.outbound },
            { header: "الرصيد", cell: (r) => r.quantityAfter },
          ]}
        />
      )}

      {report.trend.length > 0 && (
        <ReportDataTable
          title="جدول اتجاه المبيعات"
          columns={trendCols}
          rows={report.trend}
          getRowId={(r, i) => `${r.date}-${i}`}
          csvFilename={`product-trend-${report.sku}-${periodFrom}.csv`}
          csvColumns={[
            { header: "التاريخ", cell: (r) => r.date },
            { header: "الإيراد", cell: (r) => r.revenue },
            { header: "الكمية", cell: (r) => r.quantity },
          ]}
        />
      )}

      {report.purchaseTrend.length > 0 && (
        <ReportDataTable
          title="جدول اتجاه المشتريات"
          columns={purchaseTrendCols}
          rows={report.purchaseTrend}
          getRowId={(r, i) => `${r.date}-${i}`}
          csvFilename={`product-purchase-trend-${report.sku}-${periodFrom}.csv`}
          csvColumns={[
            { header: "التاريخ", cell: (r) => r.date },
            { header: "صافي", cell: (r) => r.netPurchases },
          ]}
        />
      )}
    </div>
  );
}
