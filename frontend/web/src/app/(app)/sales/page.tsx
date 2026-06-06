"use client";

import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { useRouter } from "next/navigation";
import Link from "next/link";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  Receipt,
  CreditCard,
  TrendingUp,
  AlertCircle,
  ShoppingCart,
  CalendarClock,
  Clock,
  PauseCircle,
  X,
} from "lucide-react";
import { toast } from "sonner";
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
  KpiCard,
  StatsGrid,
  type ColumnDef,
} from "@/components/shared";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import {
  salesApi,
  invoiceTypeLabels,
  bnplSettlementStatusLabels,
  type SalesInvoiceListItem,
  type SalesPaymentListItem,
  type SalesReturnListItem,
  type BnplSettlementListItem,
} from "@/lib/api/sales";
import { posApi, type PosReceipt } from "@/lib/api/pos";
import { queryKeys } from "@/lib/query/keys";
import { useDebounce } from "@/hooks/use-debounce";
import { useHotkeys } from "@/hooks/use-hotkeys";
import { formatCurrency } from "@/lib/utils";
import { SalesInvoiceStatusChip } from "@/components/sales/sales-invoice-status-chip";
import { SalesDatePresets } from "@/components/sales/sales-date-presets";
import { SalesInvoiceQuickView } from "@/components/sales/sales-invoice-quick-view";
import { SalesInvoiceRowActions } from "@/components/sales/sales-invoice-row-actions";
import { RecordPaymentDialog } from "@/components/sales/record-payment-dialog";
import { SalesReturnDialog } from "@/components/sales/sales-return-dialog";
import { SalesPeriodSummary } from "@/components/sales/sales-period-summary";
import { SalesSavedFilters } from "@/components/sales/sales-saved-filters";
import { SalesInvoiceExport } from "@/components/sales/sales-invoice-export";
import { SalesPaymentExport } from "@/components/sales/sales-payment-export";
import { SalesKeyboardHints } from "@/components/sales/sales-keyboard-hints";
import { SalesReceivablesAging, getAgingBucketFilter } from "@/components/sales/sales-receivables-aging";
import { SalesReturnQuickView } from "@/components/sales/sales-return-quick-view";
import { SettleBnplDialog } from "@/components/sales/settle-bnpl-dialog";
import { ReceiptPrint, printReceipt } from "@/components/pos/receipt-print";
import { getSalesDateRange, todayIso, type SalesDatePreset } from "@/lib/sales/date-presets";
import { getSalesEmptyState } from "@/lib/sales/empty-state";
import type { SalesFilterState } from "@/lib/sales/saved-filters";
import {
  collectionToApiParams,
  isCollectionActive,
  salesCollectionFilterLabels,
  type SalesCollectionFilter,
} from "@/lib/sales/collection-filter";
import { isInvoiceOverdue } from "@/lib/sales/invoice-overdue";
import { formatReturnReason } from "@/lib/sales/return-reasons";
import { readSalesUrlState, writeSalesUrlState } from "@/lib/sales/url-filters";

const initialRange = getSalesDateRange("month");

export default function SalesPage() {
  const router = useRouter();
  const qc = useQueryClient();
  const searchRef = useRef<HTMLInputElement>(null);
  const paymentSearchRef = useRef<HTMLInputElement>(null);
  const returnSearchRef = useRef<HTMLInputElement>(null);
  const [tab, setTab] = useState("invoices");
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const [statusFilter, setStatusFilter] = useState("all");
  const [typeFilter, setTypeFilter] = useState("all");
  const [collectionFilter, setCollectionFilter] = useState<SalesCollectionFilter>("all");
  const [datePreset, setDatePreset] = useState<SalesDatePreset>("month");
  const [dateFrom, setDateFrom] = useState(initialRange.from);
  const [dateTo, setDateTo] = useState(initialRange.to);
  const [customerIdFilter, setCustomerIdFilter] = useState<number | undefined>();
  const [vehicleIdFilter, setVehicleIdFilter] = useState<number | undefined>();
  const [activeRowIndex, setActiveRowIndex] = useState(0);

  const [paymentSearch, setPaymentSearch] = useState("");
  const [paymentMethodFilter, setPaymentMethodFilter] = useState("all");
  const [invoicePaymentMethodFilter, setInvoicePaymentMethodFilter] = useState("all");
  const [paymentDateFrom, setPaymentDateFrom] = useState("");
  const [paymentDateTo, setPaymentDateTo] = useState("");

  const [returnSearch, setReturnSearch] = useState("");
  const [returnDateFrom, setReturnDateFrom] = useState(initialRange.from);
  const [returnDateTo, setReturnDateTo] = useState(initialRange.to);
  const [bnplStatusFilter, setBnplStatusFilter] = useState("pending");
  const [settleTarget, setSettleTarget] = useState<BnplSettlementListItem | null>(null);

  const [quickViewId, setQuickViewId] = useState<number | null>(null);
  const [returnQuickViewId, setReturnQuickViewId] = useState<number | null>(null);
  const [payTarget, setPayTarget] = useState<{ id: number; balanceDue: number } | null>(null);
  const [returnInvoiceId, setReturnInvoiceId] = useState<number | null>(null);
  const [receipt, setReceipt] = useState<PosReceipt | null>(null);

  const debouncedSearch = useDebounce(search);
  const debouncedPaymentSearch = useDebounce(paymentSearch);
  const debouncedReturnSearch = useDebounce(returnSearch);
  const searchActive = search.trim().length >= 2;
  const collectionActive = isCollectionActive(collectionFilter);

  const today = todayIso();
  const reportTo = dateTo || today;
  const reportFrom = dateFrom || initialRange.from;
  const showPeriodSummary = tab === "invoices" && !searchActive && !collectionActive && !customerIdFilter && !vehicleIdFilter;
  const showAging = tab === "invoices" && !searchActive;

  useEffect(() => {
    const url = readSalesUrlState();
    if (url.tab) setTab(url.tab);
    if (url.collectionFilter) setCollectionFilter(url.collectionFilter);
    if (url.statusFilter) setStatusFilter(url.statusFilter);
    if (url.typeFilter) setTypeFilter(url.typeFilter);
    if (url.datePreset) setDatePreset(url.datePreset);
    if (url.dateFrom) setDateFrom(url.dateFrom);
    if (url.dateTo) setDateTo(url.dateTo);
    if (url.search) setSearch(url.search);
    if (url.customerId) {
      setCustomerIdFilter(url.customerId);
      setTab("invoices");
    }
    if (url.vehicleId) {
      setVehicleIdFilter(url.vehicleId);
      setTab("invoices");
    }
  }, []);

  useEffect(() => {
    writeSalesUrlState({
      tab,
      collectionFilter,
      statusFilter,
      typeFilter,
      datePreset,
      dateFrom,
      dateTo,
      search,
      customerId: customerIdFilter,
      vehicleId: vehicleIdFilter,
    });
  }, [
    tab,
    collectionFilter,
    statusFilter,
    typeFilter,
    datePreset,
    dateFrom,
    dateTo,
    search,
    customerIdFilter,
    vehicleIdFilter,
  ]);

  useEffect(() => {
    setPage(1);
    setActiveRowIndex(0);
  }, [
    tab,
    debouncedSearch,
    debouncedPaymentSearch,
    debouncedReturnSearch,
    statusFilter,
    typeFilter,
    collectionFilter,
    dateFrom,
    dateTo,
    paymentMethodFilter,
    invoicePaymentMethodFilter,
    paymentDateFrom,
    paymentDateTo,
    returnDateFrom,
    returnDateTo,
    customerIdFilter,
    vehicleIdFilter,
  ]);

  const collectionParams = useMemo(
    () => collectionToApiParams(collectionFilter),
    [collectionFilter],
  );

  const invoiceListParams = useMemo(
    () => ({
      page,
      pageSize: 15,
      search: debouncedSearch || undefined,
      status: statusFilter !== "all" ? Number(statusFilter) : undefined,
      invoiceType: typeFilter !== "all" ? Number(typeFilter) : undefined,
      customerId: customerIdFilter,
      vehicleId: vehicleIdFilter,
      paymentMethodId:
        invoicePaymentMethodFilter !== "all" ? Number(invoicePaymentMethodFilter) : undefined,
      ...collectionParams,
      dateFrom: searchActive || collectionActive ? undefined : dateFrom || undefined,
      dateTo: searchActive || collectionActive ? undefined : dateTo || undefined,
    }),
    [
      page,
      debouncedSearch,
      statusFilter,
      typeFilter,
      customerIdFilter,
      vehicleIdFilter,
      invoicePaymentMethodFilter,
      collectionParams,
      searchActive,
      collectionActive,
      dateFrom,
      dateTo,
    ],
  );

  const { data: todayReport, isLoading: todayKpiLoading } = useQuery({
    queryKey: queryKeys.sales.dailyReport(today, today),
    queryFn: () => salesApi.dailyReport({ from: today, to: today }),
  });

  const { data: periodReport, isLoading: periodReportLoading } = useQuery({
    queryKey: queryKeys.sales.dailyReport(reportFrom, reportTo),
    queryFn: () => salesApi.dailyReport({ from: reportFrom, to: reportTo }),
    enabled: showPeriodSummary,
  });

  const { data: aging, isLoading: agingLoading } = useQuery({
    queryKey: queryKeys.sales.aging(),
    queryFn: () => salesApi.receivablesAging(),
    enabled: showAging,
  });

  const { data: outstandingCount, isLoading: outstandingLoading } = useQuery({
    queryKey: ["sales", "kpi", "outstanding"],
    queryFn: async () => {
      const report = await salesApi.receivablesAging();
      return report.totalInvoices;
    },
  });

  const outstandingAmount = aging?.totalOutstanding;

  const { data: overdueCount, isLoading: overdueLoading } = useQuery({
    queryKey: ["sales", "kpi", "overdue"],
    queryFn: async () => {
      const report = await salesApi.receivablesAging();
      return report.overdueCount;
    },
  });

  const { data: dueTodayCount, isLoading: dueTodayLoading } = useQuery({
    queryKey: ["sales", "kpi", "due-today"],
    queryFn: () => salesApi.listInvoices({ page: 1, pageSize: 1, dueTodayOnly: true }),
    select: (d) => d.totalItems,
  });

  const { data: posHolds = [], isLoading: holdsLoading } = useQuery({
    queryKey: queryKeys.pos.holds,
    queryFn: () => posApi.holds(),
  });
  const holdsCount = posHolds.length;
  const holdsTotal = useMemo(
    () => posHolds.reduce((sum, h) => sum + h.grandTotal, 0),
    [posHolds],
  );

  const { data: paymentMethods = [] } = useQuery({
    queryKey: queryKeys.pos.paymentMethods,
    queryFn: () => posApi.paymentMethods(),
    enabled: tab === "payments" || tab === "invoices",
  });

  const { data: invoices, isLoading } = useQuery({
    queryKey: queryKeys.sales.invoices({
      page,
      search: debouncedSearch,
      status: statusFilter,
      type: typeFilter,
      collectionFilter,
      customerId: customerIdFilter,
      vehicleId: vehicleIdFilter,
      paymentMethod: invoicePaymentMethodFilter,
      dateFrom,
      dateTo,
    }),
    queryFn: () => salesApi.listInvoices(invoiceListParams),
    enabled: tab === "invoices",
  });

  const exportParams = useMemo(() => {
    const { page: _p, pageSize: _s, ...rest } = invoiceListParams;
    return rest;
  }, [invoiceListParams]);

  const paymentListParams = useMemo(
    () => ({
      page,
      pageSize: 15,
      search: debouncedPaymentSearch || undefined,
      paymentMethodId: paymentMethodFilter !== "all" ? Number(paymentMethodFilter) : undefined,
      dateFrom: paymentDateFrom || undefined,
      dateTo: paymentDateTo || undefined,
    }),
    [page, debouncedPaymentSearch, paymentMethodFilter, paymentDateFrom, paymentDateTo],
  );

  const { data: payments, isLoading: paymentsLoading } = useQuery({
    queryKey: queryKeys.sales.payments({
      page,
      search: debouncedPaymentSearch,
      paymentMethodId: paymentMethodFilter,
      dateFrom: paymentDateFrom,
      dateTo: paymentDateTo,
    }),
    queryFn: () => salesApi.listPayments(paymentListParams),
    enabled: tab === "payments",
  });

  const paymentExportParams = useMemo(() => {
    const { page: _p, pageSize: _s, ...rest } = paymentListParams;
    return rest;
  }, [paymentListParams]);

  const returnListParams = useMemo(
    () => ({
      page,
      pageSize: 15,
      search: debouncedReturnSearch || undefined,
      dateFrom: returnDateFrom || undefined,
      dateTo: returnDateTo || undefined,
    }),
    [page, debouncedReturnSearch, returnDateFrom, returnDateTo],
  );

  const { data: returns, isLoading: returnsLoading } = useQuery({
    queryKey: queryKeys.sales.returns({
      page,
      search: debouncedReturnSearch,
      dateFrom: returnDateFrom,
      dateTo: returnDateTo,
    }),
    queryFn: () => salesApi.listReturns(returnListParams),
    enabled: tab === "returns",
  });

  const bnplListParams = useMemo(
    () => ({
      page,
      pageSize: 15,
      status: bnplStatusFilter === "all" ? undefined : bnplStatusFilter === "pending" ? 1 : 2,
    }),
    [page, bnplStatusFilter],
  );

  const { data: bnplSettlements, isLoading: bnplLoading } = useQuery({
    queryKey: queryKeys.sales.bnplSettlements({ page, status: bnplStatusFilter }),
    queryFn: () => salesApi.listBnplSettlements(bnplListParams),
    enabled: tab === "bnpl",
  });

  const { data: returnInvoice } = useQuery({
    queryKey: queryKeys.sales.detail(returnInvoiceId ?? 0),
    queryFn: () => salesApi.getInvoice(returnInvoiceId!),
    enabled: returnInvoiceId != null,
  });

  const printMutation = useMutation({
    mutationFn: (id: number) => salesApi.printInvoice(id),
    onSuccess: (r) => {
      setReceipt(r);
      setTimeout(() => printReceipt(), 300);
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const todayRow = todayReport?.rows.find((r) => r.date === today) ?? todayReport?.rows[0];
  const todayPosCount = todayRow?.posCount ?? 0;
  const invoiceItems = invoices?.items ?? [];
  const activeInvoice = invoiceItems[activeRowIndex];

  const showTodayInvoices = () => {
    setTab("invoices");
    setCollectionFilter("all");
    setStatusFilter("all");
    setTypeFilter("all");
    setSearch("");
    setCustomerIdFilter(undefined);
    setVehicleIdFilter(undefined);
    setPage(1);
    const { from, to } = getSalesDateRange("today");
    setDatePreset("today");
    setDateFrom(from);
    setDateTo(to);
  };

  const showPosToday = () => {
    setTab("invoices");
    setCollectionFilter("all");
    setStatusFilter("all");
    setSearch("");
    setCustomerIdFilter(undefined);
    setVehicleIdFilter(undefined);
    setPage(1);
    const { from, to } = getSalesDateRange("today");
    setDatePreset("today");
    setDateFrom(from);
    setDateTo(to);
    setTypeFilter("2");
  };

  const drillDownDay = (date: string) => {
    setTab("invoices");
    setCollectionFilter("all");
    setStatusFilter("all");
    setTypeFilter("all");
    setSearch("");
    setCustomerIdFilter(undefined);
    setVehicleIdFilter(undefined);
    setPage(1);
    setDatePreset("custom");
    setDateFrom(date);
    setDateTo(date);
  };

  const applyAgingBucket = (bucketKey: string) => {
    setTab("invoices");
    setSearch("");
    setStatusFilter("all");
    setTypeFilter("all");
    setCustomerIdFilter(undefined);
    setVehicleIdFilter(undefined);
    setPage(1);
    setDatePreset("month");
    const { from, to } = getSalesDateRange("month");
    setDateFrom(from);
    setDateTo(to);
    applyCollectionFilter(getAgingBucketFilter(bucketKey));
  };

  const applyCollectionFilter = (filter: SalesCollectionFilter) => {
    setTab("invoices");
    setCollectionFilter(filter);
    if (filter !== "all") setStatusFilter("all");
  };

  const applyFilterState = (state: SalesFilterState) => {
    setTab("invoices");
    setSearch(state.search);
    setStatusFilter(state.statusFilter);
    setTypeFilter(state.typeFilter);
    setCollectionFilter(state.collectionFilter);
    setDatePreset(state.datePreset);
    setDateFrom(state.dateFrom);
    setDateTo(state.dateTo);
    setCustomerIdFilter(undefined);
    setVehicleIdFilter(undefined);
  };

  const currentFilterState: SalesFilterState = {
    search,
    statusFilter,
    typeFilter,
    collectionFilter,
    datePreset,
    dateFrom,
    dateTo,
  };

  const clearEntityFilters = () => {
    setCustomerIdFilter(undefined);
    setVehicleIdFilter(undefined);
    router.replace("/sales");
  };

  const invalidateSales = () => {
    qc.invalidateQueries({ queryKey: queryKeys.sales.all });
    qc.invalidateQueries({ queryKey: ["sales", "kpi"] });
  };

  const handlePrint = (id: number) => printMutation.mutate(id);
  const handlePay = (id: number, balanceDue: number) => setPayTarget({ id, balanceDue });
  const handleReturn = (id: number) => setReturnInvoiceId(id);
  const handlePreview = (id: number) => {
    setQuickViewId(id);
    const idx = invoiceItems.findIndex((i) => i.id === id);
    if (idx >= 0) setActiveRowIndex(idx);
  };

  const navigateQuickView = useCallback(
    (direction: "prev" | "next") => {
      if (invoiceItems.length === 0) return;
      const nextIndex =
        direction === "next"
          ? Math.min(activeRowIndex + 1, invoiceItems.length - 1)
          : Math.max(activeRowIndex - 1, 0);
      setActiveRowIndex(nextIndex);
      setQuickViewId(invoiceItems[nextIndex].id);
    },
    [activeRowIndex, invoiceItems],
  );

  const dialogsOpen =
    quickViewId != null || payTarget != null || returnInvoiceId != null || returnQuickViewId != null;

  useHotkeys(
    {
      "/": () => {
        if (tab === "payments") paymentSearchRef.current?.focus();
        else if (tab === "returns") returnSearchRef.current?.focus();
        else searchRef.current?.focus();
      },
      ArrowDown: () => {
        if (tab !== "invoices" || invoiceItems.length === 0) return;
        setActiveRowIndex((i) => Math.min(i + 1, invoiceItems.length - 1));
      },
      ArrowUp: () => {
        if (tab !== "invoices" || invoiceItems.length === 0) return;
        setActiveRowIndex((i) => Math.max(i - 1, 0));
      },
      Enter: () => {
        if (tab === "invoices") {
          if (dialogsOpen || isLoading) return;
          const target = activeInvoice ?? invoiceItems[0];
          if (target) handlePreview(target.id);
        }
      },
      N: () => {
        if (quickViewId != null) navigateQuickView("next");
      },
      P: () => {
        if (quickViewId != null) navigateQuickView("prev");
      },
      "Shift+P": () => {
        if (quickViewId != null) handlePrint(quickViewId);
      },
      R: () => {
        if (quickViewId != null) handleReturn(quickViewId);
      },
      Escape: () => {
        if (returnQuickViewId != null) setReturnQuickViewId(null);
        else if (quickViewId != null) setQuickViewId(null);
        else if (search) setSearch("");
      },
    },
    true,
  );

  const emptyStateContent = getSalesEmptyState(
    {
      datePreset,
      collectionFilter,
      searchActive,
      typeFilter,
      customerId: customerIdFilter,
      vehicleId: vehicleIdFilter,
    },
    {
      openPos: () => router.push("/pos"),
      openWorkshop: () => router.push("/workshop"),
      showToday: showTodayInvoices,
      clearSearch: () => setSearch(""),
      clearCollection: () => setCollectionFilter("all"),
      clearEntityFilter: clearEntityFilters,
    },
  );

  const invoiceColumns: ColumnDef<SalesInvoiceListItem>[] = [
    {
      id: "number",
      header: "الفاتورة",
      mobileLabel: "الفاتورة",
      cell: (row) => (
        <div className="min-w-0">
          <p className="font-medium text-primary">{row.invoiceNumber}</p>
          <Badge variant="outline" className="text-[10px] mt-0.5 font-normal">
            {invoiceTypeLabels[row.invoiceType] ?? row.invoiceType}
          </Badge>
        </div>
      ),
    },
    {
      id: "date",
      header: "التاريخ",
      cell: (row) => (
        <div>
          <p>{row.invoiceDate}</p>
          {row.dueDate && row.balanceDue > 0.01 && (
            <p className="text-xs text-muted-foreground">استحقاق {row.dueDate}</p>
          )}
        </div>
      ),
    },
    {
      id: "customer",
      header: "العميل · المركبة",
      mobileLabel: "العميل",
      cell: (row) => (
        <div className="min-w-0 max-w-[200px]">
          <p className="truncate">{row.customerName ?? "—"}</p>
          {row.vehiclePlate && (
            <p className="text-xs text-muted-foreground truncate">{row.vehiclePlate}</p>
          )}
        </div>
      ),
    },
    {
      id: "total",
      header: "المبلغ",
      cell: (row) => (
        <div className="tabular-nums">
          <p className="font-medium">{formatCurrency(row.grandTotal)}</p>
          {row.paidAmount > 0.01 && row.balanceDue > 0.01 && (
            <p className="text-xs text-muted-foreground">
              مدفوع {formatCurrency(row.paidAmount)}
            </p>
          )}
          {row.balanceDue > 0.01 && (
            <p className="text-xs text-amber-600 dark:text-amber-500">
              متبقي {formatCurrency(row.balanceDue)}
            </p>
          )}
        </div>
      ),
    },
    {
      id: "payment",
      header: "طريقة الدفع",
      mobileLabel: "الدفع",
      cell: (row) =>
        row.paymentMethodsSummary ? (
          <Badge variant="secondary" className="font-normal text-xs whitespace-normal">
            {row.paymentMethodsSummary}
          </Badge>
        ) : (
          <span className="text-muted-foreground text-sm">—</span>
        ),
    },
    {
      id: "status",
      header: "الحالة",
      cell: (row) => <SalesInvoiceStatusChip invoice={row} />,
    },
    {
      id: "actions",
      header: "",
      cell: (row) => (
        <SalesInvoiceRowActions
          invoice={row}
          onPreview={() => handlePreview(row.id)}
          onPrint={() => handlePrint(row.id)}
          onPay={() => handlePay(row.id, row.balanceDue)}
          onReturn={() => handleReturn(row.id)}
        />
      ),
    },
  ];

  const paymentColumns: ColumnDef<SalesPaymentListItem>[] = [
    { id: "num", header: "رقم الدفع", cell: (r) => r.paymentNumber },
    { id: "date", header: "التاريخ", cell: (r) => r.paymentDate },
    { id: "cust", header: "العميل", cell: (r) => r.customerName ?? "—" },
    {
      id: "invoice",
      header: "الفاتورة",
      cell: (r) =>
        r.invoiceId ? (
          <Link
            href={`/sales/${r.invoiceId}`}
            className="text-primary hover:underline text-sm"
            onClick={(e) => e.stopPropagation()}
          >
            {r.invoiceNumber ?? `#${r.invoiceId}`}
          </Link>
        ) : (
          "—"
        ),
    },
    { id: "method", header: "الطريقة", cell: (r) => r.methodName },
    { id: "amt", header: "المبلغ", cell: (r) => formatCurrency(r.amount) },
  ];

  const returnColumns: ColumnDef<SalesReturnListItem>[] = [
    {
      id: "num",
      header: "المرتجع",
      cell: (r) => <p className="font-medium text-primary">{r.returnNumber}</p>,
    },
    { id: "date", header: "التاريخ", cell: (r) => r.returnDate },
    {
      id: "invoice",
      header: "الفاتورة",
      cell: (r) => (
        <Link
          href={`/sales/${r.originalInvoiceId}`}
          className="text-primary hover:underline text-sm"
          onClick={(e) => e.stopPropagation()}
        >
          {r.originalInvoiceNumber}
        </Link>
      ),
    },
    { id: "cust", header: "العميل", cell: (r) => r.customerName ?? "—" },
    {
      id: "reason",
      header: "السبب",
      cell: (r) => formatReturnReason(r.reason) ?? "—",
    },
    {
      id: "amt",
      header: "المبلغ",
      cell: (r) => <span className="text-destructive tabular-nums">{formatCurrency(r.grandTotal)}</span>,
    },
  ];

  const bnplColumns: ColumnDef<BnplSettlementListItem>[] = [
    { id: "num", header: "رقم التسوية", cell: (r) => r.settlementNumber },
    {
      id: "platform",
      header: "المنصة",
      cell: (r) => (
        <Badge variant="outline" className="border-violet-300 text-violet-700 dark:text-violet-300">
          {r.methodNameAr ?? r.methodName}
        </Badge>
      ),
    },
    { id: "ref", header: "مرجع المنصة", cell: (r) => r.platformReference },
    {
      id: "invoice",
      header: "الفاتورة",
      cell: (r) => (
        <Link href={`/sales/${r.salesInvoiceId}`} className="text-primary hover:underline text-sm">
          {r.invoiceNumber}
        </Link>
      ),
    },
    { id: "cust", header: "العميل", cell: (r) => r.customerName ?? "—" },
    { id: "amt", header: "المبلغ", cell: (r) => formatCurrency(r.amount) },
    { id: "expected", header: "متوقع التسوية", cell: (r) => r.expectedSettlementDate },
    {
      id: "status",
      header: "الحالة",
      cell: (r) => (
        <Badge variant={r.status === 1 ? "secondary" : "default"}>
          {bnplSettlementStatusLabels[r.status] ?? r.status}
        </Badge>
      ),
    },
    {
      id: "actions",
      header: "",
      cell: (r) =>
        r.status === 1 ? (
          <Button size="sm" variant="outline" onClick={() => setSettleTarget(r)}>
            تسوية
          </Button>
        ) : (
          r.settledDate ?? "—"
        ),
    },
  ];

  return (
    <PageShell
      title="المبيعات"
      description="متابعة الفواتير والمدفوعات — البيع السريع من نقطة البيع"
      actions={
        <Button asChild size="lg" className="gap-2">
          <Link href="/pos">
            <ShoppingCart className="h-4 w-4" />
            نقطة البيع
          </Link>
        </Button>
      }
    >
      <StatsGrid columns={5}>
        <button
          type="button"
          className="text-start rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          onClick={() => router.push("/pos")}
        >
          <KpiCard
            title="فواتير معلّقة"
            value={holdsCount}
            icon={PauseCircle}
            accent="slate"
            loading={holdsLoading}
            subtitle={
              holdsCount > 0
                ? `${formatCurrency(holdsTotal)} — استئناف من نقطة البيع`
                : "لا توجد فواتير معلّقة في POS"
            }
            className="h-full transition-colors hover:border-primary/50"
          />
        </button>
        <button
          type="button"
          className="text-start rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          onClick={showTodayInvoices}
        >
          <KpiCard
            title="مبيعات اليوم"
            value={formatCurrency(todayReport?.totalNet ?? todayRow?.netSales ?? 0)}
            icon={TrendingUp}
            accent="blue"
            loading={todayKpiLoading}
            subtitle="اضغط لعرض فواتير اليوم"
            className="h-full transition-colors hover:border-blue-500/50"
          />
        </button>
        <button
          type="button"
          className="text-start rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          onClick={showTodayInvoices}
        >
          <KpiCard
            title="فواتير اليوم"
            value={todayReport?.totalInvoices ?? todayRow?.invoiceCount ?? 0}
            icon={Receipt}
            accent="emerald"
            loading={todayKpiLoading}
            subtitle="اضغط لعرض فواتير اليوم"
            className="h-full transition-colors hover:border-emerald-500/50"
          />
        </button>
        <button
          type="button"
          className="text-start rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          onClick={() => applyCollectionFilter("follow-up")}
        >
          <KpiCard
            title="مستحقّة الدفع"
            value={outstandingCount ?? 0}
            icon={AlertCircle}
            accent="amber"
            loading={outstandingLoading}
            subtitle={
              outstandingAmount != null
                ? `${formatCurrency(outstandingAmount)} — اضغط للعرض`
                : "كل الفترات — اضغط للعرض"
            }
            className="h-full transition-colors hover:border-amber-500/50"
          />
        </button>
        <button
          type="button"
          className="text-start rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          onClick={() => applyCollectionFilter("due-today")}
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
      </StatsGrid>

      <div className="grid grid-cols-2 sm:grid-cols-4 gap-3">
        <KpiCard title="POS اليوم" value={todayPosCount} icon={CreditCard} accent="violet" loading={todayKpiLoading} />
        <button type="button" className="text-start" onClick={showPosToday}>
          <KpiCard
            title="فلتر POS اليوم"
            value="→"
            icon={ShoppingCart}
            accent="violet"
            subtitle="اضغط للتطبيق"
            className="h-full transition-colors hover:border-violet-500/50"
          />
        </button>
        <button type="button" className="text-start" onClick={() => applyCollectionFilter("overdue")}>
          <KpiCard
            title="متأخرة"
            value={overdueCount ?? 0}
            icon={Clock}
            accent="amber"
            loading={overdueLoading}
            subtitle="تجاوزت الاستحقاق"
            className="h-full transition-colors hover:border-amber-500/50"
          />
        </button>
      </div>

      {showAging && (
        <SalesReceivablesAging
          report={aging}
          isLoading={agingLoading}
          onBucketClick={applyAgingBucket}
        />
      )}

      {showPeriodSummary && (
        <SalesPeriodSummary
          report={periodReport}
          isLoading={periodReportLoading}
          dateFrom={reportFrom}
          dateTo={reportTo}
          onDayClick={drillDownDay}
        />
      )}

      <Tabs value={tab} onValueChange={setTab} className="mt-6">
        <TabsList>
          <TabsTrigger value="invoices">الفواتير</TabsTrigger>
          <TabsTrigger value="payments">المدفوعات</TabsTrigger>
          <TabsTrigger value="returns">المرتجعات</TabsTrigger>
          <TabsTrigger value="bnpl">تابي / تمارا</TabsTrigger>
        </TabsList>

        <TabsContent value="invoices" className="mt-4 space-y-4">
          {(customerIdFilter || vehicleIdFilter) && (
            <div className="flex items-center justify-between gap-2 rounded-lg border bg-muted/30 px-3 py-2 text-sm">
              <span>
                {customerIdFilter && `فلتر: عميل #${customerIdFilter}`}
                {vehicleIdFilter && `فلتر: مركبة #${vehicleIdFilter}`}
              </span>
              <Button type="button" variant="ghost" size="sm" onClick={clearEntityFilters}>
                <X className="h-4 w-4 ml-1" />
                إزالة
              </Button>
            </div>
          )}

          <FilterBar>
            <FilterGroup className="flex-1 min-w-[200px]">
              <SearchInput
                ref={searchRef}
                id="sales-invoice-search"
                value={search}
                onChange={setSearch}
                placeholder="بحث: رقم فاتورة، عميل، لوحة... (/ للتركيز)"
                aria-label="بحث في الفواتير"
              />
              {searchActive && (
                <p className="text-xs text-muted-foreground">
                  البحث يشمل كل الفترات — امسح البحث للعودة لفلتر التاريخ
                </p>
              )}
              {collectionActive && !searchActive && (
                <p className="text-xs text-amber-600 dark:text-amber-500">
                  عرض: {salesCollectionFilterLabels[collectionFilter]} — الفواتير المدفوعة بالكامل لا تظهر.
                </p>
              )}
            </FilterGroup>
            <SelectFilter
              label="الحالة"
              value={statusFilter}
              onChange={(v) => {
                setStatusFilter(v);
                if (v !== "all") setCollectionFilter("all");
              }}
              options={[
                { value: "2", label: "مُرحّلة" },
                { value: "3", label: "جزئي" },
                { value: "4", label: "مدفوعة" },
                { value: "5", label: "ملغاة" },
                { value: "6", label: "مُرجعة" },
              ]}
            />
            <SelectFilter
              label="النوع"
              value={typeFilter}
              onChange={setTypeFilter}
              options={[
                { value: "2", label: "نقطة بيع" },
                { value: "1", label: "قياسية" },
                { value: "3", label: "أمر خدمة" },
              ]}
            />
            <SelectFilter
              label="طريقة الدفع"
              value={invoicePaymentMethodFilter}
              onChange={setInvoicePaymentMethodFilter}
              options={paymentMethods.map((m) => ({
                value: String(m.id),
                label: m.nameAr ?? m.name,
              }))}
            />
            <SalesInvoiceExport
              params={exportParams}
              disabled={isLoading}
              totalItems={invoices?.totalItems}
            />
          </FilterBar>

          <SalesSavedFilters current={currentFilterState} onApply={applyFilterState} />

          <div className="flex flex-wrap gap-2">
            {(["follow-up", "overdue", "due-today"] as SalesCollectionFilter[]).map((f) => (
              <Button
                key={f}
                type="button"
                size="sm"
                variant={collectionFilter === f ? "default" : "outline"}
                onClick={() => applyCollectionFilter(collectionFilter === f ? "all" : f)}
              >
                {salesCollectionFilterLabels[f]}
              </Button>
            ))}
            {collectionFilter !== "all" && (
              <Button type="button" size="sm" variant="ghost" onClick={() => setCollectionFilter("all")}>
                إلغاء الفلتر
              </Button>
            )}
          </div>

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
              }}
              onDateFromChange={(v) => {
                setDatePreset("custom");
                setDateFrom(v);
              }}
              onDateToChange={(v) => {
                setDatePreset("custom");
                setDateTo(v);
              }}
            />
          )}

          <SalesKeyboardHints />

          <ContentCard>
            <DataTable
              columns={invoiceColumns}
              data={invoiceItems}
              getRowId={(r) => r.id}
              isLoading={isLoading}
              activeRowId={activeInvoice?.id}
              getRowClassName={(row) =>
                isInvoiceOverdue(row) ? "bg-destructive/5 hover:bg-destructive/10" : undefined
              }
              onRowClick={(row) => handlePreview(row.id)}
              emptyState={
                <EmptyState
                  title={emptyStateContent.title}
                  description={emptyStateContent.description}
                  action={emptyStateContent.action}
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
                itemLabel="فاتورة"
              />
            )}
          </ContentCard>
        </TabsContent>

        <TabsContent value="payments" className="mt-4 space-y-4">
          <FilterBar>
            <FilterGroup className="flex-1 min-w-[200px]">
              <SearchInput
                ref={paymentSearchRef}
                value={paymentSearch}
                onChange={setPaymentSearch}
                placeholder="بحث: رقم دفع، عميل... (/ للتركيز)"
                aria-label="بحث في المدفوعات"
              />
            </FilterGroup>
            <SelectFilter
              label="الطريقة"
              value={paymentMethodFilter}
              onChange={setPaymentMethodFilter}
              options={paymentMethods.map((m) => ({
                value: String(m.id),
                label: m.nameAr ?? m.name,
              }))}
            />
            <SalesPaymentExport
              params={paymentExportParams}
              disabled={paymentsLoading}
              totalItems={payments?.totalItems}
            />
          </FilterBar>
          <SalesDatePresets
            preset={paymentDateFrom || paymentDateTo ? "custom" : "month"}
            dateFrom={paymentDateFrom}
            dateTo={paymentDateTo}
            onPresetChange={(p) => {
              if (p !== "custom") {
                const { from, to } = getSalesDateRange(p);
                setPaymentDateFrom(from);
                setPaymentDateTo(to);
              }
            }}
            onDateFromChange={setPaymentDateFrom}
            onDateToChange={setPaymentDateTo}
          />
          <ContentCard>
            <DataTable
              columns={paymentColumns}
              data={payments?.items ?? []}
              getRowId={(r) => r.id}
              isLoading={paymentsLoading}
              onRowClick={(r) => r.invoiceId && router.push(`/sales/${r.invoiceId}`)}
              emptyState={<EmptyState title="لا توجد مدفوعات" />}
            />
            {payments && (
              <DataTablePagination
                pagination={{
                  page: payments.page,
                  pageSize: 15,
                  totalItems: payments.totalItems,
                  totalPages: payments.totalPages,
                  hasNext: payments.page < payments.totalPages,
                  hasPrevious: payments.page > 1,
                }}
                onPageChange={setPage}
                itemLabel="دفعة"
              />
            )}
          </ContentCard>
        </TabsContent>

        <TabsContent value="returns" className="mt-4 space-y-4">
          <FilterBar>
            <FilterGroup className="flex-1 min-w-[200px]">
              <SearchInput
                ref={returnSearchRef}
                value={returnSearch}
                onChange={setReturnSearch}
                placeholder="بحث: رقم مرتجع، فاتورة... (/ للتركيز)"
                aria-label="بحث في المرتجعات"
              />
            </FilterGroup>
          </FilterBar>
          <SalesDatePresets
            preset={returnDateFrom || returnDateTo ? "custom" : "month"}
            dateFrom={returnDateFrom}
            dateTo={returnDateTo}
            onPresetChange={(p) => {
              if (p !== "custom") {
                const { from, to } = getSalesDateRange(p);
                setReturnDateFrom(from);
                setReturnDateTo(to);
              }
            }}
            onDateFromChange={setReturnDateFrom}
            onDateToChange={setReturnDateTo}
          />
          <ContentCard>
            <DataTable
              columns={returnColumns}
              data={returns?.items ?? []}
              getRowId={(r) => r.id}
              isLoading={returnsLoading}
              onRowClick={(r) => setReturnQuickViewId(r.id)}
              emptyState={
                <EmptyState
                  title="لا توجد مرتجعات"
                  description="ستظهر هنا مرتجعات الفواتير في الفترة المحددة"
                />
              }
            />
            {returns && (
              <DataTablePagination
                pagination={{
                  page: returns.page,
                  pageSize: 15,
                  totalItems: returns.totalItems,
                  totalPages: returns.totalPages,
                  hasNext: returns.page < returns.totalPages,
                  hasPrevious: returns.page > 1,
                }}
                onPageChange={setPage}
                itemLabel="مرتجع"
              />
            )}
          </ContentCard>
        </TabsContent>

        <TabsContent value="bnpl" className="mt-4 space-y-4">
          <FilterBar>
            <FilterGroup>
              <SelectFilter
                label="الحالة"
                value={bnplStatusFilter}
                onChange={setBnplStatusFilter}
                options={[
                  { value: "pending", label: "معلّقة" },
                  { value: "settled", label: "مُسوّاة" },
                ]}
              />
            </FilterGroup>
          </FilterBar>
          <ContentCard>
            <DataTable
              columns={bnplColumns}
              data={bnplSettlements?.items ?? []}
              getRowId={(r) => r.id}
              isLoading={bnplLoading}
              emptyState={
                <EmptyState
                  title="لا توجد تسويات"
                  description="عند البيع عبر تابي أو تمارا من نقطة البيع تظهر التسويات المعلّقة هنا"
                />
              }
            />
            {bnplSettlements && (
              <DataTablePagination
                pagination={{
                  page: bnplSettlements.page,
                  pageSize: 15,
                  totalItems: bnplSettlements.totalItems,
                  totalPages: bnplSettlements.totalPages,
                  hasNext: bnplSettlements.page < bnplSettlements.totalPages,
                  hasPrevious: bnplSettlements.page > 1,
                }}
                onPageChange={setPage}
                itemLabel="تسوية"
              />
            )}
          </ContentCard>
        </TabsContent>
      </Tabs>

      <SalesInvoiceQuickView
        invoiceId={quickViewId}
        open={quickViewId != null}
        onOpenChange={(open) => !open && setQuickViewId(null)}
        onPrint={handlePrint}
        onPay={handlePay}
        onReturn={handleReturn}
        onNavigate={navigateQuickView}
        hasPrev={activeRowIndex > 0}
        hasNext={activeRowIndex < invoiceItems.length - 1}
      />

      {payTarget && (
        <RecordPaymentDialog
          invoiceId={payTarget.id}
          balanceDue={payTarget.balanceDue}
          open
          onOpenChange={(open) => !open && setPayTarget(null)}
          onSuccess={() => {
            setPayTarget(null);
            invalidateSales();
            if (quickViewId === payTarget.id) {
              qc.invalidateQueries({ queryKey: queryKeys.sales.detail(payTarget.id) });
            }
          }}
        />
      )}

      {returnInvoice && (
        <SalesReturnDialog
          invoice={returnInvoice}
          open
          onOpenChange={(open) => !open && setReturnInvoiceId(null)}
          onSuccess={() => {
            setReturnInvoiceId(null);
            invalidateSales();
          }}
        />
      )}

      {receipt && <ReceiptPrint receipt={receipt} />}

      <SalesReturnQuickView
        returnId={returnQuickViewId}
        open={returnQuickViewId != null}
        onOpenChange={(open) => !open && setReturnQuickViewId(null)}
      />

      <SettleBnplDialog
        open={settleTarget != null}
        onOpenChange={(open) => !open && setSettleTarget(null)}
        settlement={settleTarget}
      />
    </PageShell>
  );
}
