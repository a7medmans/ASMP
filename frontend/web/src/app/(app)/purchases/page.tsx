"use client";

import { useMemo, useState, useCallback, useEffect, useRef } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import Link from "next/link";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  Plus,
  Truck,
  FileText,
  ShoppingBag,
  Wallet,
  FileClock,
  Edit,
  AlertCircle,
  CalendarClock,
  Clock,
} from "lucide-react";
import {
  PageShell,
  ContentCard,
  SearchInput,
  FilterBar,
  FilterGroup,
  SelectFilter,
  DataTable,
  DataTablePagination,
  EmptyState,
  ConfirmDialog,
  KpiCard,
  StatsGrid,
  toast,
  type ColumnDef,
} from "@/components/shared";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Button } from "@/components/ui/button";
import {
  purchasesApi,
  type SupplierListItem,
  type PurchaseInvoiceListItem,
} from "@/lib/api/purchases";
import { queryKeys } from "@/lib/query/keys";
import { useDebounce } from "@/hooks/use-debounce";
import { formatCurrency } from "@/lib/utils";
import { getSalesDateRange, type SalesDatePreset } from "@/lib/sales/date-presets";
import { SalesDatePresets } from "@/components/sales/sales-date-presets";
import { purchaseStatusFilterOptions } from "@/lib/purchases/purchase-filters";
import {
  formatPurchaseBalanceDue,
  formatPurchasePaidAmount,
  purchaseBalanceDueTone,
} from "@/lib/purchases/purchase-invoice-display";
import { PurchaseStatusChip } from "@/components/purchases/purchase-status-chip";
import { PurchaseInvoiceFormDialog } from "@/components/purchases/purchase-invoice-form-dialog";
import { SupplierFormDialog } from "@/components/purchases/supplier-form-dialog";
import { PurchasesPayablesTab } from "@/components/purchases/purchases-payables-tab";
import { PurchasesCollectionFilters } from "@/components/purchases/purchases-collection-filters";
import { PurchasesProcurementSection } from "@/components/purchases/purchases-procurement-section";
import { PurchaseInvoiceQuickView } from "@/components/purchases/purchase-invoice-quick-view";
import { PurchaseInvoiceRowActions } from "@/components/purchases/purchase-invoice-row-actions";
import { PurchaseReturnDialog } from "@/components/purchases/purchase-return-dialog";
import { printPurchaseInvoice } from "@/components/purchases/purchase-invoice-print";
import { RecordPurchasePaymentDialog } from "@/components/purchases/record-purchase-payment-dialog";
import {
  executePurchaseSettlement,
  purchaseSettlementSuccessMessage,
  type PurchaseSettlementSubmit,
} from "@/lib/purchases/purchase-payment";
import { PurchasesPeriodSummary } from "@/components/purchases/purchases-period-summary";
import { PurchaseInvoiceExport } from "@/components/purchases/purchase-invoice-export";
import { PurchasesSavedFilters } from "@/components/purchases/purchases-saved-filters";
import { PurchasesKeyboardHints } from "@/components/purchases/purchases-keyboard-hints";
import { PurchasesReorderSuggestions } from "@/components/purchases/purchases-reorder-suggestions";
import { BulkPurchasePaymentDialog } from "@/components/purchases/bulk-purchase-payment-dialog";
import { usePermissions } from "@/hooks/use-permissions";
import { useHotkeys } from "@/hooks/use-hotkeys";
import {
  isPurchaseCollectionActive,
  purchaseCollectionFilterLabels,
  purchaseCollectionToApiParams,
  type PurchaseCollectionFilter,
} from "@/lib/purchases/collection-filter";
import { getPurchasesEmptyState } from "@/lib/purchases/empty-state";
import type { PurchaseFilterState } from "@/lib/purchases/saved-filters";

const initialRange = getSalesDateRange("month");

export default function PurchasesPage() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const qc = useQueryClient();
  const { canWritePurchases } = usePermissions();
  const [tab, setTab] = useState("invoices");
  const [page, setPage] = useState(1);
  const [apPage, setApPage] = useState(1);
  const [agingBucket, setAgingBucket] = useState<string | null>(null);
  const [search, setSearch] = useState("");
  const [supplierSearch, setSupplierSearch] = useState("");
  const [statusFilter, setStatusFilter] = useState("all");
  const [supplierFilter, setSupplierFilter] = useState("all");
  const [collectionFilter, setCollectionFilter] = useState<PurchaseCollectionFilter>("all");
  const [datePreset, setDatePreset] = useState<SalesDatePreset>("month");
  const searchRef = useRef<HTMLInputElement>(null);
  const [dateFrom, setDateFrom] = useState(initialRange.from);
  const [dateTo, setDateTo] = useState(initialRange.to);

  const debouncedSearch = useDebounce(search);
  const debouncedSupplierSearch = useDebounce(supplierSearch);

  useEffect(() => {
    const t = searchParams.get("tab");
    if (t && ["invoices", "orders", "receipts", "ap-aging", "suppliers"].includes(t)) {
      setTab(t);
    }
  }, [searchParams]);

  const [showSupplierForm, setShowSupplierForm] = useState(false);
  const [editingSupplier, setEditingSupplier] = useState<SupplierListItem | null>(null);
  const [showNewInvoice, setShowNewInvoice] = useState(false);
  const [purchaseForSupplier, setPurchaseForSupplier] = useState<{ id: number; name: string } | null>(null);
  const [deleteId, setDeleteId] = useState<number | null>(null);
  const [quickViewId, setQuickViewId] = useState<number | null>(null);
  const [payTarget, setPayTarget] = useState<{ id: number; balanceDue: number; supplierId: number } | null>(null);
  const [returnInvoiceId, setReturnInvoiceId] = useState<number | null>(null);
  const [bulkPayOpen, setBulkPayOpen] = useState(false);

  const collectionParams = useMemo(() => purchaseCollectionToApiParams(collectionFilter), [collectionFilter]);
  const collectionActive = isPurchaseCollectionActive(collectionFilter);
  const searchActive = debouncedSearch.length > 0;

  const invoiceParams = useMemo(
    () => ({
      search: debouncedSearch || undefined,
      dateFrom: dateFrom || undefined,
      dateTo: dateTo || undefined,
      status: statusFilter !== "all" ? Number(statusFilter) : undefined,
      supplierId: supplierFilter !== "all" ? Number(supplierFilter) : undefined,
      ...collectionParams,
    }),
    [debouncedSearch, dateFrom, dateTo, statusFilter, supplierFilter, collectionParams],
  );

  const payablesParams = useMemo(() => {
    const hasCollection = collectionFilter !== "all";
    return {
      search: debouncedSearch || undefined,
      supplierId: supplierFilter !== "all" ? Number(supplierFilter) : undefined,
      ...collectionParams,
      outstandingOnly: hasCollection ? collectionParams.outstandingOnly || undefined : true,
      agingBucket: agingBucket || undefined,
    };
  }, [debouncedSearch, supplierFilter, collectionFilter, collectionParams, agingBucket]);

  const exportParams = useMemo(() => invoiceParams, [invoiceParams]);

  const applyFilterState = useCallback((state: PurchaseFilterState) => {
    setSearch(state.search);
    setStatusFilter(state.statusFilter);
    setSupplierFilter(state.supplierFilter);
    setCollectionFilter(state.collectionFilter);
    setAgingBucket(null);
    setDatePreset(state.datePreset);
    setDateFrom(state.dateFrom);
    setDateTo(state.dateTo);
    setPage(1);
    setApPage(1);
    setTab("invoices");
    router.replace("/purchases?tab=invoices", { scroll: false });
  }, [router]);

  const applyCollectionFilter = useCallback((
    filter: PurchaseCollectionFilter,
    targetTab: "invoices" | "ap-aging" = "invoices",
  ) => {
    setCollectionFilter(filter);
    setAgingBucket(null);
    if (filter !== "all") setStatusFilter("all");
    setPage(1);
    setApPage(1);
    setTab(targetTab);
    router.replace(`/purchases?tab=${targetTab}`, { scroll: false });
  }, [router]);

  const drillDownDay = useCallback((day: string) => {
    setDatePreset("custom");
    setDateFrom(day);
    setDateTo(day);
    setPage(1);
    setTab("invoices");
    router.replace("/purchases?tab=invoices", { scroll: false });
  }, [router]);

  const showDraftsFilter = useCallback(() => {
    applyFilterState({
      search: "",
      statusFilter: "1",
      supplierFilter: "all",
      collectionFilter: "all",
      datePreset: "month",
      dateFrom: getSalesDateRange("month").from,
      dateTo: getSalesDateRange("month").to,
    });
  }, [applyFilterState]);

  const showPeriodInvoices = useCallback(() => {
    setTab("invoices");
    setCollectionFilter("all");
    setAgingBucket(null);
    setPage(1);
    router.replace("/purchases?tab=invoices", { scroll: false });
  }, [router]);

  const currentFilterState = useMemo(
    (): PurchaseFilterState => ({
      search,
      statusFilter,
      supplierFilter,
      collectionFilter,
      datePreset,
      dateFrom,
      dateTo,
    }),
    [search, statusFilter, supplierFilter, collectionFilter, datePreset, dateFrom, dateTo],
  );

  const payablesEmptyState = useMemo(
    () =>
      getPurchasesEmptyState(
        {
          datePreset,
          collectionFilter,
          searchActive: debouncedSearch.length > 0,
          statusFilter: "all",
          supplierFilter,
          agingBucket,
          payablesOnly: true,
        },
        {
          newInvoice: () => setShowNewInvoice(true),
          showToday: () => applyCollectionFilter("due-today", "ap-aging"),
          clearSearch: () => { setSearch(""); setApPage(1); },
          clearCollection: () => {
            setCollectionFilter("all");
            setAgingBucket(null);
            setApPage(1);
          },
          clearDraftFilter: () => setApPage(1),
        },
      ),
    [datePreset, collectionFilter, debouncedSearch, supplierFilter, agingBucket, applyCollectionFilter],
  );

  const emptyStateContent = useMemo(
    () =>
      getPurchasesEmptyState(
        {
          datePreset,
          collectionFilter,
          searchActive: debouncedSearch.length > 0,
          statusFilter,
          supplierFilter,
        },
        {
          newInvoice: () => setShowNewInvoice(true),
          showToday: () => applyFilterState({
            search: "",
            statusFilter: "all",
            supplierFilter: "all",
            collectionFilter: "all",
            datePreset: "today",
            dateFrom: getSalesDateRange("today").from,
            dateTo: getSalesDateRange("today").to,
          }),
          clearSearch: () => { setSearch(""); setPage(1); },
          clearCollection: () => {
            setCollectionFilter("all");
            setAgingBucket(null);
            setPage(1);
          },
          clearDraftFilter: () => { setStatusFilter("all"); setPage(1); },
        },
      ),
    [datePreset, collectionFilter, debouncedSearch, statusFilter, supplierFilter, applyFilterState],
  );

  const handleTabChange = useCallback(
    (value: string) => {
      setTab(value);
      router.replace(`/purchases?tab=${value}`, { scroll: false });
    },
    [router],
  );

  const { data: invoices, isLoading, isFetching } = useQuery({
    queryKey: queryKeys.purchases.invoices({ page, ...invoiceParams }),
    queryFn: () => purchasesApi.invoices.list({ page, pageSize: 15, ...invoiceParams }),
    enabled: tab === "invoices",
  });

  const {
    data: payablesInvoices,
    isLoading: payablesLoading,
    isFetching: payablesFetching,
  } = useQuery({
    queryKey: queryKeys.purchases.invoices({ apPage, tab: "payables", ...payablesParams }),
    queryFn: () => purchasesApi.invoices.list({ page: apPage, pageSize: 15, ...payablesParams }),
    enabled: tab === "ap-aging",
  });

  const { data: draftCount } = useQuery({
    queryKey: queryKeys.purchases.invoices({ status: 1, count: true }),
    queryFn: () => purchasesApi.invoices.list({ page: 1, pageSize: 1, status: 1 }),
  });

  const { data: suppliersForFilter } = useQuery({
    queryKey: queryKeys.purchases.suppliers({ lookup: true }),
    queryFn: () => purchasesApi.suppliers.list({ page: 1, pageSize: 200 }),
    enabled: tab === "invoices" || tab === "ap-aging",
  });

  const { data: suppliers, isLoading: suppliersLoading } = useQuery({
    queryKey: queryKeys.purchases.suppliers({ page, search: debouncedSupplierSearch }),
    queryFn: () =>
      purchasesApi.suppliers.list({
        page,
        pageSize: 15,
        search: debouncedSupplierSearch || undefined,
      }),
    enabled: tab === "suppliers",
  });

  const { data: allSuppliersBalance } = useQuery({
    queryKey: queryKeys.purchases.suppliers({ balanceSum: true }),
    queryFn: () => purchasesApi.suppliers.list({ page: 1, pageSize: 500 }),
  });

  const { data: report, isLoading: reportLoading } = useQuery({
    queryKey: queryKeys.purchases.report(`${dateFrom}-${dateTo}`),
    queryFn: () => purchasesApi.report({ from: dateFrom, to: dateTo }),
  });

  const { data: apAging, isLoading: apAgingLoading, isError: apAgingError } = useQuery({
    queryKey: queryKeys.purchases.aging(),
    queryFn: () => purchasesApi.apAging(),
  });

  const { data: outstandingCount, isLoading: outstandingLoading } = useQuery({
    queryKey: queryKeys.purchases.invoices({ outstandingOnly: true, count: true }),
    queryFn: () => purchasesApi.invoices.list({ page: 1, pageSize: 1, outstandingOnly: true }),
    select: (d) => d.totalItems,
  });

  const { data: dueTodayCount, isLoading: dueTodayLoading } = useQuery({
    queryKey: queryKeys.purchases.invoices({ dueTodayOnly: true, count: true }),
    queryFn: () => purchasesApi.invoices.list({ page: 1, pageSize: 1, dueTodayOnly: true }),
    select: (d) => d.totalItems,
  });

  const { data: returnInvoice } = useQuery({
    queryKey: queryKeys.purchases.detail(returnInvoiceId ?? 0),
    queryFn: () => purchasesApi.invoices.get(returnInvoiceId!),
    enabled: returnInvoiceId != null,
  });

  const { data: payInvoiceDetail } = useQuery({
    queryKey: queryKeys.purchases.detail(payTarget?.id ?? 0),
    queryFn: () => purchasesApi.invoices.get(payTarget!.id),
    enabled: payTarget != null && payTarget.supplierId <= 0,
  });

  const paySupplierId = payTarget?.supplierId ?? payInvoiceDetail?.supplierId ?? 0;

  const payMutation = useMutation({
    mutationFn: (plan: PurchaseSettlementSubmit) => {
      const invoiceId = payTarget!.id;
      return executePurchaseSettlement((body) => purchasesApi.invoices.pay(invoiceId, body), plan);
    },
    onSuccess: (_data, plan) => {
      toast.success(purchaseSettlementSuccessMessage(plan));
      qc.invalidateQueries({ queryKey: queryKeys.purchases.all });
      setPayTarget(null);
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const bulkPayMutation = useMutation({
    mutationFn: (body: {
      supplierId: number;
      paymentMethodId: number;
      amount: number;
      referenceNumber?: string;
      allocations: { invoiceId: number; amount: number }[];
    }) => purchasesApi.invoices.payBulk(body),
    onSuccess: (r) => {
      toast.success(`تم دفع ${r.invoiceCount} فاتورة — ${r.paymentNumber}`);
      qc.invalidateQueries({ queryKey: queryKeys.purchases.all });
      setBulkPayOpen(false);
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const apBalance = useMemo(
    () => allSuppliersBalance?.items.reduce((s, x) => s + x.balance, 0) ?? 0,
    [allSuppliersBalance],
  );

  const supplierFilterOptions = useMemo(
    () =>
      suppliersForFilter?.items.map((s) => ({
        value: String(s.id),
        label: s.nameAr ?? s.name,
      })) ?? [],
    [suppliersForFilter],
  );

  const invoiceItems = invoices?.items ?? [];
  const payablesItems = payablesInvoices?.items ?? [];
  const activeInvoiceItems = tab === "ap-aging" ? payablesItems : invoiceItems;

  const bulkPaySupplier = useMemo(() => {
    if (supplierFilter === "all") return null;
    const id = Number(supplierFilter);
    const name = supplierFilterOptions.find((o) => o.value === supplierFilter)?.label ?? "";
    return { id, name };
  }, [supplierFilter, supplierFilterOptions]);

  const bulkPayInvoices = useMemo(
    () => (bulkPaySupplier ? activeInvoiceItems.filter((i) => i.balanceDue > 0.01) : []),
    [bulkPaySupplier, activeInvoiceItems],
  );

  const { data: bulkPayAllInvoices } = useQuery({
    queryKey: queryKeys.purchases.invoices({
      supplierId: bulkPaySupplier?.id,
      outstandingOnly: true,
      bulkPay: true,
    }),
    queryFn: () =>
      purchasesApi.invoices.list({
        page: 1,
        pageSize: 100,
        supplierId: bulkPaySupplier!.id,
        outstandingOnly: true,
      }),
    enabled: bulkPayOpen && bulkPaySupplier != null,
  });

  const bulkPayDialogInvoices = bulkPayAllInvoices?.items ?? bulkPayInvoices;

  const handlePrint = useCallback(async (invoiceId: number) => {
    try {
      const detail = await purchasesApi.invoices.get(invoiceId);
      printPurchaseInvoice(detail);
    } catch (e) {
      toast.error(e instanceof Error ? e.message : "فشل الطباعة");
    }
  }, []);

  const navigateQuickView = useCallback(
    (direction: "prev" | "next") => {
      if (quickViewId == null || activeInvoiceItems.length === 0) return;
      const idx = activeInvoiceItems.findIndex((i) => i.id === quickViewId);
      const nextIndex = direction === "next" ? idx + 1 : idx - 1;
      if (nextIndex >= 0 && nextIndex < activeInvoiceItems.length) {
        setQuickViewId(activeInvoiceItems[nextIndex]!.id);
      }
    },
    [quickViewId, activeInvoiceItems],
  );

  const quickViewIndex = quickViewId != null ? activeInvoiceItems.findIndex((i) => i.id === quickViewId) : -1;

  useHotkeys(
    useMemo(
      () => ({
        "/": () => {
          setTab("invoices");
          searchRef.current?.focus();
        },
        Enter: () => {
          if (quickViewId != null) return;
          const first = activeInvoiceItems[0];
          if (first) setQuickViewId(first.id);
        },
        Escape: () => {
          if (quickViewId != null) setQuickViewId(null);
          else if (search) {
            setSearch("");
            if (tab === "ap-aging") setApPage(1);
            else setPage(1);
          }
        },
        "Ctrl+N": () => {
          if (canWritePurchases) setShowNewInvoice(true);
        },
      }),
      [quickViewId, activeInvoiceItems, search, canWritePurchases, tab],
    ),
    tab === "invoices" || tab === "ap-aging",
  );

  const deleteSupplier = useMutation({
    mutationFn: (id: number) => purchasesApi.suppliers.delete(id),
    onSuccess: () => {
      toast.success("تم حذف المورد");
      qc.invalidateQueries({ queryKey: queryKeys.purchases.all });
      setDeleteId(null);
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const invoiceCols: ColumnDef<PurchaseInvoiceListItem>[] = [
    {
      id: "num",
      header: "رقم الفاتورة",
      cell: (r) => (
        <button
          type="button"
          className="text-primary font-medium hover:underline"
          onClick={() => router.push(`/purchases/${r.id}`)}
        >
          {r.invoiceNumber}
        </button>
      ),
    },
    { id: "sup", header: "المورد", cell: (r) => r.supplierName },
    { id: "date", header: "التاريخ", cell: (r) => r.invoiceDate },
    { id: "total", header: "الإجمالي", cell: (r) => formatCurrency(r.grandTotal) },
    {
      id: "paid",
      header: "المدفوع",
      hideOnMobile: true,
      cell: (r) => formatPurchasePaidAmount(r.status, r.paidAmount),
    },
    {
      id: "due",
      header: "المتبقي",
      mobileLabel: "المتبقي",
      cell: (r) => (
        <span
          className={
            purchaseBalanceDueTone(r.status, r.balanceDue) === "due"
              ? "text-amber-700 dark:text-amber-400 font-medium"
              : "text-muted-foreground"
          }
        >
          {formatPurchaseBalanceDue(r.status, r.balanceDue)}
        </span>
      ),
    },
    {
      id: "st",
      header: "الحالة",
      cell: (r) => <PurchaseStatusChip status={r.status} balanceDue={r.balanceDue} />,
    },
    {
      id: "att",
      header: "مرفق",
      hideOnMobile: true,
      cell: (r) =>
        r.attachmentUrl ? (
          <a href={r.attachmentUrl} target="_blank" rel="noreferrer" className="text-primary text-xs">
            عرض
          </a>
        ) : (
          "—"
        ),
    },
    {
      id: "actions",
      header: "",
      cell: (r) => (
        <PurchaseInvoiceRowActions
          invoice={r}
          onPreview={() => setQuickViewId(r.id)}
          onPrint={() => handlePrint(r.id)}
          onPay={
            canWritePurchases && r.balanceDue > 0.01 && r.status !== 5 && r.status !== 1
              ? () => setPayTarget({ id: r.id, balanceDue: r.balanceDue, supplierId: r.supplierId })
              : undefined
          }
          onReturn={
            canWritePurchases && r.status !== 5 && r.status !== 1
              ? () => setReturnInvoiceId(r.id)
              : undefined
          }
        />
      ),
    },
  ];

  const supplierCols: ColumnDef<SupplierListItem>[] = [
    {
      id: "code",
      header: "الرمز",
      cell: (r) => (
        <Link href={`/purchases/suppliers/${r.id}`} className="text-primary hover:underline font-mono text-xs">
          {r.code}
        </Link>
      ),
    },
    {
      id: "name",
      header: "الاسم",
      cell: (r) => (
        <Link href={`/purchases/suppliers/${r.id}`} className="hover:underline font-medium">
          {r.nameAr ?? r.name}
        </Link>
      ),
    },
    { id: "phone", header: "الجوال", hideOnMobile: true, cell: (r) => r.phone ?? "—" },
    {
      id: "bal",
      header: "المستحق",
      cell: (r) => (
        <span className={r.balance > 0 ? "text-amber-700 dark:text-amber-400 font-medium" : ""}>
          {formatCurrency(r.balance)}
        </span>
      ),
    },
    {
      id: "act",
      header: "إجراءات",
      className: "text-end",
      cell: (r) =>
        canWritePurchases ? (
          <div className="flex gap-1 justify-end">
            <Button
              size="sm"
              variant="outline"
              onClick={() => setPurchaseForSupplier({ id: r.id, name: r.nameAr ?? r.name })}
            >
              شراء
            </Button>
            <Button size="icon" variant="ghost" aria-label="تعديل" onClick={() => setEditingSupplier(r)}>
              <Edit className="size-4" />
            </Button>
            <Button size="sm" variant="ghost" className="text-destructive" onClick={() => setDeleteId(r.id)}>
              حذف
            </Button>
          </div>
        ) : (
          <span className="text-muted-foreground text-sm">—</span>
        ),
    },
  ];

  const handleInvoiceSuccess = (id: number) => {
    qc.invalidateQueries({ queryKey: queryKeys.purchases.all });
    router.push(`/purchases/${id}`);
  };

  return (
    <PageShell
      title="المشتريات"
      description="إدارة الموردين وفواتير الشراء والمستحقات"
      actions={
        canWritePurchases ? (
          <Button onClick={() => setShowNewInvoice(true)}>
            <Plus className="size-4" />
            فاتورة شراء جديدة
          </Button>
        ) : undefined
      }
    >
      <StatsGrid columns={4}>
        <button
          type="button"
          className="text-start rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          onClick={showPeriodInvoices}
        >
          <KpiCard
            title="مشتريات الفترة"
            value={formatCurrency(report?.totalPurchases ?? 0)}
            icon={ShoppingBag}
            subtitle={dateFrom && dateTo ? `${dateFrom} — ${dateTo}` : "هذا الشهر"}
            accent="blue"
            loading={reportLoading}
            className="h-full transition-colors hover:border-blue-500/50"
          />
        </button>
        <button
          type="button"
          className="text-start rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          onClick={() => applyCollectionFilter("follow-up", "ap-aging")}
        >
          <KpiCard
            title="مستحق للموردين"
            value={formatCurrency(apAging?.totalOutstanding ?? apBalance)}
            icon={Wallet}
            subtitle={
              outstandingCount != null
                ? `${outstandingCount} فاتورة — اضغط للعرض`
                : apAging
                  ? `${apAging.totalInvoices} فاتورة مفتوحة`
                  : "إجمالي المستحق للموردين"
            }
            accent="amber"
            loading={apAgingLoading || outstandingLoading}
            className="h-full transition-colors hover:border-amber-500/50"
          />
        </button>
        <button
          type="button"
          className="text-start rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          onClick={showPeriodInvoices}
        >
          <KpiCard
            title="فواتير الفترة"
            value={String(report?.totalInvoices ?? 0)}
            icon={FileText}
            accent="violet"
            loading={reportLoading}
            subtitle="اضغط لعرض الفواتير"
            className="h-full transition-colors hover:border-violet-500/50"
          />
        </button>
        <button
          type="button"
          className="text-start rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          onClick={showDraftsFilter}
        >
          <KpiCard
            title="مسودات"
            value={String(draftCount?.totalItems ?? 0)}
            icon={FileClock}
            subtitle="بانتظار المراجعة والترحيل"
            accent="slate"
            className="h-full transition-colors hover:border-slate-500/50"
          />
        </button>
      </StatsGrid>

      <div className="grid grid-cols-2 sm:grid-cols-3 gap-3">
        <button
          type="button"
          className="text-start rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          onClick={() => applyCollectionFilter("due-today", "ap-aging")}
        >
          <KpiCard
            title="مستحقة اليوم"
            value={dueTodayCount ?? 0}
            icon={CalendarClock}
            accent="rose"
            loading={dueTodayLoading}
            subtitle="تاريخ الاستحقاق اليوم"
            className="h-full transition-colors hover:border-rose-500/50"
          />
        </button>
        <button
          type="button"
          className="text-start rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          onClick={() => applyCollectionFilter("overdue", "ap-aging")}
        >
          <KpiCard
            title="متأخرة"
            value={apAging?.overdueCount ?? 0}
            icon={Clock}
            accent="amber"
            loading={apAgingLoading}
            subtitle="تجاوزت الاستحقاق"
            className="h-full transition-colors hover:border-amber-500/50"
          />
        </button>
        <button
          type="button"
          className="text-start rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          onClick={() => {
            setTab("ap-aging");
            router.replace("/purchases?tab=ap-aging", { scroll: false });
          }}
        >
          <KpiCard
            title="أعمار مستحقات الموردين"
            value="→"
            icon={AlertCircle}
            accent="slate"
            subtitle="اضغط للتفاصيل"
            className="h-full transition-colors hover:border-primary/50"
          />
        </button>
      </div>

      <PurchasesReorderSuggestions
        onCreateInvoice={(id, name) => setPurchaseForSupplier({ id, name })}
      />

      <PurchasesPeriodSummary
        report={report}
        isLoading={reportLoading}
        dateFrom={dateFrom}
        dateTo={dateTo}
        onDayClick={drillDownDay}
      />

      <Tabs value={tab} onValueChange={handleTabChange} className="mt-6">
        <TabsList className="flex-wrap h-auto gap-1">
          <TabsTrigger value="invoices">فواتير الشراء</TabsTrigger>
          <TabsTrigger value="orders">أوامر الشراء</TabsTrigger>
          <TabsTrigger value="receipts">الاستلام</TabsTrigger>
          <TabsTrigger value="ap-aging">مستحقات الموردين</TabsTrigger>
          <TabsTrigger value="suppliers">الموردون</TabsTrigger>
        </TabsList>

        <TabsContent value="invoices" className="mt-4 space-y-4">
          <FilterBar>
            <FilterGroup className="flex-1 min-w-[200px]">
              <SearchInput
                ref={searchRef}
                id="purchase-invoice-search"
                value={search}
                onChange={(v) => {
                  setSearch(v);
                  setPage(1);
                }}
                placeholder="بحث برقم الفاتورة أو المورد... (/ للتركيز)"
                aria-label="بحث في فواتير الشراء"
                className="max-w-xs"
              />
              {searchActive && (
                <p className="text-xs text-muted-foreground">
                  البحث يشمل كل الفترات — امسح البحث للعودة لفلتر التاريخ
                </p>
              )}
              {collectionActive && !searchActive && (
                <p className="text-xs text-amber-600 dark:text-amber-500">
                  عرض: {purchaseCollectionFilterLabels[collectionFilter]} — الفواتير المسددة بالكامل لا تظهر.
                </p>
              )}
            </FilterGroup>
            <FilterGroup>
              <SelectFilter
                label="الحالة"
                value={statusFilter}
                allLabel="كل الحالات"
                onChange={(v) => {
                  setStatusFilter(v);
                  if (v !== "all") setCollectionFilter("all");
                  setPage(1);
                }}
                options={[...purchaseStatusFilterOptions]}
              />
              <SelectFilter
                label="المورد"
                value={supplierFilter}
                allLabel="كل الموردين"
                onChange={(v) => {
                  setSupplierFilter(v);
                  setPage(1);
                }}
                options={supplierFilterOptions}
              />
              <PurchaseInvoiceExport
                params={exportParams}
                disabled={isLoading}
                totalItems={invoices?.totalItems}
              />
            </FilterGroup>
          </FilterBar>

          <PurchasesSavedFilters current={currentFilterState} onApply={applyFilterState} />

          <PurchasesCollectionFilters
            collectionFilter={collectionFilter}
            onCollectionFilterChange={(f) => {
              setAgingBucket(null);
              if (f !== "all") setStatusFilter("all");
              setCollectionFilter(f);
              setPage(1);
            }}
            onClearFilters={() => {
              setCollectionFilter("all");
              setAgingBucket(null);
              setPage(1);
            }}
            trailing={
              canWritePurchases && bulkPaySupplier && bulkPayInvoices.length > 0 ? (
                <Button type="button" size="sm" variant="secondary" onClick={() => setBulkPayOpen(true)}>
                  <Wallet className="h-4 w-4 ml-1" />
                  دفع جماعي ({bulkPayInvoices.length})
                </Button>
              ) : undefined
            }
          />

          {!collectionActive && (
            <SalesDatePresets
              preset={datePreset}
              dateFrom={dateFrom}
              dateTo={dateTo}
              onPresetChange={(p) => {
                setDatePreset(p);
                if (p !== "custom") {
                  const { from, to } = getSalesDateRange(p);
                  setDateFrom(from);
                  setDateTo(to);
                }
                setPage(1);
              }}
              onDateFromChange={(v) => {
                setDateFrom(v);
                setPage(1);
              }}
              onDateToChange={(v) => {
                setDateTo(v);
                setPage(1);
              }}
            />
          )}

          <PurchasesKeyboardHints />

          <ContentCard noPadding>
            <DataTable
              columns={invoiceCols}
              data={invoices?.items ?? []}
              getRowId={(r) => r.id}
              isLoading={isLoading}
              onRowClick={(r) => setQuickViewId(r.id)}
              emptyState={
                <EmptyState
                  title={emptyStateContent.title}
                  description={emptyStateContent.description}
                  icon={FileText}
                  action={
                    canWritePurchases && emptyStateContent.action
                      ? emptyStateContent.action
                      : undefined
                  }
                />
              }
            />
            {invoices && (
              <DataTablePagination
                pagination={{
                  page: invoices.page,
                  pageSize: 15,
                  totalItems: invoices.totalItems,
                  totalPages: invoices.totalPages,
                  hasNext: invoices.page < invoices.totalPages,
                  hasPrevious: invoices.page > 1,
                }}
                onPageChange={setPage}
                isFetching={isFetching}
                itemLabel="فاتورة"
              />
            )}
          </ContentCard>
        </TabsContent>

        <TabsContent value="orders" className="mt-4">
          <PurchasesProcurementSection mode="orders" />
        </TabsContent>

        <TabsContent value="receipts" className="mt-4">
          <PurchasesProcurementSection mode="receipts" />
        </TabsContent>

        <TabsContent value="ap-aging" className="mt-4">
          <PurchasesPayablesTab
            apReport={apAging}
            apLoading={apAgingLoading}
            apError={apAgingError}
            invoices={payablesInvoices}
            invoicesLoading={payablesLoading}
            isFetching={payablesFetching}
            search={search}
            onSearchChange={setSearch}
            supplierFilter={supplierFilter}
            onSupplierFilterChange={setSupplierFilter}
            supplierFilterOptions={supplierFilterOptions}
            collectionFilter={collectionFilter}
            onCollectionFilterChange={(f) => applyCollectionFilter(f, "ap-aging")}
            agingBucket={agingBucket}
            onAgingBucketChange={setAgingBucket}
            page={apPage}
            onPageChange={setApPage}
            canWritePurchases={canWritePurchases}
            onPreview={setQuickViewId}
            onPrint={handlePrint}
            onPay={(id, balanceDue, supplierId) => setPayTarget({ id, balanceDue, supplierId })}
            onReturn={setReturnInvoiceId}
            onBulkPay={bulkPaySupplier ? () => setBulkPayOpen(true) : undefined}
            bulkPayCount={bulkPayInvoices.length}
            emptyState={payablesEmptyState}
          />
        </TabsContent>

        <TabsContent value="suppliers" className="mt-4 space-y-4">
          <div className="flex justify-between gap-2 flex-wrap">
            <SearchInput
              value={supplierSearch}
              onChange={(v) => {
                setSupplierSearch(v);
                setPage(1);
              }}
              placeholder="بحث بالاسم أو الرمز أو الجوال..."
              aria-label="بحث في الموردين"
              className="max-w-sm"
            />
            {canWritePurchases && (
              <Button onClick={() => setShowSupplierForm(true)}>
                <Plus className="h-4 w-4 ml-1" />
                مورد جديد
              </Button>
            )}
          </div>
          <ContentCard noPadding>
            <DataTable
              columns={supplierCols}
              data={suppliers?.items ?? []}
              getRowId={(r) => r.id}
              isLoading={suppliersLoading}
              emptyState={
                <EmptyState
                  title={debouncedSupplierSearch ? "لا نتائج للبحث" : "لا يوجد موردون"}
                  description={
                    debouncedSupplierSearch
                      ? "جرّب الاسم أو الرمز أو جزء من رقم الجوال"
                      : undefined
                  }
                  icon={Truck}
                  action={
                    canWritePurchases
                      ? { label: "إضافة مورد", onClick: () => setShowSupplierForm(true) }
                      : undefined
                  }
                />
              }
            />
            {suppliers && (
              <DataTablePagination
                pagination={{
                  page: suppliers.page,
                  pageSize: 15,
                  totalItems: suppliers.totalItems,
                  totalPages: suppliers.totalPages,
                  hasNext: suppliers.page < suppliers.totalPages,
                  hasPrevious: suppliers.page > 1,
                }}
                onPageChange={setPage}
                itemLabel="مورد"
              />
            )}
          </ContentCard>
        </TabsContent>
      </Tabs>

      {canWritePurchases && showNewInvoice && (
        <PurchaseInvoiceFormDialog
          open
          onOpenChange={setShowNewInvoice}
          onSuccess={handleInvoiceSuccess}
        />
      )}

      {canWritePurchases && purchaseForSupplier && (
        <PurchaseInvoiceFormDialog
          open
          onOpenChange={(o) => !o && setPurchaseForSupplier(null)}
          supplierId={purchaseForSupplier.id}
          supplierName={purchaseForSupplier.name}
          onSuccess={handleInvoiceSuccess}
        />
      )}

      {canWritePurchases && (
        <SupplierFormDialog open={showSupplierForm} onOpenChange={setShowSupplierForm} supplier={null} />
      )}

      {canWritePurchases && editingSupplier && (
        <SupplierFormDialog
          open={!!editingSupplier}
          onOpenChange={(o) => !o && setEditingSupplier(null)}
          supplier={editingSupplier}
        />
      )}

      <ConfirmDialog
        open={deleteId !== null}
        onOpenChange={(o) => !o && setDeleteId(null)}
        title="حذف المورد"
        description="هل أنت متأكد من حذف هذا المورد؟"
        destructive
        confirmText="حذف"
        onConfirm={() => deleteId && deleteSupplier.mutate(deleteId)}
        loading={deleteSupplier.isPending}
      />

      <PurchaseInvoiceQuickView
        invoiceId={quickViewId}
        open={quickViewId != null}
        onOpenChange={(open) => !open && setQuickViewId(null)}
        onPrint={handlePrint}
        onPay={(id, balanceDue, supplierId) => {
          setQuickViewId(null);
          setPayTarget({ id, balanceDue, supplierId });
        }}
        onReturn={(id) => {
          setQuickViewId(null);
          setReturnInvoiceId(id);
        }}
        onNavigate={navigateQuickView}
        hasPrev={quickViewIndex > 0}
        hasNext={quickViewIndex >= 0 && quickViewIndex < activeInvoiceItems.length - 1}
      />

      {payTarget && (
        <RecordPurchasePaymentDialog
          open
          onOpenChange={(o) => !o && setPayTarget(null)}
          supplierId={paySupplierId}
          balanceDue={payTarget.balanceDue}
          onConfirm={(body) => payMutation.mutate(body)}
          loading={payMutation.isPending}
        />
      )}

      {bulkPaySupplier && (
        <BulkPurchasePaymentDialog
          open={bulkPayOpen}
          onOpenChange={setBulkPayOpen}
          supplierId={bulkPaySupplier.id}
          supplierName={bulkPaySupplier.name}
          invoices={bulkPayDialogInvoices}
          onConfirm={(body) => bulkPayMutation.mutate(body)}
          loading={bulkPayMutation.isPending}
        />
      )}

      {returnInvoice && (
        <PurchaseReturnDialog
          invoice={returnInvoice}
          open={returnInvoiceId != null}
          onOpenChange={(o) => !o && setReturnInvoiceId(null)}
          onSuccess={() => {
            qc.invalidateQueries({ queryKey: queryKeys.purchases.all });
            setReturnInvoiceId(null);
          }}
        />
      )}
    </PageShell>
  );
}
