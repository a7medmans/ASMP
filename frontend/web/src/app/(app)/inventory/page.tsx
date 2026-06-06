"use client";

import { useCallback, useEffect, useMemo, useState } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  Plus,
  Package,
  AlertTriangle,
  Edit,
  Trash2,
  Layers,
  Wallet,
  PackageX,
  BookOpen,
} from "lucide-react";
import {
  productsApi,
  inventoryApi,
  productTypeLabels,
  transactionTypeLabels,
  type ProductListItem,
  type ProductDetail,
  type LedgerListItem,
  type StockListItem,
  type InventoryTransactionType,
} from "@/lib/api/inventory";
import { queryKeys } from "@/lib/query/keys";
import { useDebounce } from "@/hooks/use-debounce";
import { formatCurrency, formatDate } from "@/lib/utils";
import { getSalesDateRange, type SalesDatePreset } from "@/lib/sales/date-presets";
import { productDisplayName } from "@/lib/inventory/product-display";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import {
  PageShell,
  ContentCard,
  SearchInput,
  FilterBar,
  DataTable,
  DataTablePagination,
  EmptyState,
  ConfirmDialog,
  KpiCard,
  StatsGrid,
  toast,
  type ColumnDef,
} from "@/components/shared";
import { ProductFormDialog } from "@/components/inventory/product-form-dialog";
import { BrandFilterSelect } from "@/components/inventory/brand-filter-select";
import { CategoryFilterSelect } from "@/components/inventory/category-filter-select";
import { ProductTypeFilterSelect } from "@/components/inventory/product-type-filter-select";
import { BarcodeScanInput } from "@/components/inventory/barcode-scan-input";
import { InventoryCollectionFilters } from "@/components/inventory/inventory-collection-filters";
import { InventoryProductQuickView } from "@/components/inventory/inventory-product-quick-view";
import { InventoryReorderPanel } from "@/components/inventory/inventory-reorder-panel";
import { InventoryAnalyticsPanel } from "@/components/inventory/inventory-analytics-panel";
import { InventoryExportButtons } from "@/components/inventory/inventory-export-buttons";
import { InventoryAdjustmentsTab } from "@/components/inventory/inventory-adjustments-tab";
import { ProductLookup } from "@/components/purchases/product-lookup";
import { SalesDatePresets } from "@/components/sales/sales-date-presets";
import { usePermissions } from "@/hooks/use-permissions";
import {
  inventoryTabFromSearchParams,
  inventoryTabLabels,
  type InventoryTab,
} from "@/lib/inventory/inventory-tabs";
import {
  stockFilterFromSearchParams,
  stockFilterToParams,
  stockFilterToQueryParam,
  type InventoryStockFilter,
} from "@/lib/inventory/stock-filter";
import { getInventoryEmptyState } from "@/lib/inventory/inventory-empty-state";
import {
  ledgerQuantityTone,
  ledgerReferenceLabel,
  ledgerTransactionLabel,
} from "@/lib/inventory/ledger-display";

const initialLedgerRange = getSalesDateRange("month");
const TRANSACTION_TYPES = Object.entries(transactionTypeLabels) as [string, string][];

export default function InventoryPage() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const queryClient = useQueryClient();
  const { canWriteInventory, canWritePurchases } = usePermissions();

  const [tab, setTab] = useState<InventoryTab>("stock");
  const [productPage, setProductPage] = useState(1);
  const [stockPage, setStockPage] = useState(1);
  const [ledgerPage, setLedgerPage] = useState(1);
  const [search, setSearch] = useState("");
  const [brandFilter, setBrandFilter] = useState("");
  const [categoryFilter, setCategoryFilter] = useState("");
  const [productTypeFilter, setProductTypeFilter] = useState("");
  const [stockFilter, setStockFilter] = useState<InventoryStockFilter>("all");
  const debouncedSearch = useDebounce(search);

  const [ledgerProductId, setLedgerProductId] = useState<number | null>(null);
  const [ledgerProductLabel, setLedgerProductLabel] = useState<string | null>(null);
  const [ledgerProductSearch, setLedgerProductSearch] = useState("");
  const [ledgerType, setLedgerType] = useState<InventoryTransactionType | null>(null);
  const [ledgerDatePreset, setLedgerDatePreset] = useState<SalesDatePreset>("month");
  const [ledgerDateFrom, setLedgerDateFrom] = useState(initialLedgerRange.from);
  const [ledgerDateTo, setLedgerDateTo] = useState(initialLedgerRange.to);

  const [quickViewProduct, setQuickViewProduct] = useState<ProductDetail | null>(null);
  const [quickViewOpen, setQuickViewOpen] = useState(false);
  const [barcodeSearch, setBarcodeSearch] = useState("");

  const [showCreate, setShowCreate] = useState(false);
  const [editingId, setEditingId] = useState<number | null>(null);
  const [deletingId, setDeletingId] = useState<number | null>(null);

  useEffect(() => {
    setTab(inventoryTabFromSearchParams(searchParams));
    setStockFilter(stockFilterFromSearchParams(searchParams));
  }, [searchParams]);

  useEffect(() => {
    const productIdParam = searchParams.get("productId");
    if (!productIdParam) return;
    const id = Number(productIdParam);
    if (!Number.isFinite(id) || id <= 0) return;
    setLedgerProductId(id);
    setTab("ledger");
    productsApi.get(id).then((p) => {
      setLedgerProductLabel(productDisplayName(p));
    }).catch(() => {
      setLedgerProductLabel(null);
    });
  }, [searchParams]);

  const navigateTab = useCallback(
    (value: InventoryTab, extra?: Record<string, string>) => {
      setTab(value);
      const params = new URLSearchParams();
      params.set("tab", value);
      if (extra) {
        for (const [k, v] of Object.entries(extra)) {
          if (v) params.set(k, v);
        }
      }
      router.replace(`/inventory?${params.toString()}`, { scroll: false });
    },
    [router],
  );

  const syncStockUrl = useCallback(
    (filter: InventoryStockFilter, targetTab: InventoryTab = "stock") => {
      const params = new URLSearchParams();
      params.set("tab", targetTab);
      const filterParam = stockFilterToQueryParam(filter);
      if (filterParam) params.set("filter", filterParam);
      router.replace(`/inventory?${params.toString()}`, { scroll: false });
    },
    [router],
  );

  const applyStockFilter = useCallback(
    (filter: InventoryStockFilter) => {
      setStockFilter(filter);
      setStockPage(1);
      setSearch("");
      setTab("stock");
      syncStockUrl(filter);
    },
    [syncStockUrl],
  );

  const stockParams = useMemo(() => stockFilterToParams(stockFilter), [stockFilter]);

  const stockExportParams = useMemo(
    () => ({
      search: debouncedSearch || undefined,
      brand: brandFilter || undefined,
      categoryId: categoryFilter ? Number(categoryFilter) : undefined,
      productType: productTypeFilter ? Number(productTypeFilter) : undefined,
      ...stockParams,
    }),
    [debouncedSearch, brandFilter, categoryFilter, productTypeFilter, stockParams],
  );

  const ledgerExportParams = useMemo(
    () => ({
      productId: ledgerProductId ?? undefined,
      transactionType: ledgerType ?? undefined,
      dateFrom: ledgerDateFrom || undefined,
      dateTo: ledgerDateTo || undefined,
    }),
    [ledgerProductId, ledgerType, ledgerDateFrom, ledgerDateTo],
  );

  const { data: overview, isLoading: overviewLoading } = useQuery({
    queryKey: queryKeys.inventory.overview(),
    queryFn: () => inventoryApi.overview(),
  });

  const { data: products, isLoading: productsLoading } = useQuery({
    queryKey: queryKeys.inventory.products({
      page: productPage,
      search: debouncedSearch,
      brand: brandFilter,
      categoryId: categoryFilter,
      productType: productTypeFilter,
    }),
    queryFn: () =>
      productsApi.list({
        page: productPage,
        pageSize: 10,
        search: debouncedSearch || undefined,
        brand: brandFilter || undefined,
        categoryId: categoryFilter ? Number(categoryFilter) : undefined,
        productType: productTypeFilter ? Number(productTypeFilter) : undefined,
      }),
    enabled: tab === "products",
  });

  const { data: stock, isLoading: stockLoading, isFetching: stockFetching } = useQuery({
    queryKey: queryKeys.inventory.stock({
      page: stockPage,
      search: debouncedSearch,
      brand: brandFilter,
      categoryId: categoryFilter,
      productType: productTypeFilter,
      ...stockParams,
    }),
    queryFn: () =>
      inventoryApi.stock({
        page: stockPage,
        pageSize: 10,
        search: debouncedSearch || undefined,
        brand: brandFilter || undefined,
        categoryId: categoryFilter ? Number(categoryFilter) : undefined,
        productType: productTypeFilter ? Number(productTypeFilter) : undefined,
        ...stockParams,
      }),
    enabled: tab === "stock",
  });

  const { data: ledger, isLoading: ledgerLoading, isFetching: ledgerFetching } = useQuery({
    queryKey: queryKeys.inventory.ledger({
      page: ledgerPage,
      productId: ledgerProductId,
      transactionType: ledgerType,
      dateFrom: ledgerDateFrom,
      dateTo: ledgerDateTo,
    }),
    queryFn: () =>
      inventoryApi.ledger({
        page: ledgerPage,
        pageSize: 15,
        productId: ledgerProductId ?? undefined,
        transactionType: ledgerType ?? undefined,
        dateFrom: ledgerDateFrom || undefined,
        dateTo: ledgerDateTo || undefined,
      }),
    enabled: tab === "ledger",
  });

  const { data: alerts } = useQuery({
    queryKey: queryKeys.inventory.lowStock(),
    queryFn: () => inventoryApi.lowStock(),
    enabled: tab === "alerts",
  });

  const { data: editingProduct } = useQuery({
    queryKey: ["products", "detail", editingId],
    queryFn: () => productsApi.get(editingId!),
    enabled: editingId !== null,
  });

  const barcodeMutation = useMutation({
    mutationFn: productsApi.byBarcode,
    onSuccess: (product) => {
      setQuickViewProduct(product);
      setQuickViewOpen(true);
      setBarcodeSearch("");
    },
    onError: (e: Error) => toast.error(e.message || "لم يُعثر على منتج بهذا الباركود"),
  });

  const deleteMutation = useMutation({
    mutationFn: productsApi.delete,
    onSuccess: () => {
      toast.success("تم حذف المنتج");
      queryClient.invalidateQueries({ queryKey: queryKeys.inventory.all });
      setDeletingId(null);
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const clearStockFilters = () => {
    setStockFilter("all");
    setSearch("");
    setBrandFilter("");
    setCategoryFilter("");
    setProductTypeFilter("");
    setStockPage(1);
    syncStockUrl("all");
  };

  const clearLedgerFilters = () => {
    setLedgerProductId(null);
    setLedgerProductLabel(null);
    setLedgerProductSearch("");
    setLedgerType(null);
    setLedgerDatePreset("month");
    const range = getSalesDateRange("month");
    setLedgerDateFrom(range.from);
    setLedgerDateTo(range.to);
    setLedgerPage(1);
    router.replace("/inventory?tab=ledger", { scroll: false });
  };

  const stockEmpty = getInventoryEmptyState(
    {
      tab: "stock",
      searchActive: Boolean(debouncedSearch || brandFilter || categoryFilter || productTypeFilter),
      stockFilter,
      brandFilter,
    },
    {
      clearSearch: () => {
        setSearch("");
        setBrandFilter("");
        setCategoryFilter("");
        setProductTypeFilter("");
        setStockPage(1);
      },
      clearStockFilter: clearStockFilters,
      clearLedgerFilters,
      newProduct: () => setShowCreate(true),
    },
  );

  const productsEmpty = getInventoryEmptyState(
    {
      tab: "products",
      searchActive: Boolean(debouncedSearch || brandFilter || categoryFilter || productTypeFilter),
      brandFilter,
    },
    {
      clearSearch: () => {
        setSearch("");
        setBrandFilter("");
        setCategoryFilter("");
        setProductTypeFilter("");
        setProductPage(1);
      },
      clearStockFilter: clearStockFilters,
      clearLedgerFilters,
      newProduct: () => setShowCreate(true),
    },
  );

  const ledgerEmpty = getInventoryEmptyState(
    {
      tab: "ledger",
      ledgerProductName: ledgerProductLabel,
      ledgerType,
      datePreset: ledgerDatePreset,
    },
    {
      clearSearch: () => setSearch(""),
      clearStockFilter: clearStockFilters,
      clearLedgerFilters,
      newProduct: () => setShowCreate(true),
    },
  );

  const productColumns: ColumnDef<ProductListItem>[] = [
    { id: "sku", header: "SKU", cell: (p) => <span className="font-mono text-xs" dir="ltr">{p.sku}</span> },
    { id: "name", header: "المنتج", mobileLabel: "المنتج", cell: (p) => <span className="font-medium">{productDisplayName(p)}</span> },
    { id: "brand", header: "العلامة", hideOnMobile: true, cell: (p) => p.brand ?? "—" },
    { id: "type", header: "النوع", hideOnMobile: true, cell: (p) => productTypeLabels[p.productType] },
    { id: "price", header: "البيع", cell: (p) => formatCurrency(p.sellPrice) },
    {
      id: "stock",
      header: "المخزون",
      cell: (p) => (
        <span className={p.isBelowMin ? "text-red-600 font-medium" : ""}>
          {p.quantityOnHand != null ? p.quantityOnHand.toLocaleString() : "—"}
        </span>
      ),
    },
    {
      id: "actions",
      header: "",
      className: "text-end",
      cell: (p) => (
        <div className="flex justify-end gap-1">
          <Button size="icon" variant="ghost" onClick={() => setEditingId(p.id)}><Edit className="size-4" /></Button>
          <Button size="icon" variant="ghost" className="text-destructive" onClick={() => setDeletingId(p.id)}><Trash2 className="size-4" /></Button>
        </div>
      ),
    },
  ];

  const stockColumns: ColumnDef<StockListItem>[] = [
    { id: "sku", header: "SKU", cell: (s) => <span className="font-mono text-xs" dir="ltr">{s.sku}</span> },
    {
      id: "name",
      header: "المنتج",
      mobileLabel: "المنتج",
      cell: (s) => (
        <div>
          <p className="font-medium">{s.name}</p>
          {s.brand && <p className="text-xs text-muted-foreground">{s.brand}</p>}
          <div className="flex flex-wrap gap-1 mt-1">
            {s.quantityOnHand === 0 && <Badge variant="destructive">نفد</Badge>}
            {s.isBelowMin && s.quantityOnHand > 0 && <Badge variant="destructive">منخفض</Badge>}
          </div>
        </div>
      ),
    },
    { id: "qty", header: "الكمية", cell: (s) => <span className="tabular-nums font-medium">{s.quantityOnHand.toLocaleString()}</span> },
    { id: "wac", header: "متوسط التكلفة", hideOnMobile: true, cell: (s) => formatCurrency(s.weightedAvgCost) },
    { id: "value", header: "القيمة", hideOnMobile: true, cell: (s) => formatCurrency(s.stockValue) },
  ];

  const ledgerColumns: ColumnDef<LedgerListItem>[] = [
    {
      id: "occurredAt",
      header: "التاريخ",
      mobileLabel: "التاريخ",
      cell: (l) => <span className="text-sm whitespace-nowrap">{formatDate(l.occurredAt)}</span>,
    },
    {
      id: "product",
      header: "المنتج",
      hideOnMobile: true,
      cell: (l) => (
        <div className="min-w-0">
          <p className="font-medium truncate">{l.productName}</p>
          <p className="text-xs text-muted-foreground font-mono" dir="ltr">{l.sku}</p>
        </div>
      ),
    },
    {
      id: "type",
      header: "النوع",
      cell: (l) => <span className="text-sm">{ledgerTransactionLabel(l.transactionType)}</span>,
    },
    {
      id: "reference",
      header: "المرجع",
      hideOnMobile: true,
      cell: (l) => (
        <span className="text-xs text-muted-foreground">
          {ledgerReferenceLabel(l.referenceType, l.referenceId)}
        </span>
      ),
    },
    {
      id: "quantity",
      header: "الكمية",
      cell: (l) => (
        <span className={`font-mono font-medium tabular-nums ${ledgerQuantityTone(l.quantityDelta)}`}>
          {l.quantityDelta > 0 ? "+" : ""}
          {l.quantityDelta.toLocaleString()}
        </span>
      ),
    },
    {
      id: "wac",
      header: "متوسط التكلفة",
      hideOnMobile: true,
      cell: (l) => formatCurrency(l.wacAfter),
    },
    {
      id: "after",
      header: "الرصيد بعد",
      cell: (l) => <span className="tabular-nums text-muted-foreground">{l.quantityAfter.toLocaleString()}</span>,
    },
  ];

  const handleTabChange = (value: string) => {
    const next = value as InventoryTab;
    setTab(next);
    const params = new URLSearchParams();
    params.set("tab", next);
    if (next === "stock") {
      const filterParam = stockFilterToQueryParam(stockFilter);
      if (filterParam) params.set("filter", filterParam);
    }
    router.replace(`/inventory?${params.toString()}`, { scroll: false });
  };

  return (
    <PageShell
      title="إدارة المخزون"
      description="المنتجات، المخزون، الحركات، التسويات، والتنبيهات"
      actions={
        <Button onClick={() => setShowCreate(true)}><Plus className="size-4" />منتج جديد</Button>
      }
    >
      <StatsGrid columns={5}>
        <button
          type="button"
          className="text-start rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          onClick={() => {
            clearStockFilters();
            navigateTab("stock");
          }}
        >
          <KpiCard
            title="قيمة المخزون"
            value={formatCurrency(overview?.totalValue ?? 0)}
            icon={Wallet}
            accent="blue"
            loading={overviewLoading}
            subtitle="اضغط لعرض المخزون"
            className="h-full transition-colors hover:border-blue-500/50"
          />
        </button>
        <button
          type="button"
          className="text-start rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          onClick={() => {
            clearStockFilters();
            navigateTab("stock");
          }}
        >
          <KpiCard
            title="أصناف المخزون"
            value={overview?.totalSkus ?? 0}
            icon={Package}
            accent="violet"
            loading={overviewLoading}
            subtitle="اضغط لعرض الأصناف"
            className="h-full transition-colors hover:border-violet-500/50"
          />
        </button>
        <button
          type="button"
          className="text-start rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          onClick={() => {
            clearStockFilters();
            navigateTab("stock");
          }}
        >
          <KpiCard
            title="إجمالي الكمية"
            value={(overview?.totalQuantity ?? 0).toLocaleString()}
            icon={Layers}
            accent="emerald"
            loading={overviewLoading}
            subtitle="اضغط لعرض المخزون"
            className="h-full transition-colors hover:border-emerald-500/50"
          />
        </button>
        <button
          type="button"
          className="text-start rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          onClick={() => applyStockFilter("low")}
        >
          <KpiCard
            title="أصناف منخفضة"
            value={overview?.lowStockCount ?? 0}
            icon={AlertTriangle}
            accent="amber"
            loading={overviewLoading}
            subtitle="تحت الحد الأدنى"
            className="h-full transition-colors hover:border-amber-500/50"
          />
        </button>
        <button
          type="button"
          className="text-start rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          onClick={() => applyStockFilter("out")}
        >
          <KpiCard
            title="أصناف نافدة"
            value={overview?.outOfStockCount ?? 0}
            icon={PackageX}
            accent="rose"
            loading={overviewLoading}
            subtitle="رصيد صفر"
            className="h-full transition-colors hover:border-rose-500/50"
          />
        </button>
      </StatsGrid>

      <InventoryReorderPanel canCreatePurchase={canWritePurchases} />

      <InventoryAnalyticsPanel />

      <div className="flex flex-wrap gap-2 items-end">
        <BarcodeScanInput
          value={barcodeSearch}
          onChange={setBarcodeSearch}
          onScan={(code) => barcodeMutation.mutate(code)}
          placeholder="امسح الباركود للعرض السريع..."
          className="max-w-sm flex-1 min-w-[220px]"
        />
        {barcodeMutation.isPending && (
          <span className="text-sm text-muted-foreground pb-2">جارٍ البحث...</span>
        )}
      </div>

      <Tabs value={tab} onValueChange={handleTabChange}>
        <TabsList className="flex-wrap h-auto">
          {(Object.entries(inventoryTabLabels) as [InventoryTab, string][]).map(([key, label]) => (
            <TabsTrigger key={key} value={key}>
              {key === "alerts" ? `${label} (${alerts?.length ?? 0})` : label}
            </TabsTrigger>
          ))}
        </TabsList>

        <TabsContent value="stock">
          <ContentCard
            toolbar={
              <FilterBar>
                <SearchInput
                  value={search}
                  onChange={(v) => {
                    setSearch(v);
                    setStockPage(1);
                  }}
                  placeholder="بحث بالاسم أو SKU أو العلامة..."
                  className="max-w-xs"
                />
                <BrandFilterSelect
                  value={brandFilter}
                  onChange={(v) => {
                    setBrandFilter(v);
                    setStockPage(1);
                  }}
                />
                <CategoryFilterSelect
                  value={categoryFilter}
                  onChange={(v) => {
                    setCategoryFilter(v);
                    setStockPage(1);
                  }}
                />
                <ProductTypeFilterSelect
                  value={productTypeFilter}
                  onChange={(v) => {
                    setProductTypeFilter(v);
                    setStockPage(1);
                  }}
                />
                <InventoryCollectionFilters
                  stockFilter={stockFilter}
                  onStockFilterChange={(f) => {
                    setStockFilter(f);
                    setStockPage(1);
                    syncStockUrl(f);
                  }}
                  onClearFilters={clearStockFilters}
                />
                <InventoryExportButtons
                  kind="stock"
                  params={stockExportParams}
                  totalItems={stock?.totalItems}
                  disabled={stockLoading}
                />
              </FilterBar>
            }
            noPadding
          >
            <DataTable
              columns={stockColumns}
              data={stock?.items ?? []}
              getRowId={(s) => s.productId}
              isLoading={stockLoading}
              emptyState={
                <EmptyState
                  icon={Package}
                  title={stockEmpty.title}
                  description={stockEmpty.description}
                  action={stockEmpty.action}
                />
              }
            />
            {stock && (
              <DataTablePagination
                pagination={stock}
                onPageChange={setStockPage}
                isFetching={stockFetching}
                itemLabel="صنف"
              />
            )}
          </ContentCard>
        </TabsContent>

        <TabsContent value="products">
          <ContentCard
            toolbar={
              <FilterBar>
                <SearchInput
                  value={search}
                  onChange={(v) => {
                    setSearch(v);
                    setProductPage(1);
                  }}
                  placeholder="بحث بالاسم أو SKU أو العلامة..."
                  className="max-w-xs"
                />
                <BrandFilterSelect
                  value={brandFilter}
                  onChange={(v) => {
                    setBrandFilter(v);
                    setProductPage(1);
                  }}
                />
                <CategoryFilterSelect
                  value={categoryFilter}
                  onChange={(v) => {
                    setCategoryFilter(v);
                    setProductPage(1);
                  }}
                />
                <ProductTypeFilterSelect
                  value={productTypeFilter}
                  onChange={(v) => {
                    setProductTypeFilter(v);
                    setProductPage(1);
                  }}
                />
              </FilterBar>
            }
            noPadding
          >
            <DataTable
              columns={productColumns}
              data={products?.items ?? []}
              getRowId={(p) => p.id}
              isLoading={productsLoading}
              emptyState={
                <EmptyState
                  title={productsEmpty.title}
                  description={productsEmpty.description}
                  action={productsEmpty.action}
                />
              }
            />
            {products && (
              <DataTablePagination pagination={products} onPageChange={setProductPage} itemLabel="منتج" />
            )}
          </ContentCard>
        </TabsContent>

        <TabsContent value="ledger">
          <ContentCard
            title="دفتر حركات المخزون"
            toolbar={
              <div className="space-y-3 w-full">
                <FilterBar>
                  <div className="min-w-[240px] max-w-md flex-1">
                    <ProductLookup
                      value={ledgerProductSearch}
                      onChange={setLedgerProductSearch}
                      placeholder="فلترة بمنتج..."
                      onSelect={(item) => {
                        setLedgerProductId(item.id);
                        setLedgerProductLabel(productDisplayName(item));
                        setLedgerPage(1);
                      }}
                    />
                  </div>
                  <Select
                    value={ledgerType?.toString() ?? "all"}
                    onValueChange={(v) => {
                      setLedgerType(v === "all" ? null : (Number(v) as InventoryTransactionType));
                      setLedgerPage(1);
                    }}
                  >
                    <SelectTrigger className="w-[180px]">
                      <SelectValue placeholder="نوع الحركة" />
                    </SelectTrigger>
                    <SelectContent>
                      <SelectItem value="all">كل الأنواع</SelectItem>
                      {TRANSACTION_TYPES.map(([value, label]) => (
                        <SelectItem key={value} value={value}>
                          {label}
                        </SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                  {ledgerProductId && (
                    <Button type="button" size="sm" variant="ghost" onClick={clearLedgerFilters}>
                      إلغاء الفلتر
                    </Button>
                  )}
                  <InventoryExportButtons
                    kind="ledger"
                    params={ledgerExportParams}
                    totalItems={ledger?.totalItems}
                    disabled={ledgerLoading}
                  />
                </FilterBar>
                <SalesDatePresets
                  preset={ledgerDatePreset}
                  dateFrom={ledgerDateFrom}
                  dateTo={ledgerDateTo}
                  onPresetChange={(p) => {
                    setLedgerDatePreset(p);
                    setLedgerPage(1);
                  }}
                  onDateFromChange={(v) => {
                    setLedgerDateFrom(v);
                    setLedgerDatePreset("custom");
                    setLedgerPage(1);
                  }}
                  onDateToChange={(v) => {
                    setLedgerDateTo(v);
                    setLedgerDatePreset("custom");
                    setLedgerPage(1);
                  }}
                />
                {ledgerProductLabel && (
                  <p className="text-xs text-muted-foreground">
                    منتج: <span className="text-foreground font-medium">{ledgerProductLabel}</span>
                  </p>
                )}
              </div>
            }
            noPadding
          >
            <DataTable
              columns={ledgerColumns}
              data={ledger?.items ?? []}
              getRowId={(l) => l.id}
              isLoading={ledgerLoading}
              emptyState={
                <EmptyState
                  icon={BookOpen}
                  title={ledgerEmpty.title}
                  description={ledgerEmpty.description}
                  action={ledgerEmpty.action}
                />
              }
            />
            {ledger && (
              <DataTablePagination
                pagination={ledger}
                onPageChange={setLedgerPage}
                isFetching={ledgerFetching}
                itemLabel="حركة"
              />
            )}
          </ContentCard>
        </TabsContent>

        <TabsContent value="alerts">
          <ContentCard title="تنبيهات الحد الأدنى">
            {!alerts?.length ? (
              <EmptyState
                icon={AlertTriangle}
                title="لا توجد تنبيهات"
                description="جميع الأصناف فوق الحد الأدنى — الوضع جيد"
                action={{
                  label: "عرض المخزون",
                  onClick: () => navigateTab("stock"),
                }}
              />
            ) : (
              <ul className="space-y-2">
                {alerts.map((a) => (
                  <li key={a.productId} className="flex justify-between items-center rounded-lg border p-3">
                    <div>
                      <p className="font-medium">{a.name}</p>
                      <p className="text-xs text-muted-foreground font-mono" dir="ltr">{a.sku}</p>
                    </div>
                    <div className="text-end text-sm">
                      <p className="text-red-600 font-medium">
                        {a.quantityOnHand.toLocaleString()} / {a.minStockLevel.toLocaleString()}
                      </p>
                      <p className="text-xs text-muted-foreground">نقص {a.shortage.toLocaleString()}</p>
                    </div>
                  </li>
                ))}
              </ul>
            )}
          </ContentCard>
        </TabsContent>

        <TabsContent value="adjustments">
          <InventoryAdjustmentsTab enabled={tab === "adjustments"} />
        </TabsContent>
      </Tabs>

      <InventoryProductQuickView
        product={quickViewProduct}
        open={quickViewOpen}
        onOpenChange={setQuickViewOpen}
        onEdit={canWriteInventory ? (p) => setEditingId(p.id) : undefined}
        onViewStock={(productId) => {
          setSearch("");
          setStockFilter("all");
          setStockPage(1);
          navigateTab("stock");
          void productsApi.get(productId).then((p) => setSearch(p.sku));
        }}
      />

      {showCreate && <ProductFormDialog open={showCreate} onOpenChange={setShowCreate} product={null} />}
      {editingProduct && editingId && (
        <ProductFormDialog open={!!editingId} onOpenChange={(o) => !o && setEditingId(null)} product={editingProduct} />
      )}

      <ConfirmDialog
        open={deletingId !== null}
        onOpenChange={(o) => !o && setDeletingId(null)}
        title="حذف المنتج"
        description="هل أنت متأكد؟"
        destructive
        loading={deleteMutation.isPending}
        onConfirm={() => deletingId && deleteMutation.mutate(deletingId)}
      />
    </PageShell>
  );
}
