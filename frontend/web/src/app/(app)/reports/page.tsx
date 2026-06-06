"use client";

import { useCallback, useEffect, useMemo, useState } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import {
  BarChart3,
  TrendingUp,
  Package,
  Wallet,
  Users,
  Building2,
  Box,
  ShoppingCart,
  AlertTriangle,
  Warehouse,
} from "lucide-react";
import {
  PageShell,
  KpiCard,
  EmptyState,
  type ColumnDef,
} from "@/components/shared";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import {
  reportsApi,
  type SalesTrendPoint,
  type PurchaseTrendPoint,
  type TechnicianRow,
  type BranchComparison,
  type CategorySalesBreakdown,
  type CategoryPurchaseBreakdown,
  type InventoryStockRow,
  type InventoryMovementTrendPoint,
  type InventoryMovementSummary,
  type CategoryInventoryValuation,
} from "@/lib/api/reports";
import { productsApi, type ProductListItem } from "@/lib/api/inventory";
import { categoryDisplayName } from "@/lib/inventory/category-display";
import { productDisplayName } from "@/lib/inventory/product-display";
import { queryKeys } from "@/lib/query/keys";
import { formatCurrency } from "@/lib/utils";
import { ReportBarChart, ReportLineChart, ReportPieChart } from "@/components/reports/report-chart";
import { ReportFiltersBar } from "@/components/reports/report-filters-bar";
import { ReportsMonthHeaderKpis } from "@/components/reports/reports-month-header-kpis";
import { ProductReportPanel } from "@/components/reports/product-report-panel";
import { ReportKpiStrip } from "@/components/reports/report-kpi-strip";
import { ReportPanel } from "@/components/reports/report-panel";
import { ReportDataTable } from "@/components/reports/report-data-table";
import {
  createDefaultReportFilters,
  toReportApiParams,
  groupByLabel,
  applyReportFilterPatch,
  type ReportFiltersState,
} from "@/lib/reports/report-filters";
import {
  buildFinancialExportUrl,
  buildPurchasesExportUrl,
  buildInventoryExportUrl,
  buildSalesExportUrl,
  downloadReportWithAuth,
} from "@/lib/reports/report-export";
import { inventoryMovementSummaryLabel } from "@/lib/inventory/inventory-analytics-display";
import { ProductLookup } from "@/components/purchases/product-lookup";
import { SupplierLookup } from "@/components/purchases/supplier-lookup";
import { supplierDisplayName } from "@/lib/purchases/supplier-display-name";
import { UNCATEGORIZED_LABEL } from "@/lib/reports/product-categories";
import {
  reportTabFromSearchParams,
  reportTabLabels,
  type ReportTab,
} from "@/lib/reports/report-tabs";
import { useAuthStore } from "@/store/auth-store";
import { usePermissions } from "@/hooks/use-permissions";

export default function ReportsPage() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const user = useAuthStore((s) => s.user);
  const [tab, setTab] = useState<ReportTab>("sales");
  const [filters, setFilters] = useState<ReportFiltersState>(() =>
    createDefaultReportFilters(user?.branchId, { isGlobalAdmin: user?.isGlobalAdmin }),
  );
  const [selectedProduct, setSelectedProduct] = useState<ProductListItem | null>(null);
  const [productSearch, setProductSearch] = useState("");
  const [supplierSearch, setSupplierSearch] = useState("");
  const [supplierLabel, setSupplierLabel] = useState<string | null>(null);

  useEffect(() => {
    setTab(reportTabFromSearchParams(searchParams));
  }, [searchParams]);

  useEffect(() => {
    const productIdParam = searchParams.get("productId");
    if (!productIdParam) return;
    const id = Number(productIdParam);
    if (!Number.isFinite(id) || id <= 0) return;
    productsApi
      .get(id)
      .then((p) => {
        setSelectedProduct({
          id: p.id,
          publicId: p.publicId,
          sku: p.sku,
          name: p.name,
          nameAr: p.nameAr,
          barcode: p.barcode,
          categoryId: p.categoryId,
          categoryName: p.categoryName,
          brand: p.brand,
          productType: p.productType,
          sellPrice: p.sellPrice,
          minStockLevel: p.minStockLevel,
          isActive: p.isActive,
          isStockTracked: p.isStockTracked,
          isBelowMin: false,
        });
        setTab("product");
      })
      .catch(() => {
        setSelectedProduct(null);
      });
  }, [searchParams]);

  const navigateTab = useCallback(
    (value: ReportTab) => {
      setTab(value);
      const q = new URLSearchParams(searchParams.toString());
      q.set("tab", value);
      router.replace(`/reports?${q.toString()}`, { scroll: false });
    },
    [router, searchParams],
  );

  const patchFilters = (patch: Partial<ReportFiltersState>) =>
    setFilters((prev) => applyReportFilterPatch(prev, patch));

  const apiParams = useMemo(() => toReportApiParams(filters), [filters]);
  const categoryParams = useMemo(
    () => ({
      categoryId: apiParams.categoryId,
      onlyUncategorized: apiParams.onlyUncategorized,
    }),
    [apiParams],
  );

  const canFetch = useAuthStore((s) => s.isAuthenticated());

  const { data: categoryCoverage } = useQuery({
    queryKey: queryKeys.reports.productCategoryCoverage,
    queryFn: () => reportsApi.productCategoryCoverage(),
    enabled: canFetch,
  });

  const { data: productCategories = [] } = useQuery({
    queryKey: queryKeys.inventory.categories,
    queryFn: () => productsApi.categories(),
    enabled: canFetch,
  });

  const activeCategoryLabel = useMemo(() => {
    if (categoryParams.onlyUncategorized) return UNCATEGORIZED_LABEL;
    if (!categoryParams.categoryId) return null;
    const cat = productCategories.find((c) => c.id === categoryParams.categoryId);
    if (cat) return categoryDisplayName(cat);
    return `فئة #${categoryParams.categoryId}`;
  }, [categoryParams, productCategories]);

  const {
    data: sales,
    isLoading: salesLoading,
    isError: salesError,
  } = useQuery({
    queryKey: queryKeys.reports.sales(apiParams),
    queryFn: () => reportsApi.sales(apiParams),
    enabled: canFetch && tab === "sales",
  });

  const {
    data: purchases,
    isLoading: purchasesLoading,
    isError: purchasesError,
  } = useQuery({
    queryKey: queryKeys.reports.purchases(apiParams),
    queryFn: () => reportsApi.purchases(apiParams),
    enabled: canFetch && tab === "purchases",
  });

  /** منتج واحد لكل productId — يمنع مفاتيح React مكررة عند اختلاف وصف السطر */
  const topProductsUnique = useMemo(() => {
    const byId = new Map<number, NonNullable<typeof sales>["topProducts"][number]>();
    for (const row of sales?.topProducts ?? []) {
      if (row.productId == null) continue;
      const prev = byId.get(row.productId);
      if (!prev || row.revenue > prev.revenue) byId.set(row.productId, row);
    }
    return [...byId.values()].sort((a, b) => b.revenue - a.revenue);
  }, [sales?.topProducts]);

  const topPurchaseProductsUnique = useMemo(() => {
    const byId = new Map<number, NonNullable<typeof purchases>["topProducts"][number]>();
    for (const row of purchases?.topProducts ?? []) {
      if (row.productId == null) continue;
      const prev = byId.get(row.productId);
      if (!prev || row.spend > prev.spend) byId.set(row.productId, row);
    }
    return [...byId.values()].sort((a, b) => b.spend - a.spend);
  }, [purchases?.topProducts]);

  const {
    data: inventory,
    isLoading: inventoryLoading,
    isError: inventoryError,
  } = useQuery({
    queryKey: queryKeys.reports.inventory(apiParams),
    queryFn: () => reportsApi.inventory(apiParams),
    enabled: tab === "inventory" && canFetch,
  });

  const { data: financial, isError: financialError } = useQuery({
    queryKey: queryKeys.reports.financial(apiParams),
    queryFn: () => reportsApi.financial(apiParams),
    enabled: tab === "financial" && canFetch,
  });

  const { data: technicians, isError: techniciansError } = useQuery({
    queryKey: queryKeys.reports.technicians(apiParams),
    queryFn: () => reportsApi.technicians(apiParams),
    enabled: tab === "technicians" && canFetch,
  });

  const { data: branches, isError: branchesError } = useQuery({
    queryKey: queryKeys.reports.branches({ from: apiParams.from, to: apiParams.to }),
    queryFn: () => reportsApi.branches({ from: apiParams.from, to: apiParams.to }),
    enabled: tab === "branches" && canFetch,
  });

  const productReportParams = useMemo(
    () => ({
      from: apiParams.from,
      to: apiParams.to,
      branchId: apiParams.branchId,
      groupBy: apiParams.groupBy,
    }),
    [apiParams],
  );

  const {
    data: productReport,
    isFetching: productReportLoading,
    isError: productReportError,
    error: productReportErrorDetail,
  } = useQuery({
    queryKey: queryKeys.reports.product(selectedProduct?.id ?? 0, productReportParams),
    queryFn: () => reportsApi.product(selectedProduct!.id, productReportParams),
    enabled: tab === "product" && canFetch && selectedProduct != null,
  });

  const selectedBranchLabel = useMemo(() => {
    if (!filters.branchId) return user?.isGlobalAdmin ? "كل الفروع" : "الفرع الافتراضي";
    const b = user?.branches?.find((x) => String(x.id) === filters.branchId);
    return b?.name ?? `فرع #${filters.branchId}`;
  }, [filters.branchId, user]);

  const activeSupplierLabel = useMemo(() => {
    if (!filters.supplierId) return null;
    return supplierLabel ?? `مورد #${filters.supplierId}`;
  }, [filters.supplierId, supplierLabel]);

  const salesExports = [
    {
      label: "تصدير إكسل — مبيعات",
      format: "xlsx" as const,
      onExport: () =>
        downloadReportWithAuth(
          buildSalesExportUrl(apiParams, "xlsx"),
          `sales-${apiParams.from}.xlsx`,
        ),
    },
    {
      label: "تصدير للطباعة — مبيعات",
      format: "pdf" as const,
      onExport: () =>
        downloadReportWithAuth(
          buildSalesExportUrl(apiParams, "pdf"),
          `sales-${apiParams.from}.html`,
        ),
    },
  ];

  const inventoryExports = [
    {
      label: "تصدير إكسل — مخزون",
      format: "xlsx" as const,
      onExport: () =>
        downloadReportWithAuth(
          buildInventoryExportUrl(apiParams, "xlsx"),
          `inventory-${apiParams.from}.xlsx`,
        ),
    },
    {
      label: "تصدير للطباعة — مخزون",
      format: "pdf" as const,
      onExport: () =>
        downloadReportWithAuth(
          buildInventoryExportUrl(apiParams, "pdf"),
          `inventory-${apiParams.from}.html`,
        ),
    },
  ];

  const purchasesExports = [
    {
      label: "تصدير إكسل — مشتريات",
      format: "xlsx" as const,
      onExport: () =>
        downloadReportWithAuth(
          buildPurchasesExportUrl(apiParams, "xlsx"),
          `purchases-${apiParams.from}.xlsx`,
        ),
    },
    {
      label: "تصدير للطباعة — مشتريات",
      format: "pdf" as const,
      onExport: () =>
        downloadReportWithAuth(
          buildPurchasesExportUrl(apiParams, "pdf"),
          `purchases-${apiParams.from}.html`,
        ),
    },
  ];

  const financialExports = [
    {
      label: "تصدير إكسل — مالية",
      format: "xlsx" as const,
      onExport: () =>
        downloadReportWithAuth(
          buildFinancialExportUrl(apiParams, "xlsx"),
          `financial-${apiParams.from}.xlsx`,
        ),
    },
    {
      label: "تصدير للطباعة — مالية",
      format: "pdf" as const,
      onExport: () =>
        downloadReportWithAuth(
          buildFinancialExportUrl(apiParams, "pdf"),
          `financial-${apiParams.from}.html`,
        ),
    },
  ];

  const trendCols: ColumnDef<SalesTrendPoint>[] = [
    { id: "date", header: "التاريخ", cell: (r) => r.date },
    { id: "net", header: "صافي المبيعات", cell: (r) => formatCurrency(r.netSales) },
    { id: "ret", header: "مرتجعات", cell: (r) => formatCurrency(r.returns) },
    { id: "cnt", header: "فواتير", cell: (r) => r.invoiceCount },
    { id: "pos", header: "نقطة بيع", cell: (r) => r.posCount },
  ];

  const purchaseTrendCols: ColumnDef<PurchaseTrendPoint>[] = [
    { id: "date", header: "التاريخ", cell: (r) => r.date },
    { id: "net", header: "صافي المشتريات", cell: (r) => formatCurrency(r.netPurchases) },
    { id: "ret", header: "مرتجعات", cell: (r) => formatCurrency(r.returns) },
    { id: "cnt", header: "فواتير", cell: (r) => r.invoiceCount },
  ];

  const inventoryStockCols: ColumnDef<InventoryStockRow>[] = [
    { id: "sku", header: "رمز الصنف", cell: (r) => r.sku },
    { id: "name", header: "الصنف", cell: (r) => r.productName },
    { id: "cat", header: "الفئة", cell: (r) => r.categoryName ?? "غير مصنف" },
    { id: "qty", header: "الكمية", cell: (r) => r.quantityOnHand.toLocaleString("ar-SA") },
    { id: "cost", header: "متوسط التكلفة", cell: (r) => formatCurrency(r.weightedAvgCost) },
    { id: "val", header: "قيمة المخزون", cell: (r) => formatCurrency(r.stockValue) },
    { id: "min", header: "الحد الأدنى", cell: (r) => r.minStockLevel.toLocaleString("ar-SA") },
    { id: "status", header: "الحالة", cell: (r) => r.statusLabel },
  ];

  const inventoryTrendCols: ColumnDef<InventoryMovementTrendPoint>[] = [
    { id: "date", header: "التاريخ", cell: (r) => r.date },
    { id: "net", header: "صافي الكمية", cell: (r) => r.netQuantity.toLocaleString("ar-SA") },
    { id: "in", header: "وارد", cell: (r) => r.inbound.toLocaleString("ar-SA") },
    { id: "out", header: "صادر", cell: (r) => r.outbound.toLocaleString("ar-SA") },
    { id: "cnt", header: "عدد القيود", cell: (r) => r.movementCount },
  ];

  const inventoryCategoryCols: ColumnDef<CategoryInventoryValuation>[] = [
    { id: "name", header: "الفئة", cell: (r) => r.categoryName },
    { id: "cnt", header: "عدد الأصناف", cell: (r) => r.productCount },
    { id: "qty", header: "الكمية", cell: (r) => r.totalQuantity.toLocaleString("ar-SA") },
    { id: "val", header: "قيمة المخزون", cell: (r) => formatCurrency(r.totalValue) },
  ];

  const purchaseCategoryCols: ColumnDef<CategoryPurchaseBreakdown>[] = [
    { id: "name", header: "الفئة", cell: (r) => r.categoryName },
    { id: "spend", header: "الإنفاق", cell: (r) => formatCurrency(r.spend) },
    { id: "qty", header: "الكمية", cell: (r) => r.quantity.toLocaleString("ar-SA") },
    { id: "lines", header: "أسطر", cell: (r) => r.lineCount },
  ];

  const categoryCols: ColumnDef<CategorySalesBreakdown>[] = [
    { id: "name", header: "الفئة", cell: (r) => r.categoryName },
    { id: "rev", header: "الإيراد", cell: (r) => formatCurrency(r.revenue) },
    { id: "qty", header: "الكمية", cell: (r) => r.quantity.toLocaleString("ar-SA") },
    { id: "lines", header: "أسطر", cell: (r) => r.lineCount },
  ];

  const techCols: ColumnDef<TechnicianRow>[] = [
    { id: "rank", header: "#", cell: (r) => r.rank },
    { id: "name", header: "الاسم", cell: (r) => r.name },
    { id: "inv", header: "فواتير", cell: (r) => r.invoiceCount },
    { id: "total", header: "المبيعات", cell: (r) => formatCurrency(r.salesTotal) },
    { id: "avg", header: "متوسط الفاتورة", cell: (r) => formatCurrency(r.averageTicket) },
  ];

  const branchCols: ColumnDef<BranchComparison>[] = [
    { id: "name", header: "الفرع", cell: (r) => r.branchName },
    { id: "sales", header: "المبيعات", cell: (r) => formatCurrency(r.sales) },
    { id: "pur", header: "المشتريات", cell: (r) => formatCurrency(r.purchases) },
    { id: "inv", header: "قيمة المخزون", cell: (r) => formatCurrency(r.inventoryValue) },
    { id: "cnt", header: "فواتير", cell: (r) => r.invoiceCount },
  ];

  const filteredContentError =
    (tab === "sales" && salesError) ||
    (tab === "purchases" && purchasesError) ||
    (tab === "inventory" && inventoryError) ||
    (tab === "financial" && financialError) ||
    (tab === "technicians" && techniciansError) ||
    (tab === "branches" && branchesError) ||
    (tab === "product" && productReportError);

  const showEmptyFilteredHint =
    tab === "sales" &&
    !salesLoading &&
    !salesError &&
    sales != null &&
    sales.totalNet === 0;

  const showEmptyPurchasesHint =
    tab === "purchases" &&
    !purchasesLoading &&
    !purchasesError &&
    purchases != null &&
    purchases.totalNet === 0;

  const showEmptyInventoryHint =
    tab === "inventory" &&
    !inventoryLoading &&
    !inventoryError &&
    inventory != null &&
    inventory.productCount === 0;

  return (
    <PageShell title="التقارير والتحليلات">
      <ReportsMonthHeaderKpis />

      <Tabs value={tab} onValueChange={(v) => navigateTab(v as ReportTab)} className="mt-6">
        <TabsList className="flex-wrap h-auto w-full justify-start">
          <TabsTrigger value="sales">{reportTabLabels.sales}</TabsTrigger>
          <TabsTrigger value="purchases">{reportTabLabels.purchases}</TabsTrigger>
          <TabsTrigger value="product">{reportTabLabels.product}</TabsTrigger>
          <TabsTrigger value="inventory">{reportTabLabels.inventory}</TabsTrigger>
          <TabsTrigger value="financial">{reportTabLabels.financial}</TabsTrigger>
          <TabsTrigger value="technicians">{reportTabLabels.technicians}</TabsTrigger>
          <TabsTrigger value="branches">{reportTabLabels.branches}</TabsTrigger>
        </TabsList>

        <div className="mt-3">
          <ReportFiltersBar
            filters={filters}
            onChange={patchFilters}
            exports={
              tab === "sales"
                ? salesExports
                : tab === "purchases"
                  ? purchasesExports
                  : tab === "inventory"
                    ? inventoryExports
                    : tab === "financial"
                      ? financialExports
                      : []
            }
            showCategory={tab === "sales" || tab === "purchases" || tab === "inventory"}
            showGroupBy={
              tab === "sales" ||
              tab === "purchases" ||
              tab === "inventory" ||
              tab === "financial" ||
              tab === "product"
            }
            branchLabel={selectedBranchLabel}
            activeCategoryLabel={
              tab === "sales" || tab === "purchases" || tab === "inventory"
                ? activeCategoryLabel
                : null
            }
            activeSupplierLabel={tab === "purchases" ? activeSupplierLabel : null}
            isError={filteredContentError}
            showEmptyHint={showEmptyFilteredHint || showEmptyPurchasesHint || showEmptyInventoryHint}
            emptyHintText={
              tab === "purchases"
                ? "لا مشتريات للفترة والفرع المحدّدين في التصفية. جرّب توسيع التواريخ أو تغيير الفرع/المورد."
                : tab === "inventory"
                  ? "لا أصناف متتبعة للمخزون في الفرع المحدّد. تحقق من الفرع أو من إعدادات المنتجات."
                  : undefined
            }
            uncategorizedProducts={
              tab === "sales" || tab === "purchases" || tab === "inventory"
                ? categoryCoverage?.uncategorizedProducts
                : undefined
            }
            extra={
              tab === "purchases" ? (
                <div className="flex h-8 items-center gap-2 w-full">
                  <SupplierLookup
                    value={supplierSearch}
                    onChange={setSupplierSearch}
                    onSelect={(s) => {
                      const label = supplierDisplayName(s);
                      patchFilters({ supplierId: String(s.id) });
                      setSupplierLabel(label);
                      setSupplierSearch(label);
                    }}
                    className="flex-1 [&_input]:h-8 [&_input]:text-sm"
                    placeholder="ابحث عن مورد..."
                  />
                  {filters.supplierId ? (
                    <button
                      type="button"
                      className="text-xs text-primary hover:underline shrink-0"
                      onClick={() => {
                        patchFilters({ supplierId: "" });
                        setSupplierLabel(null);
                        setSupplierSearch("");
                      }}
                    >
                      إزالة
                    </button>
                  ) : null}
                </div>
              ) : tab === "product" ? (
                selectedProduct ? (
                  <div className="flex h-8 items-center gap-2 rounded-md border bg-background px-2 text-sm">
                    <span className="truncate flex-1 min-w-0">
                      {productDisplayName(selectedProduct)} ({selectedProduct.sku})
                    </span>
                    <button
                      type="button"
                      className="text-xs text-primary hover:underline shrink-0"
                      onClick={() => setSelectedProduct(null)}
                    >
                      تغيير
                    </button>
                  </div>
                ) : (
                  <ProductLookup
                    value={productSearch}
                    onChange={setProductSearch}
                    onSelect={setSelectedProduct}
                    className="[&_input]:h-8 [&_input]:text-sm"
                    placeholder="ابحث عن منتج..."
                  />
                )
              ) : undefined
            }
            extraLabel={tab === "purchases" ? "المورد" : "المنتج"}
          />
        </div>

        <TabsContent value="purchases" className="mt-4 space-y-4">
          {(categoryParams.categoryId || categoryParams.onlyUncategorized || filters.supplierId) && (
            <p className="text-sm text-muted-foreground">
              الفلتر نشط:{" "}
              {[
                filters.supplierId ? activeSupplierLabel : null,
                categoryParams.onlyUncategorized
                  ? UNCATEGORIZED_LABEL
                  : categoryParams.categoryId
                    ? purchases?.purchasesByCategory?.find(
                        (c) => c.categoryId === categoryParams.categoryId,
                      )?.categoryName ?? `فئة #${categoryParams.categoryId}`
                    : null,
              ]
                .filter(Boolean)
                .join(" · ")}
              {" — "}التجميع: {groupByLabel(filters.groupBy)}.
            </p>
          )}
          {purchasesLoading ? (
            <ReportKpiStrip columns={4}>
              <KpiCard title="صافي المشتريات" value="—" icon={ShoppingCart} accent="emerald" loading />
              <KpiCard title="المرتجعات" value="—" icon={BarChart3} accent="amber" loading />
              <KpiCard title="عدد الفواتير" value="—" icon={BarChart3} accent="blue" loading />
              <KpiCard title="التجميع" value={groupByLabel(filters.groupBy)} icon={BarChart3} accent="violet" />
            </ReportKpiStrip>
          ) : purchases ? (
            <ReportKpiStrip columns={4}>
              <KpiCard
                title="صافي المشتريات"
                value={formatCurrency(purchases.totalNet)}
                icon={ShoppingCart}
                accent="emerald"
              />
              <KpiCard title="المرتجعات" value={formatCurrency(purchases.totalReturns)} icon={BarChart3} accent="amber" />
              <KpiCard title="عدد الفواتير" value={purchases.totalInvoices} icon={BarChart3} accent="blue" />
              <KpiCard title="التجميع" value={groupByLabel(filters.groupBy)} icon={BarChart3} accent="violet" />
            </ReportKpiStrip>
          ) : null}
          <div className="grid lg:grid-cols-2 gap-4">
            <ReportPanel title={`اتجاه المشتريات (${groupByLabel(filters.groupBy)})`}>
              {purchases?.trend.length ? (
                <ReportLineChart
                  data={purchases.trend.map((t) => ({
                    date: t.date,
                    value: t.netPurchases,
                    value2: t.returns,
                  }))}
                  label1="صافي المشتريات"
                  label2="مرتجعات"
                />
              ) : (
                <EmptyState title="لا بيانات" icon={BarChart3} />
              )}
            </ReportPanel>
            <ReportPanel title="طرق الدفع للموردين">
              {purchases?.paymentMethods.length ? (
                <ReportPieChart
                  data={purchases.paymentMethods.map((p) => ({ name: p.methodName, value: p.amount }))}
                />
              ) : (
                <EmptyState title="لا بيانات" icon={BarChart3} />
              )}
            </ReportPanel>
          </div>
          <ReportPanel title="المشتريات حسب فئة المنتج">
            {purchases?.purchasesByCategory?.length ? (
              <ReportBarChart
                data={purchases.purchasesByCategory.map((c) => ({
                  label: c.categoryName.slice(0, 24),
                  value: c.spend,
                }))}
              />
            ) : (
              <EmptyState title="لا بيانات" icon={Package} />
            )}
          </ReportPanel>
          <div className="grid lg:grid-cols-2 gap-4">
            <ReportPanel title="أفضل المنتجات (إنفاق)">
              {topPurchaseProductsUnique.length ? (
                <ReportBarChart
                  data={topPurchaseProductsUnique.map((p) => ({
                    label: p.name.slice(0, 20),
                    value: p.spend,
                  }))}
                />
              ) : (
                <EmptyState title="لا بيانات" icon={BarChart3} />
              )}
            </ReportPanel>
            <ReportPanel title="أفضل الموردين">
              {purchases?.topSuppliers.length ? (
                <ReportBarChart
                  data={purchases.topSuppliers.map((s) => ({
                    label: s.name.slice(0, 20),
                    value: s.spend,
                  }))}
                />
              ) : (
                <EmptyState title="لا بيانات" icon={ShoppingCart} />
              )}
            </ReportPanel>
          </div>
          {purchases?.trend && purchases.trend.length > 0 && (
            <ReportDataTable
              title="جدول الاتجاه التفصيلي"
              description={`بيانات ${groupByLabel(filters.groupBy)} للفترة المحددة`}
              columns={purchaseTrendCols}
              rows={purchases.trend}
              getRowId={(r) => r.date}
              csvFilename={`purchases-trend-${apiParams.from}-${apiParams.to}.csv`}
              csvColumns={[
                { header: "التاريخ", cell: (r) => r.date },
                { header: "صافي المشتريات", cell: (r) => r.netPurchases },
                { header: "مرتجعات", cell: (r) => r.returns },
                { header: "فواتير", cell: (r) => r.invoiceCount },
              ]}
            />
          )}
          {purchases?.purchasesByCategory && purchases.purchasesByCategory.length > 0 && (
            <ReportDataTable
              title="جدول المشتريات حسب الفئة"
              columns={purchaseCategoryCols}
              rows={purchases.purchasesByCategory}
              getRowId={(r) => r.categoryId ?? r.categoryCode}
              csvFilename={`purchases-by-category-${apiParams.from}.csv`}
              csvColumns={[
                { header: "الفئة", cell: (r) => r.categoryName },
                { header: "الإنفاق", cell: (r) => r.spend },
                { header: "الكمية", cell: (r) => r.quantity },
                { header: "أسطر", cell: (r) => r.lineCount },
              ]}
            />
          )}
        </TabsContent>

        <TabsContent value="sales" className="mt-4 space-y-4">
          {(categoryParams.categoryId || categoryParams.onlyUncategorized) && (
            <p className="text-sm text-muted-foreground">
              الفلتر نشط:{" "}
              {categoryParams.onlyUncategorized
                ? UNCATEGORIZED_LABEL
                : sales?.salesByCategory?.find((c) => c.categoryId === categoryParams.categoryId)?.categoryName ??
                  `فئة #${categoryParams.categoryId}`}
              {" — "}طرق الدفع تبقى على مستوى الفاتورة. التجميع: {groupByLabel(filters.groupBy)}.
            </p>
          )}
          {salesLoading ? (
            <ReportKpiStrip columns={4}>
              <KpiCard title="صافي المبيعات" value="—" icon={TrendingUp} accent="emerald" loading />
              <KpiCard title="المرتجعات" value="—" icon={BarChart3} accent="amber" loading />
              <KpiCard title="عدد الفواتير" value="—" icon={BarChart3} accent="blue" loading />
              <KpiCard title="التجميع" value={groupByLabel(filters.groupBy)} icon={BarChart3} accent="violet" />
            </ReportKpiStrip>
          ) : sales ? (
            <ReportKpiStrip columns={4}>
              <KpiCard title="صافي المبيعات" value={formatCurrency(sales.totalNet)} icon={TrendingUp} accent="emerald" />
              <KpiCard title="المرتجعات" value={formatCurrency(sales.totalReturns)} icon={BarChart3} accent="amber" />
              <KpiCard title="عدد الفواتير" value={sales.totalInvoices} icon={BarChart3} accent="blue" />
              <KpiCard title="التجميع" value={groupByLabel(filters.groupBy)} icon={BarChart3} accent="violet" />
            </ReportKpiStrip>
          ) : null}
          <div className="grid lg:grid-cols-2 gap-4">
            <ReportPanel title={`اتجاه المبيعات (${groupByLabel(filters.groupBy)})`}>
              {sales?.trend.length ? (
                <ReportLineChart
                  data={sales.trend.map((t) => ({ date: t.date, value: t.netSales, value2: t.returns }))}
                  label1="صافي المبيعات"
                  label2="مرتجعات"
                />
              ) : (
                <EmptyState title="لا بيانات" icon={BarChart3} />
              )}
            </ReportPanel>
            <ReportPanel title="مجموعات الدفع">
              {sales?.paymentGroups?.length ? (
                <ReportPieChart
                  data={sales.paymentGroups.map((p) => ({ name: p.nameAr || p.name, value: p.amount }))}
                />
              ) : sales?.paymentMethods.length ? (
                <ReportPieChart data={sales.paymentMethods.map((p) => ({ name: p.methodName, value: p.amount }))} />
              ) : (
                <EmptyState title="لا بيانات" icon={BarChart3} />
              )}
            </ReportPanel>
          </div>
          <ReportPanel title="المبيعات حسب فئة المنتج">
            {sales?.salesByCategory?.length ? (
              <ReportBarChart
                data={sales.salesByCategory.map((c) => ({
                  label: c.categoryName.slice(0, 24),
                  value: c.revenue,
                }))}
              />
            ) : (
              <EmptyState title="لا بيانات" icon={Package} />
            )}
          </ReportPanel>
          <ReportPanel title="أفضل المنتجات">
            {topProductsUnique.length ? (
              <>
                <ReportBarChart
                  data={topProductsUnique.map((p) => ({ label: p.name.slice(0, 20), value: p.revenue }))}
                />
                <p className="text-xs text-muted-foreground mt-3">
                  لعرض تقرير منتج: اضغط اسمه أدناه
                </p>
                <ul className="mt-2 flex flex-wrap gap-2">
                  {topProductsUnique.map((p) => (
                      <li key={p.productId!}>
                        <button
                          type="button"
                          className="text-sm text-primary hover:underline"
                          onClick={() => {
                            const q = new URLSearchParams(searchParams.toString());
                            q.set("tab", "product");
                            q.set("productId", String(p.productId));
                            router.replace(`/reports?${q.toString()}`, { scroll: false });
                          }}
                        >
                          {p.name}
                        </button>
                      </li>
                    ))}
                </ul>
              </>
            ) : (
              <EmptyState title="لا بيانات" icon={BarChart3} />
            )}
          </ReportPanel>
          {sales?.trend && sales.trend.length > 0 && (
            <ReportDataTable
              title="جدول الاتجاه التفصيلي"
              description={`بيانات ${groupByLabel(filters.groupBy)} للفترة المحددة`}
              columns={trendCols}
              rows={sales.trend}
              getRowId={(r) => r.date}
              csvFilename={`sales-trend-${apiParams.from}-${apiParams.to}.csv`}
              csvColumns={[
                { header: "التاريخ", cell: (r) => r.date },
                { header: "صافي المبيعات", cell: (r) => r.netSales },
                { header: "مرتجعات", cell: (r) => r.returns },
                { header: "فواتير", cell: (r) => r.invoiceCount },
                { header: "نقطة بيع", cell: (r) => r.posCount },
              ]}
            />
          )}
          {sales?.salesByCategory && sales.salesByCategory.length > 0 && (
            <ReportDataTable
              title="جدول المبيعات حسب الفئة"
              columns={categoryCols}
              rows={sales.salesByCategory}
              getRowId={(r) => r.categoryId ?? r.categoryCode}
              csvFilename={`sales-by-category-${apiParams.from}.csv`}
              csvColumns={[
                { header: "الفئة", cell: (r) => r.categoryName },
                { header: "الإيراد", cell: (r) => r.revenue },
                { header: "الكمية", cell: (r) => r.quantity },
                { header: "أسطر", cell: (r) => r.lineCount },
              ]}
            />
          )}
        </TabsContent>

        <TabsContent value="product" className="mt-4 space-y-4">
          <ProductReportPanel
            selectedProduct={selectedProduct}
            report={productReport}
            loading={productReportLoading}
            isError={productReportError}
            error={productReportErrorDetail}
            branchLabel={selectedBranchLabel}
            periodFrom={apiParams.from ?? filters.from}
            periodTo={apiParams.to ?? filters.to}
            groupBy={filters.groupBy}
            apiParams={apiParams}
            onClearProduct={() => {
              setSelectedProduct(null);
              setProductSearch("");
            }}
            onPickFromSales={() => navigateTab("sales")}
          />
        </TabsContent>

        <TabsContent value="inventory" className="mt-4 space-y-4">
          <p className="text-sm text-muted-foreground">
            <strong>المخزون الحالي والتقييم</strong> يعكسان الرصيد الآن.{" "}
            <strong>حركة المخزون والاتجاه</strong> للفترة من {filters.from} إلى {filters.to} — التجميع:{" "}
            {groupByLabel(filters.groupBy)}.
          </p>
          {inventoryLoading ? (
            <ReportKpiStrip columns={4}>
              <KpiCard title="قيمة المخزون" value="—" icon={Warehouse} accent="emerald" loading />
              <KpiCard title="عدد الأصناف" value="—" icon={Package} accent="blue" loading />
              <KpiCard title="منخفض المخزون" value="—" icon={AlertTriangle} accent="amber" loading />
              <KpiCard title="نفد المخزون" value="—" icon={AlertTriangle} accent="rose" loading />
            </ReportKpiStrip>
          ) : inventory ? (
            <>
              <ReportKpiStrip columns={4}>
                <KpiCard
                  title="قيمة المخزون"
                  value={formatCurrency(inventory.totalValue)}
                  icon={Warehouse}
                  accent="emerald"
                />
                <KpiCard title="عدد الأصناف" value={inventory.productCount} icon={Package} accent="blue" />
                <KpiCard title="منخفض المخزون" value={inventory.lowStockCount} icon={AlertTriangle} accent="amber" />
                <KpiCard title="نفد المخزون" value={inventory.outOfStockCount} icon={AlertTriangle} accent="rose" />
              </ReportKpiStrip>
              <ReportKpiStrip columns={4}>
                <KpiCard title="قيود الحركة" value={inventory.periodMovementCount} icon={BarChart3} accent="blue" />
                <KpiCard
                  title="صافي الحركة"
                  value={inventory.periodNetQuantity.toLocaleString("ar-SA")}
                  icon={BarChart3}
                  accent="violet"
                />
                <KpiCard
                  title="وارد الفترة"
                  value={inventory.periodInboundQuantity.toLocaleString("ar-SA")}
                  icon={TrendingUp}
                  accent="emerald"
                />
                <KpiCard
                  title="صادر الفترة"
                  value={inventory.periodOutboundQuantity.toLocaleString("ar-SA")}
                  icon={BarChart3}
                  accent="amber"
                />
              </ReportKpiStrip>
            </>
          ) : null}

          <div className="grid lg:grid-cols-2 gap-4">
            <ReportPanel title="حركة المخزون حسب النوع">
              {inventory?.movements.length ? (
                <ReportBarChart
                  data={inventory.movements.map((m) => ({
                    label: inventoryMovementSummaryLabel(
                      String(m.transactionTypeId),
                      m.transactionTypeLabel,
                    ),
                    value: Math.abs(m.quantityDelta),
                  }))}
                  valueLabel="الكمية"
                />
              ) : (
                <EmptyState title="لا حركة في هذه الفترة" icon={Package} />
              )}
            </ReportPanel>
            <ReportPanel title={`اتجاه حركة المخزون (${groupByLabel(filters.groupBy)})`}>
              {inventory?.movementTrend.length ? (
                <ReportLineChart
                  data={inventory.movementTrend.map((t) => ({
                    date: t.date,
                    value: t.netQuantity,
                    value2: t.inbound,
                  }))}
                  label1="صافي الكمية"
                  label2="وارد"
                />
              ) : (
                <EmptyState title="لا بيانات للفترة" icon={BarChart3} />
              )}
            </ReportPanel>
          </div>

          <ReportPanel title="تقييم المخزون حسب الفئة">
            {inventory?.valuationByCategory.length ? (
              <ReportBarChart
                data={inventory.valuationByCategory.map((c) => ({
                  label: c.categoryName.slice(0, 20),
                  value: c.totalValue,
                }))}
                valueLabel="القيمة"
              />
            ) : (
              <EmptyState title="لا بيانات" icon={Warehouse} />
            )}
          </ReportPanel>

          <ReportPanel title="أعلى الأصناف قيمة">
            {inventory?.topByValue.length ? (
              <ReportBarChart
                data={inventory.topByValue.map((p) => ({
                  label: p.name.slice(0, 18),
                  value: p.value,
                }))}
                valueLabel="القيمة"
              />
            ) : (
              <EmptyState title="لا بيانات" icon={Package} />
            )}
          </ReportPanel>

          {inventory?.lowStockRows && inventory.lowStockRows.length > 0 && (
            <ReportDataTable
              title="تنبيهات المخزون — منخفض أو نفد"
              description="أصناف تحت الحد الأدنى أو رصيدها صفر"
              columns={inventoryStockCols}
              rows={inventory.lowStockRows}
              getRowId={(r) => r.productId}
              csvFilename={`inventory-alerts-${apiParams.from}.csv`}
              csvColumns={[
                { header: "رمز الصنف", cell: (r) => r.sku },
                { header: "الصنف", cell: (r) => r.productName },
                { header: "الكمية", cell: (r) => r.quantityOnHand },
                { header: "الحد الأدنى", cell: (r) => r.minStockLevel },
                { header: "النقص", cell: (r) => r.shortageQuantity },
                { header: "الحالة", cell: (r) => r.statusLabel },
              ]}
            />
          )}

          {inventory?.stockRows && inventory.stockRows.length > 0 && (
            <ReportDataTable
              title="المخزون الحالي — كل الأصناف"
              description={`${inventory.stockRows.length} صنف متتبع`}
              columns={inventoryStockCols}
              rows={inventory.stockRows}
              getRowId={(r) => r.productId}
              csvFilename={`inventory-stock-${apiParams.from}.csv`}
              csvColumns={[
                { header: "رمز الصنف", cell: (r) => r.sku },
                { header: "الصنف", cell: (r) => r.productName },
                { header: "الفئة", cell: (r) => r.categoryName ?? "غير مصنف" },
                { header: "الكمية", cell: (r) => r.quantityOnHand },
                { header: "قيمة المخزون", cell: (r) => r.stockValue },
                { header: "الحالة", cell: (r) => r.statusLabel },
              ]}
            />
          )}

          {inventory?.movementTrend && inventory.movementTrend.length > 0 && (
            <ReportDataTable
              title="جدول اتجاه الحركة"
              columns={inventoryTrendCols}
              rows={inventory.movementTrend}
              getRowId={(r) => r.date}
              csvFilename={`inventory-trend-${apiParams.from}-${apiParams.to}.csv`}
              csvColumns={[
                { header: "التاريخ", cell: (r) => r.date },
                { header: "صافي", cell: (r) => r.netQuantity },
                { header: "وارد", cell: (r) => r.inbound },
                { header: "صادر", cell: (r) => r.outbound },
              ]}
            />
          )}

          {inventory?.valuationByCategory && inventory.valuationByCategory.length > 0 && (
            <ReportDataTable
              title="جدول التقييم حسب الفئة"
              columns={inventoryCategoryCols}
              rows={inventory.valuationByCategory}
              getRowId={(r) => r.categoryId ?? r.categoryCode}
              csvFilename={`inventory-by-category-${apiParams.from}.csv`}
              csvColumns={[
                { header: "الفئة", cell: (r) => r.categoryName },
                { header: "قيمة المخزون", cell: (r) => r.totalValue },
                { header: "الكمية", cell: (r) => r.totalQuantity },
              ]}
            />
          )}
        </TabsContent>

        <TabsContent value="financial" className="mt-4 space-y-4">
          {financial && (
            <>
              <ReportKpiStrip columns={4}>
                <KpiCard title="الإيرادات" value={formatCurrency(financial.salesRevenue)} icon={TrendingUp} accent="emerald" />
                <KpiCard title="المصروفات" value={formatCurrency(financial.operatingExpenses)} icon={Wallet} accent="amber" />
                <KpiCard title="إجمالي الربح" value={formatCurrency(financial.grossProfit)} icon={BarChart3} accent="blue" />
                <KpiCard title="صافي الربح" value={formatCurrency(financial.netProfit)} icon={TrendingUp} accent="violet" />
              </ReportKpiStrip>
              <ReportKpiStrip columns={4}>
                <KpiCard title="كاش" value={formatCurrency(financial.cashRevenue)} icon={Wallet} accent="emerald" />
                <KpiCard title="شبكة" value={formatCurrency(financial.networkRevenue)} icon={Wallet} accent="blue" />
                <KpiCard title="ذمم مدينة" value={formatCurrency(financial.accountsReceivable)} icon={Users} accent="amber" />
                <KpiCard title="ذمم دائنة" value={formatCurrency(financial.accountsPayable)} icon={Building2} accent="violet" />
              </ReportKpiStrip>
              <ReportPanel title={`الاتجاه المالي (${groupByLabel(filters.groupBy)})`}>
                <ReportLineChart
                  data={financial.trend.map((t) => ({ date: t.date, value: t.revenue, value2: t.expenses }))}
                  label1="إيرادات"
                  label2="مصروفات"
                />
              </ReportPanel>
              {financial.paymentGroups?.length ? (
                <ReportPanel title="توزيع الإيرادات حسب طريقة الدفع">
                  <ReportPieChart
                    data={financial.paymentGroups.map((p) => ({ name: p.nameAr || p.name, value: p.amount }))}
                  />
                </ReportPanel>
              ) : null}
            </>
          )}
        </TabsContent>

        <TabsContent value="technicians" className="mt-4">
          <ReportDataTable
            title="أداء الفنيين"
            description="يُعرض أداء الفنيين أو أفضل البائعين في الفترة"
            columns={techCols}
            rows={technicians?.technicians ?? []}
            getRowId={(r) => r.userId}
            csvFilename={`technicians-${apiParams.from}.csv`}
            csvColumns={[
              { header: "الترتيب", cell: (r) => r.rank },
              { header: "الاسم", cell: (r) => r.name },
              { header: "فواتير", cell: (r) => r.invoiceCount },
              { header: "المبيعات", cell: (r) => r.salesTotal },
              { header: "متوسط الفاتورة", cell: (r) => r.averageTicket },
            ]}
            emptyTitle="لا بيانات أداء"
            emptyIcon={Users}
          />
        </TabsContent>

        <TabsContent value="branches" className="mt-4 space-y-4">
          <ReportPanel title="مقارنة المبيعات بين الفروع">
            {branches?.branches.length ? (
              <ReportBarChart data={branches.branches.map((b) => ({ label: b.branchName, value: b.sales }))} />
            ) : (
              <EmptyState title="للمدير العام فقط" icon={Building2} />
            )}
          </ReportPanel>
          <ReportDataTable
            title="جدول مقارنة الفروع"
            columns={branchCols}
            rows={branches?.branches ?? []}
            getRowId={(r) => r.branchId}
            csvFilename={`branches-${apiParams.from}.csv`}
            csvColumns={[
              { header: "الفرع", cell: (r) => r.branchName },
              { header: "المبيعات", cell: (r) => r.sales },
              { header: "المشتريات", cell: (r) => r.purchases },
              { header: "قيمة المخزون", cell: (r) => r.inventoryValue },
              { header: "فواتير", cell: (r) => r.invoiceCount },
            ]}
            emptyIcon={Building2}
          />
        </TabsContent>
      </Tabs>
    </PageShell>
  );
}
