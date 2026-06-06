import { api, type ApiPagedResponse, type ApiResponse } from "./client";

export type AccountListItem = {
  id: number;
  publicId: string;
  accountCode: string;
  name: string;
  nameAr?: string | null;
  accountTypeId: number;
  accountTypeCode: string;
  accountTypeName: string;
  normalBalance: string;
  parentId?: number | null;
  level: number;
  isPostable: boolean;
  isSystem: boolean;
  isActive: boolean;
  description?: string | null;
  createdAt: string;
  balance: number;
};

export type JournalListItem = {
  id: number;
  entryNumber: string;
  entryDate: string;
  description: string;
  referenceType?: string | null;
  referenceId?: number | null;
  status: number;
  totalDebit: number;
  totalCredit: number;
  createdAt: string;
};

export type JournalLine = {
  id: number;
  lineNumber: number;
  accountId: number;
  accountCode: string;
  accountName: string;
  description?: string | null;
  debitAmount: number;
  creditAmount: number;
};

export type JournalDetail = JournalListItem & {
  publicId: string;
  postedAt?: string | null;
  lines: JournalLine[];
};

export type TrialBalanceLine = {
  accountId: number;
  accountCode: string;
  accountName: string;
  accountTypeId: number;
  debit: number;
  credit: number;
  balance: number;
};

export type GlAccountMovement = {
  accountId: number;
  accountCode: string;
  accountName: string;
  accountTypeId: number;
  openingDebit: number;
  openingCredit: number;
  periodDebit: number;
  periodCredit: number;
  closingDebit: number;
  closingCredit: number;
  balance: number;
};

/** تفاصيل الحساب — نفس حقول القائمة (للتوافق مع شاشة التعديل) */
export type AccountDetail = AccountListItem;

export type ProfitLossLine = {
  section: string;
  accountId: number;
  accountCode: string;
  accountName: string;
  amount: number;
};

export type ProfitLossResult = {
  from: string;
  to: string;
  totalRevenue: number;
  totalExpenses: number;
  netProfit: number;
  lines: ProfitLossLine[];
};

export type FinancialSummary = {
  asOf: string;
  totalAssets: number;
  totalLiabilities: number;
  totalEquity: number;
  accountsReceivable: number;
  accountsPayable: number;
  cashBalance: number;
};

export type DailyProfitTrendPoint = {
  date: string;
  revenue: number;
  expenses: number;
  netProfit: number;
};

export type PostingRuleListItem = {
  id: number;
  documentType: string;
  lineType?: string | null;
  debitAccountId?: number | null;
  debitAccountCode?: string | null;
  debitAccountName?: string | null;
  creditAccountId?: number | null;
  creditAccountCode?: string | null;
  creditAccountName?: string | null;
  description: string;
  isActive: boolean;
};

export type FiscalPeriod = {
  id: number;
  name: string;
  startDate: string;
  endDate: string;
  status: number;
  branchId?: number | null;
  closedAt?: string | null;
};

export type ExpenseListItem = {
  id: number;
  expenseNumber: string;
  expenseDate: string;
  categoryName: string;
  amount: number;
  taxAmount: number;
  totalAmount: number;
  status: number;
  description: string;
};

export type ExpenseCategory = {
  id: number;
  code: string;
  name: string;
  nameAr?: string | null;
  accountId?: number | null;
  isActive: boolean;
};

export type ExpenseDetail = {
  id: number;
  expenseNumber: string;
  categoryId: number;
  categoryName: string;
  expenseDate: string;
  amount: number;
  taxAmount: number;
  totalAmount: number;
  description: string;
  vendorName?: string | null;
  paymentMethodId?: number | null;
  referenceNumber?: string | null;
  attachmentUrl?: string | null;
  status: number;
  journalEntryId?: number | null;
};

export { expenseStatusLabels, journalStatusLabels } from "@/lib/accounting/labels";

export const accountingApi = {
  accountTypes: () =>
    api
      .get<{ id: number; code: string; name: string }[]>("/accounting/account-types")
      .then((r) => r.data),
  accounts: {
    list: (params?: { page?: number; pageSize?: number; search?: string; accountTypeId?: number }) =>
      api
        .get<ApiPagedResponse<AccountListItem>>("/accounting/accounts", {
          params: { page: params?.page, pageSize: params?.pageSize ?? 20, search: params?.search, accountTypeId: params?.accountTypeId },
        })
        .then((r) => r.data),
    get: (id: number) => api.get<AccountDetail>(`/accounting/accounts/${id}`).then((r) => r.data),
    create: (body: {
      accountCode: string;
      name: string;
      nameAr?: string;
      accountTypeId: number;
      parentId?: number | null;
      isPostable: boolean;
      description?: string;
    }) => api.post<AccountDetail>("/accounting/accounts", body).then((r) => r.data),
    update: (
      id: number,
      body: { name: string; nameAr?: string; isPostable: boolean; isActive: boolean; description?: string },
    ) => api.put<AccountDetail>(`/accounting/accounts/${id}`, body).then((r) => r.data),
  },
  journal: {
    list: (params?: {
      page?: number;
      pageSize?: number;
      from?: string;
      to?: string;
      status?: number;
      search?: string;
    }) =>
      api
        .get<ApiPagedResponse<JournalListItem>>("/accounting/journal", {
          params: {
            page: params?.page,
            pageSize: params?.pageSize,
            from: params?.from,
            to: params?.to,
            status: params?.status,
            search: params?.search,
          },
        })
        .then((r) => r.data),
    get: (id: number) =>
      api.get<JournalDetail>(`/accounting/journal/${id}`).then((r) => r.data),
    create: (body: {
      entryDate: string;
      description: string;
      lines: { accountId: number; debitAmount: number; creditAmount: number; description?: string }[];
    }) =>
      api.post<JournalDetail>("/accounting/journal", body).then((r) => r.data),
  },
  reports: {
    trialBalance: (asOf?: string) =>
      api
        .get<{ asOf: string; lines: TrialBalanceLine[] }>("/accounting/reports/trial-balance", {
          params: { asOf },
        })
        .then((r) => r.data),
    profitLoss: (from?: string, to?: string) =>
      api
        .get<ProfitLossResult>("/accounting/reports/profit-loss", { params: { from, to } })
        .then((r) => r.data),
    financialSummary: (asOf?: string) =>
      api.get<FinancialSummary>("/accounting/reports/financial-summary", { params: { asOf } }).then((r) => r.data),
    profitTrend: (from?: string, to?: string) =>
      api
        .get<{ from: string; to: string; points: DailyProfitTrendPoint[] }>(
          "/accounting/reports/profit-trend",
          { params: { from, to } },
        )
        .then((r) => r.data),
    generalLedger: (params?: { from?: string; to?: string; accountId?: number }) =>
      api
        .get<{ from: string; to: string; accounts: GlAccountMovement[] }>(
          "/accounting/reports/general-ledger",
          { params: { from: params?.from, to: params?.to, accountId: params?.accountId } },
        )
        .then((r) => r.data),
  },
  expenses: {
    categories: () =>
      api.get<ExpenseCategory[]>("/accounting/expenses/categories").then((r) => r.data),
    list: (params?: {
      page?: number;
      pageSize?: number;
      status?: number;
      from?: string;
      to?: string;
    }) =>
      api
        .get<ApiPagedResponse<ExpenseListItem>>("/accounting/expenses", {
          params: {
            page: params?.page,
            pageSize: params?.pageSize,
            status: params?.status,
            from: params?.from,
            to: params?.to,
          },
        })
        .then((r) => r.data),
    get: (id: number) => api.get<ExpenseDetail>(`/accounting/expenses/${id}`).then((r) => r.data),
    create: (body: {
      categoryId: number;
      expenseDate: string;
      amount: number;
      taxAmount: number;
      description: string;
      vendorName?: string;
      paymentMethodId?: number;
      referenceNumber?: string;
      attachmentUrl?: string;
    }) => api.post<ExpenseDetail>("/accounting/expenses", body).then((r) => r.data),
    update: (
      id: number,
      body: {
        categoryId: number;
        expenseDate: string;
        amount: number;
        taxAmount: number;
        description: string;
        vendorName?: string;
        paymentMethodId?: number;
        referenceNumber?: string;
        attachmentUrl?: string;
      },
    ) => api.put<ExpenseDetail>(`/accounting/expenses/${id}`, body).then((r) => r.data),
    delete: (id: number) => api.delete<void>(`/accounting/expenses/${id}`).then(() => undefined),
    post: (id: number) =>
      api.post<ExpenseDetail>(`/accounting/expenses/${id}/post`).then((r) => r.data),
    void: (id: number) =>
      api.post<ExpenseDetail>(`/accounting/expenses/${id}/void`).then((r) => r.data),
  },
  postingRules: {
    list: () => api.get<PostingRuleListItem[]>("/accounting/posting-rules").then((r) => r.data),
    update: (
      id: number,
      body: { isActive?: boolean; debitAccountId?: number; creditAccountId?: number; description?: string },
    ) => api.put<PostingRuleListItem>(`/accounting/posting-rules/${id}`, body).then((r) => r.data),
  },
  fiscalPeriods: {
    list: () => api.get<FiscalPeriod[]>("/accounting/fiscal-periods").then((r) => r.data),
    create: (body: { name: string; startDate: string; endDate: string }) =>
      api.post<FiscalPeriod>("/accounting/fiscal-periods", body).then((r) => r.data),
    close: (id: number) =>
      api.post<FiscalPeriod>(`/accounting/fiscal-periods/${id}/close`).then((r) => r.data),
  },
  balances: {
    customer: (id: number) =>
      api.get<number>(`/accounting/balances/customers/${id}`).then((r) => r.data),
    supplier: (id: number) =>
      api.get<number>(`/accounting/balances/suppliers/${id}`).then((r) => r.data),
  },
};
