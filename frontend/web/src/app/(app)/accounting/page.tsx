"use client";

import { useCallback, useEffect, useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Plus, Receipt, BarChart3, Scale, FileText, Download, FileSpreadsheet } from "lucide-react";
import { useRouter } from "next/navigation";
import {
  PageShell,
  ContentCard,
  DataTable,
  DataTablePagination,
  EmptyState,
  FilterBar,
  FilterGroup,
  SelectFilter,
  SearchInput,
  ConfirmDialog,
  toast,
  type ColumnDef,
} from "@/components/shared";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { ApiError } from "@/lib/api/client";
import { accountingApi, type ExpenseListItem, type TrialBalanceLine, type ProfitLossLine } from "@/lib/api/accounting";
import { queryKeys } from "@/lib/query/keys";
import { accountingQueryKeys } from "@/lib/query/accounting-keys";
import { formatCurrency } from "@/lib/utils";
import { usePermissions } from "@/hooks/use-permissions";
import {
  getAccountingDateRange,
  todayIso,
  type AccountingDatePreset,
} from "@/lib/accounting/date-presets";
import {
  readAccountingUrlState,
  writeAccountingUrlState,
  type AccountingTab,
} from "@/lib/accounting/url-filters";
import { accountingTabLabels, accountTypeLabels } from "@/lib/accounting/labels";
import { summarizeTrialBalance, summarizeBalanceSheet } from "@/lib/accounting/trial-balance";
import { AccountingDatePresets } from "@/components/accounting/accounting-date-presets";
import { AccountingKpiRow } from "@/components/accounting/accounting-kpi-row";
import { AccountingOverviewTab } from "@/components/accounting/accounting-overview-tab";
import { TrialBalanceSummaryBar } from "@/components/accounting/trial-balance-summary-bar";
import { ExpenseStatusChip } from "@/components/accounting/expense-status-chip";
import {
  ExpenseFormDialog,
  type ExpenseFormSuccess,
} from "@/components/accounting/expense-form-dialog";
import { ExpenseRowActions } from "@/components/accounting/expense-row-actions";
import { ManualJournalDialog } from "@/components/accounting/manual-journal-dialog";
import { AccountingAccountsTab } from "@/components/accounting/accounting-accounts-tab";
import { AccountingJournalTab } from "@/components/accounting/accounting-journal-tab";
import { AccountingLedgerTab } from "@/components/accounting/accounting-ledger-tab";
import {
  downloadExpenseRegisterExcel,
  downloadExpenseRegisterPrintHtml,
} from "@/lib/accounting/accounting-export";
import {
  downloadFinancialPositionExcel,
  downloadIncomeStatementExcel,
  downloadPeriodComparisonExcel,
  downloadTrialBalanceExcel,
} from "@/lib/accounting/accounting-export";
import { getPreviousPeriodRange } from "@/lib/accounting/period-comparison";
import { normalizeProfitTrendPoints, profitTrendHasActivity } from "@/lib/accounting/profit-trend";
import { AccountingPlPeriodComparison } from "@/components/accounting/accounting-pl-period-comparison";
import { AccountingPlTrendChart } from "@/components/accounting/accounting-pl-trend-chart";
import { AccountingPostingRulesTab } from "@/components/accounting/accounting-posting-rules-tab";
import { AccountingFiscalPeriodsTab } from "@/components/accounting/accounting-fiscal-periods-tab";

const initialRange = getAccountingDateRange("month");

const expenseStatusFilterOptions = [
  { value: "1", label: "مسودة" },
  { value: "2", label: "مرحّل" },
  { value: "3", label: "ملغى" },
];

export default function AccountingPage() {
  const qc = useQueryClient();
  const router = useRouter();
  const { canWriteAccounting } = usePermissions();

  const [tab, setTab] = useState<AccountingTab>("overview");
  const [page, setPage] = useState(1);
  const [expenseDialogOpen, setExpenseDialogOpen] = useState(false);
  const [editingExpenseId, setEditingExpenseId] = useState<number | null>(null);
  const [expenseToDelete, setExpenseToDelete] = useState<ExpenseListItem | null>(null);
  const [manualJournalOpen, setManualJournalOpen] = useState(false);
  const [ledgerAccountId, setLedgerAccountId] = useState<number | undefined>();

  const [datePreset, setDatePreset] = useState<AccountingDatePreset>("month");
  const [dateFrom, setDateFrom] = useState(initialRange.from);
  const [dateTo, setDateTo] = useState(initialRange.to);
  const [asOf, setAsOf] = useState(todayIso());
  const [journalStatusFilter, setJournalStatusFilter] = useState("all");
  const [expenseStatusFilter, setExpenseStatusFilter] = useState("all");
  const [exportingExpenses, setExportingExpenses] = useState<"xlsx" | "pdf" | null>(null);
  const [exportingPl, setExportingPl] = useState<"income" | "comparison" | "position" | null>(null);
  const [exportingTrial, setExportingTrial] = useState(false);

  useEffect(() => {
    const url = readAccountingUrlState();
    if (url.tab) setTab(url.tab);
    if (url.datePreset) setDatePreset(url.datePreset);
    if (url.dateFrom) setDateFrom(url.dateFrom);
    if (url.dateTo) setDateTo(url.dateTo);
    if (url.asOf) setAsOf(url.asOf);
    if (url.journalStatus) setJournalStatusFilter(url.journalStatus);
    if (url.expenseStatus) setExpenseStatusFilter(url.expenseStatus);
    if (url.ledgerAccountId) setLedgerAccountId(url.ledgerAccountId);
  }, []);

  const syncUrl = useCallback(() => {
    writeAccountingUrlState({
      tab,
      datePreset,
      dateFrom,
      dateTo,
      asOf,
      journalStatus: journalStatusFilter,
      expenseStatus: expenseStatusFilter,
      ledgerAccountId,
    });
  }, [tab, datePreset, dateFrom, dateTo, asOf, journalStatusFilter, expenseStatusFilter, ledgerAccountId]);

  useEffect(() => {
    syncUrl();
  }, [syncUrl]);

  useEffect(() => {
    setPage(1);
  }, [tab, journalStatusFilter, expenseStatusFilter, dateFrom, dateTo]);

  const expenseStatusParam = expenseStatusFilter !== "all" ? Number(expenseStatusFilter) : undefined;

  const overviewJournalEnabled = tab === "overview";
  const kpiEnabled = true;

  const priorRange = useMemo(() => getPreviousPeriodRange(dateFrom, dateTo), [dateFrom, dateTo]);

  const { data: profitLoss, isLoading: plLoading } = useQuery({
    queryKey: queryKeys.accounting.profitLoss(dateFrom, dateTo),
    queryFn: () => accountingApi.reports.profitLoss(dateFrom, dateTo),
    enabled: kpiEnabled && !!dateFrom && !!dateTo,
  });

  const { data: profitLossPrior, isLoading: plPriorLoading } = useQuery({
    queryKey: accountingQueryKeys.profitLossPrior(priorRange.from, priorRange.to),
    queryFn: () => accountingApi.reports.profitLoss(priorRange.from, priorRange.to),
    enabled: kpiEnabled && !!dateFrom && !!dateTo,
  });

  const { data: financialSummary, isLoading: fsLoading } = useQuery({
    queryKey: accountingQueryKeys.financialSummary(dateTo),
    queryFn: () => accountingApi.reports.financialSummary(dateTo),
    enabled: kpiEnabled && !!dateTo,
  });

  const {
    data: profitTrend,
    isLoading: trendLoading,
    isError: trendError,
    error: trendQueryError,
  } = useQuery({
    queryKey: accountingQueryKeys.profitTrend(dateFrom, dateTo),
    queryFn: () => accountingApi.reports.profitTrend(dateFrom, dateTo),
    enabled: !!dateFrom && !!dateTo && tab === "pl",
    retry: 1,
  });

  const profitTrendPoints = useMemo(
    () => normalizeProfitTrendPoints(profitTrend?.points, dateFrom, dateTo),
    [profitTrend?.points, dateFrom, dateTo],
  );

  const profitTrendActive = useMemo(() => profitTrendHasActivity(profitTrendPoints), [profitTrendPoints]);

  const profitTrendErrorMessage = trendError
    ? trendQueryError instanceof ApiError && trendQueryError.status === 404
      ? "تعذّر تحميل الاتجاه اليومي — أعد تشغيل خادم API (النسخة الحالية لا تدعم /reports/profit-trend)"
      : trendQueryError instanceof Error
        ? trendQueryError.message
        : "تعذّر تحميل الاتجاه اليومي"
    : null;

  const { data: trialBalance, isLoading: tbLoading } = useQuery({
    queryKey: queryKeys.accounting.trialBalance(asOf),
    queryFn: () => accountingApi.reports.trialBalance(asOf),
    enabled: kpiEnabled || tab === "trial",
  });

  const { data: overviewJournal } = useQuery({
    queryKey: queryKeys.accounting.journal({
      page: 1,
      from: dateFrom,
      to: dateTo,
      tab: "overview",
    }),
    queryFn: () => accountingApi.journal.list({ page: 1, from: dateFrom, to: dateTo }),
    enabled: overviewJournalEnabled && !!dateFrom && !!dateTo,
  });

  const { data: journalKpi } = useQuery({
    queryKey: queryKeys.accounting.journal({
      page: 1,
      from: dateFrom,
      to: dateTo,
      kpi: true,
    }),
    queryFn: () => accountingApi.journal.list({ page: 1, from: dateFrom, to: dateTo }),
    enabled: kpiEnabled && !!dateFrom && !!dateTo,
  });

  const { data: draftExpenses } = useQuery({
    queryKey: queryKeys.accounting.expenses({ status: 1, kpi: true }),
    queryFn: () => accountingApi.expenses.list({ page: 1, status: 1 }),
    enabled: kpiEnabled,
  });

  const { data: expenses, isLoading: expensesLoading } = useQuery({
    queryKey: queryKeys.accounting.expenses({
      page,
      status: expenseStatusParam,
      from: dateFrom,
      to: dateTo,
    }),
    queryFn: () =>
      accountingApi.expenses.list({
        page,
        status: expenseStatusParam,
        from: dateFrom,
        to: dateTo,
      }),
    enabled: tab === "expenses" && !!dateFrom && !!dateTo,
  });

  const trialTotals = useMemo(
    () => summarizeTrialBalance(trialBalance?.lines ?? []),
    [trialBalance?.lines],
  );
  const balanceSheet = useMemo(
    () => summarizeBalanceSheet(trialBalance?.lines ?? []),
    [trialBalance?.lines],
  );

  const [postingExpenseId, setPostingExpenseId] = useState<number | null>(null);
  const [voidingExpenseId, setVoidingExpenseId] = useState<number | null>(null);
  const [expenseToVoid, setExpenseToVoid] = useState<ExpenseListItem | null>(null);

  const postExpense = useMutation({
    mutationFn: (id: number) => accountingApi.expenses.post(id),
    onMutate: (id) => setPostingExpenseId(id),
    onSuccess: (detail) => {
      toast.success(`تم ترحيل المصروف ${detail.expenseNumber} إلى دفتر اليومية`);
      qc.invalidateQueries({ queryKey: queryKeys.accounting.all });
    },
    onError: (e: Error) => toast.error(e.message),
    onSettled: () => setPostingExpenseId(null),
  });

  const deleteExpense = useMutation({
    mutationFn: (id: number) => accountingApi.expenses.delete(id),
    onSuccess: () => {
      toast.success("تم حذف المصروف");
      setExpenseToDelete(null);
      qc.invalidateQueries({ queryKey: queryKeys.accounting.all });
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const voidExpense = useMutation({
    mutationFn: (id: number) => accountingApi.expenses.void(id),
    onMutate: (id) => setVoidingExpenseId(id),
    onSuccess: (detail) => {
      toast.success(
        `تم إلغاء المصروف ${detail.expenseNumber} — عُكس القيد المحاسبي ولم يعد يُحسب في التقارير`,
      );
      setExpenseToVoid(null);
      setExpenseStatusFilter("3");
      setPage(1);
      qc.invalidateQueries({ queryKey: queryKeys.accounting.all });
    },
    onError: (e: Error) => toast.error(e.message),
    onSettled: () => setVoidingExpenseId(null),
  });

  const openExpenseForm = (expenseId?: number) => {
    setEditingExpenseId(expenseId ?? null);
    setExpenseDialogOpen(true);
  };

  const onExpenseDialogOpenChange = (open: boolean) => {
    setExpenseDialogOpen(open);
    if (!open) setEditingExpenseId(null);
  };

  const handleExpenseSuccess = (result: ExpenseFormSuccess) => {
    qc.invalidateQueries({ queryKey: queryKeys.accounting.all });
    setTab("expenses");
    setExpenseStatusFilter(result.posted ? "2" : "1");
    setPage(1);
    if (result.posted) {
      toast.success(`تم ترحيل المصروف ${result.expenseNumber} إلى دفتر اليومية`);
    } else {
      toast.success(
        `تم حفظ المسودة ${result.expenseNumber} — يمكنك ترحيلها من عمود «إجراء» في الجدول`,
      );
    }
  };

  const exportTrialBalance = async () => {
    const asOfDate = trialBalance?.asOf ?? asOf;
    if (!asOfDate) {
      toast.error("حدّد تاريخ الميزان");
      return;
    }
    setExportingTrial(true);
    try {
      await downloadTrialBalanceExcel(asOfDate);
      toast.success("تم تصدير ميزان المراجعة (Excel)");
    } catch (e) {
      toast.error(e instanceof Error ? e.message : "فشل التصدير");
    } finally {
      setExportingTrial(false);
    }
  };

  const exportExpenses = async (format: "xlsx" | "pdf") => {
    if (!dateFrom || !dateTo) {
      toast.error("حدّد فترة التقرير");
      return;
    }
    setExportingExpenses(format);
    try {
      const params = { from: dateFrom, to: dateTo, status: expenseStatusParam };
      if (format === "pdf") {
        await downloadExpenseRegisterPrintHtml(params);
        toast.success("تم تحميل ملف الطباعة");
      } else {
        await downloadExpenseRegisterExcel(params);
        toast.success("تم تصدير سجل المصروفات (Excel)");
      }
    } catch (e) {
      toast.error(e instanceof Error ? e.message : "فشل التصدير");
    } finally {
      setExportingExpenses(null);
    }
  };

  const exportProfitLoss = async () => {
    if (!dateFrom || !dateTo) {
      toast.error("حدّد فترة التقرير");
      return;
    }
    setExportingPl("income");
    try {
      await downloadIncomeStatementExcel({ from: dateFrom, to: dateTo });
      toast.success("تم تصدير قائمة الدخل (Excel)");
    } catch (e) {
      toast.error(e instanceof Error ? e.message : "فشل التصدير");
    } finally {
      setExportingPl(null);
    }
  };

  const exportPlComparison = async () => {
    if (!dateFrom || !dateTo) {
      toast.error("حدّد فترة التقرير");
      return;
    }
    setExportingPl("comparison");
    try {
      await downloadPeriodComparisonExcel({
        from: dateFrom,
        to: dateTo,
        priorFrom: priorRange.from,
        priorTo: priorRange.to,
      });
      toast.success("تم تصدير مقارنة الفترات (Excel)");
    } catch (e) {
      toast.error(e instanceof Error ? e.message : "فشل التصدير");
    } finally {
      setExportingPl(null);
    }
  };

  const exportBalanceSheet = async () => {
    if (!dateFrom || !dateTo) {
      toast.error("حدّد فترة التقرير");
      return;
    }
    setExportingPl("position");
    try {
      await downloadFinancialPositionExcel({ from: dateFrom, to: dateTo, asOf: dateTo });
      toast.success("تم تصدير المركز المالي (Excel)");
    } catch (e) {
      toast.error(e instanceof Error ? e.message : "فشل التصدير");
    } finally {
      setExportingPl(null);
    }
  };

  const expenseCols: ColumnDef<ExpenseListItem>[] = [
    { id: "num", header: "رقم المصروف", cell: (r) => r.expenseNumber },
    { id: "date", header: "التاريخ", cell: (r) => r.expenseDate },
    { id: "cat", header: "التصنيف", cell: (r) => r.categoryName },
    { id: "amt", header: "المبلغ", cell: (r) => formatCurrency(r.amount) },
    { id: "tax", header: "الضريبة", cell: (r) => formatCurrency(r.taxAmount) },
    { id: "total", header: "الإجمالي", cell: (r) => formatCurrency(r.totalAmount) },
    {
      id: "st",
      header: "الحالة",
      cell: (r) => <ExpenseStatusChip status={r.status} />,
    },
    {
      id: "act",
      header: "إجراءات",
      cell: (r) => (
        <ExpenseRowActions
          expense={r}
          canWrite={canWriteAccounting}
          postingId={postingExpenseId}
          voidingId={voidingExpenseId}
          onPost={(id) => postExpense.mutate(id)}
          onEdit={(id) => openExpenseForm(id)}
          onDelete={(exp) => setExpenseToDelete(exp)}
          onVoid={(exp) => setExpenseToVoid(exp)}
        />
      ),
    },
  ];

  const tbCols: ColumnDef<TrialBalanceLine>[] = [
    { id: "code", header: "رمز الحساب", cell: (r) => r.accountCode },
    { id: "name", header: "اسم الحساب", cell: (r) => r.accountName },
    {
      id: "type",
      header: "النوع",
      cell: (r) => accountTypeLabels[r.accountTypeId] ?? "—",
    },
    { id: "dr", header: "مدين", cell: (r) => formatCurrency(r.debit) },
    { id: "cr", header: "دائن", cell: (r) => formatCurrency(r.credit) },
    { id: "bal", header: "الرصيد", cell: (r) => formatCurrency(r.balance) },
  ];

  const plSections = useMemo(() => {
    const lines = profitLoss?.lines ?? [];
    const order = ["الإيرادات", "تكلفة البضاعة", "المصروفات", "أخرى"];
    const grouped = new Map<string, ProfitLossLine[]>();
    for (const l of lines) {
      const arr = grouped.get(l.section) ?? [];
      arr.push(l);
      grouped.set(l.section, arr);
    }
    return order.filter((s) => grouped.has(s)).map((s) => ({ section: s, lines: grouped.get(s)! }));
  }, [profitLoss?.lines]);

  const kpiLoading = plLoading || tbLoading;

  const showPeriodFilters = tab !== "accounts" && tab !== "posting" && tab !== "fiscal";

  const openLedgerForAccount = (accountId: number) => {
    setLedgerAccountId(accountId);
    setTab("ledger");
  };

  return (
    <PageShell
      title="المحاسبة"
      description="دفتر الأستاذ — قيود اليومية — دليل الحسابات — التقارير المالية"
      actions={
        canWriteAccounting ? (
          <div className="flex flex-wrap gap-2">
            <Button variant="outline" onClick={() => setManualJournalOpen(true)}>
              <FileText className="h-4 w-4 ml-1" />
              قيد يدوي
            </Button>
            <Button onClick={() => openExpenseForm()}>
              <Plus className="h-4 w-4 ml-1" />
              مصروف جديد
            </Button>
          </div>
        ) : undefined
      }
    >
      <AccountingKpiRow
        loading={kpiLoading || fsLoading}
        netProfit={profitLoss?.netProfit}
        totalRevenue={profitLoss?.totalRevenue}
        totalExpenses={profitLoss?.totalExpenses}
        trialBalanced={trialBalance ? trialTotals.isBalanced : undefined}
        trialDifference={trialTotals.difference}
        journalCount={journalKpi?.totalItems}
        draftExpenseCount={draftExpenses?.totalItems ?? 0}
        totalAssets={financialSummary?.totalAssets ?? balanceSheet.assets}
        accountsReceivable={financialSummary?.accountsReceivable}
        accountsPayable={financialSummary?.accountsPayable}
        cashBalance={financialSummary?.cashBalance}
      />

      {showPeriodFilters && (
        <ContentCard className="p-4">
          <FilterBar>
            <FilterGroup>
              <AccountingDatePresets
                preset={datePreset}
                dateFrom={dateFrom}
                dateTo={dateTo}
                onPresetChange={setDatePreset}
                onDateFromChange={setDateFrom}
                onDateToChange={setDateTo}
              />
            </FilterGroup>
            {tab === "trial" && (
              <FilterGroup>
                <div className="space-y-1">
                  <Label className="text-xs text-muted-foreground">تاريخ الميزان (كما في)</Label>
                  <Input
                    type="date"
                    className="h-9 w-[160px]"
                    value={asOf}
                    onChange={(e) => setAsOf(e.target.value)}
                  />
                </div>
              </FilterGroup>
            )}
          </FilterBar>
          <p className="text-xs text-muted-foreground mt-3">
            الفترة المحاسبية: من {dateFrom} إلى {dateTo}
            {tab === "trial" && ` · ميزان المراجعة كما في ${asOf}`}
          </p>
        </ContentCard>
      )}

      <Tabs
        value={tab}
        onValueChange={(v) => {
          setTab(v as AccountingTab);
          setPage(1);
        }}
      >
        <TabsList className="flex-wrap h-auto">
          {(Object.keys(accountingTabLabels) as AccountingTab[]).map((key) => (
            <TabsTrigger key={key} value={key}>
              {accountingTabLabels[key]}
            </TabsTrigger>
          ))}
        </TabsList>

        <TabsContent value="overview" className="mt-4">
          <AccountingOverviewTab
            recentJournal={overviewJournal?.items?.slice(0, 5) ?? []}
            draftExpenseCount={draftExpenses?.totalItems ?? 0}
            trialBalanced={trialBalance ? trialTotals.isBalanced : undefined}
            financialSummary={financialSummary}
            financialSummaryLoading={fsLoading}
            onGoTab={(t) => setTab(t as AccountingTab)}
            onNewExpense={canWriteAccounting ? () => openExpenseForm() : undefined}
          />
        </TabsContent>

        <TabsContent value="accounts" className="mt-4">
          <AccountingAccountsTab canWrite={canWriteAccounting} onOpenLedger={openLedgerForAccount} />
        </TabsContent>

        <TabsContent value="journal" className="mt-4">
          <AccountingJournalTab
            dateFrom={dateFrom}
            dateTo={dateTo}
            statusFilter={journalStatusFilter}
            onStatusFilterChange={setJournalStatusFilter}
          />
        </TabsContent>

        <TabsContent value="ledger" className="mt-4">
          <AccountingLedgerTab
            dateFrom={dateFrom}
            dateTo={dateTo}
            initialAccountId={ledgerAccountId}
          />
        </TabsContent>

        <TabsContent value="expenses" className="mt-4 space-y-4">
          <FilterBar>
            <p className="text-sm text-muted-foreground self-center">
              الفترة: {dateFrom} — {dateTo}
            </p>
            <SelectFilter
              label="حالة المصروف"
              value={expenseStatusFilter}
              onChange={setExpenseStatusFilter}
              options={expenseStatusFilterOptions}
            />
            {canWriteAccounting && (
              <Button size="sm" onClick={() => openExpenseForm()}>
                <Plus className="size-4 ml-1" />
                مصروف جديد
              </Button>
            )}
            <Button
              size="sm"
              variant="outline"
              onClick={() => void exportExpenses("xlsx")}
              disabled={exportingExpenses != null}
            >
              <FileSpreadsheet className="size-4 ml-1" />
              {exportingExpenses === "xlsx" ? "جاري التصدير…" : "تصدير Excel — سجل المصروفات"}
            </Button>
            <Button
              size="sm"
              variant="outline"
              onClick={() => void exportExpenses("pdf")}
              disabled={exportingExpenses != null}
            >
              <FileText className="size-4 ml-1" />
              {exportingExpenses === "pdf" ? "جاري التصدير…" : "تصدير للطباعة — سجل المصروفات"}
            </Button>
          </FilterBar>
          <ContentCard>
            <DataTable
              columns={expenseCols}
              data={expenses?.items ?? []}
              getRowId={(r) => r.id}
              isLoading={expensesLoading}
              emptyState={<EmptyState title="لا توجد مصروفات" icon={Receipt} />}
            />
            {expenses && (
              <DataTablePagination
                pagination={{
                  page: expenses.page,
                  pageSize: 20,
                  totalItems: expenses.totalItems,
                  totalPages: expenses.totalPages,
                  hasNext: expenses.page < expenses.totalPages,
                  hasPrevious: expenses.page > 1,
                }}
                onPageChange={setPage}
                itemLabel="مصروف"
              />
            )}
          </ContentCard>
        </TabsContent>

        <TabsContent value="trial" className="mt-4 space-y-4">
          <div className="flex justify-end">
            <Button
              size="sm"
              variant="outline"
              onClick={() => void exportTrialBalance()}
              disabled={!asOf || exportingTrial}
            >
              <Download className="size-4 ml-1" />
              {exportingTrial ? "جاري التصدير…" : "تصدير ميزان المراجعة (Excel)"}
            </Button>
          </div>
          <TrialBalanceSummaryBar totals={trialTotals} asOf={trialBalance?.asOf ?? asOf} />
          <ContentCard>
            <DataTable
              columns={tbCols}
              data={trialBalance?.lines ?? []}
              getRowId={(r) => r.accountId}
              isLoading={tbLoading}
              emptyState={<EmptyState title="لا بيانات للميزان" icon={Scale} />}
            />
          </ContentCard>
        </TabsContent>

        <TabsContent value="pl" className="mt-4 space-y-4">
          <div className="flex flex-wrap gap-2 justify-end">
            <Button
              size="sm"
              variant="outline"
              onClick={() => void exportProfitLoss()}
              disabled={!dateFrom || !dateTo || exportingPl === "income"}
            >
              <Download className="size-4 ml-1" />
              {exportingPl === "income" ? "جاري التصدير…" : "تصدير قائمة الدخل (Excel)"}
            </Button>
            <Button
              size="sm"
              variant="outline"
              onClick={() => void exportPlComparison()}
              disabled={!dateFrom || !dateTo || exportingPl === "comparison"}
            >
              <Download className="size-4 ml-1" />
              {exportingPl === "comparison" ? "جاري التصدير…" : "تصدير مقارنة الفترات (Excel)"}
            </Button>
            <Button
              size="sm"
              variant="outline"
              onClick={() => void exportBalanceSheet()}
              disabled={!dateFrom || !dateTo || exportingPl === "position"}
            >
              <Download className="size-4 ml-1" />
              {exportingPl === "position" ? "جاري التصدير…" : "تصدير المركز المالي (Excel)"}
            </Button>
          </div>

          <AccountingPlPeriodComparison
            current={profitLoss}
            previous={profitLossPrior}
            priorFrom={priorRange.from}
            priorTo={priorRange.to}
            loading={plLoading || plPriorLoading}
          />

          <ContentCard title="اتجاه صافي الربح اليومي">
            <AccountingPlTrendChart
              points={profitTrendErrorMessage ? [] : profitTrendPoints}
              loading={trendLoading}
              errorMessage={profitTrendErrorMessage}
              hasActivity={profitTrendActive}
            />
          </ContentCard>

          {profitLoss && (
            <div className="grid md:grid-cols-3 gap-4">
              <ContentCard className="p-4">
                <p className="text-sm text-muted-foreground">إجمالي الإيرادات</p>
                <p className="text-xl font-semibold text-emerald-600 tabular-nums">
                  {formatCurrency(profitLoss.totalRevenue)}
                </p>
              </ContentCard>
              <ContentCard className="p-4">
                <p className="text-sm text-muted-foreground">المصروفات وتكلفة البضاعة</p>
                <p className="text-xl font-semibold text-rose-600 tabular-nums">
                  {formatCurrency(profitLoss.totalExpenses)}
                </p>
              </ContentCard>
              <ContentCard className="p-4">
                <p className="text-sm text-muted-foreground">صافي الربح / الخسارة</p>
                <p
                  className={`text-xl font-bold tabular-nums ${
                    profitLoss.netProfit >= 0 ? "text-emerald-600" : "text-rose-600"
                  }`}
                >
                  {formatCurrency(profitLoss.netProfit)}
                </p>
              </ContentCard>
            </div>
          )}
          <ContentCard title="تفاصيل قائمة الدخل">
            {plSections.length === 0 ? (
              <EmptyState title="لا بيانات للفترة" icon={BarChart3} />
            ) : (
              <div className="space-y-6">
                {plSections.map(({ section, lines }) => {
                  const subtotal = lines.reduce((s, l) => s + l.amount, 0);
                  return (
                    <div key={section}>
                      <h3 className="font-semibold text-sm mb-2 border-b pb-2">{section}</h3>
                      <table className="w-full text-sm">
                        <tbody>
                          {lines.map((l) => (
                            <tr key={`${l.accountId}-${l.section}`} className="border-b border-border/50">
                              <td className="py-2 text-muted-foreground w-24">{l.accountCode}</td>
                              <td className="py-2">{l.accountName}</td>
                              <td className="py-2 text-left tabular-nums font-medium">
                                {formatCurrency(l.amount)}
                              </td>
                            </tr>
                          ))}
                          <tr className="font-semibold bg-muted/30">
                            <td colSpan={2} className="py-2 pr-2">
                              مجموع {section}
                            </td>
                            <td className="py-2 text-left tabular-nums">{formatCurrency(subtotal)}</td>
                          </tr>
                        </tbody>
                      </table>
                    </div>
                  );
                })}
              </div>
            )}
          </ContentCard>
        </TabsContent>

        <TabsContent value="posting" className="mt-4">
          <AccountingPostingRulesTab canWrite={canWriteAccounting} />
        </TabsContent>

        <TabsContent value="fiscal" className="mt-4">
          <AccountingFiscalPeriodsTab canWrite={canWriteAccounting} />
        </TabsContent>
      </Tabs>

      <ExpenseFormDialog
        open={expenseDialogOpen}
        onOpenChange={onExpenseDialogOpenChange}
        expenseId={editingExpenseId}
        canPost={canWriteAccounting}
        periodFrom={dateFrom}
        periodTo={dateTo}
        onSuccess={handleExpenseSuccess}
      />

      <ConfirmDialog
        open={!!expenseToDelete}
        onOpenChange={(open) => !open && setExpenseToDelete(null)}
        title="حذف المصروف"
        description={
          expenseToDelete
            ? `هل تريد حذف المسودة ${expenseToDelete.expenseNumber}؟ لا يمكن التراجع عن هذا الإجراء.`
            : ""
        }
        confirmText="حذف"
        destructive
        loading={deleteExpense.isPending}
        onConfirm={() => expenseToDelete && deleteExpense.mutate(expenseToDelete.id)}
      />

      <ConfirmDialog
        open={!!expenseToVoid}
        onOpenChange={(open) => !open && setExpenseToVoid(null)}
        title="إلغاء مصروف مرحّل"
        description={
          expenseToVoid
            ? `هل تريد إلغاء المصروف ${expenseToVoid.expenseNumber} بإجمالي ${formatCurrency(expenseToVoid.totalAmount)}؟ سيتم عكس القيد المحاسبي ويبقى السجل للمراجعة تحت حالة «ملغى».`
            : ""
        }
        confirmText="إلغاء المصروف"
        destructive
        loading={voidExpense.isPending}
        onConfirm={() => expenseToVoid && voidExpense.mutate(expenseToVoid.id)}
      />

      <ManualJournalDialog
        open={manualJournalOpen}
        onOpenChange={setManualJournalOpen}
        onSuccess={(id) => {
          qc.invalidateQueries({ queryKey: queryKeys.accounting.all });
          router.push(`/accounting/journal/${id}`);
        }}
      />
    </PageShell>
  );
}
