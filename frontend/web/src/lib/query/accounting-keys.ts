/** مفاتيح استعلام المحاسبة — ملف منفصل لتفادي مشاكل HMR مع queryKeys الرئيسي */

export const accountingQueryKeys = {
  all: ["accounting"] as const,
  accounts: (params: Record<string, unknown>) => ["accounting", "accounts", params] as const,
  journal: (params: Record<string, unknown>) => ["accounting", "journal", params] as const,
  journalDetail: (id: number) => ["accounting", "journal", id] as const,
  trialBalance: (asOf: string) => ["accounting", "trial", asOf] as const,
  profitLoss: (from: string, to: string) => ["accounting", "pl", from, to] as const,
  profitLossPrior: (from: string, to: string) => ["accounting", "pl-prior", from, to] as const,
  financialSummary: (asOf: string) => ["accounting", "financial-summary", asOf] as const,
  profitTrend: (from: string, to: string) => ["accounting", "profit-trend", from, to] as const,
  generalLedger: (params: Record<string, unknown>) => ["accounting", "ledger", params] as const,
  accountDetail: (id: number) => ["accounting", "account", id] as const,
  accountTypes: ["accounting", "account-types"] as const,
  expenses: (params: Record<string, unknown>) => ["accounting", "expenses", params] as const,
  expenseDetail: (id: number) => ["accounting", "expense", id] as const,
  expenseCategories: ["accounting", "expense-categories"] as const,
  postingRules: ["accounting", "posting-rules"] as const,
  fiscalPeriods: (branchId?: number) => ["accounting", "fiscal-periods", branchId ?? "all"] as const,
};
