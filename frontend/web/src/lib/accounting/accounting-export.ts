import { downloadReportWithAuth } from "@/lib/reports/report-export";

const API_BASE = process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5050";

export type AccountingExportDateParams = {
  from: string;
  to: string;
  asOf?: string;
  priorFrom?: string;
  priorTo?: string;
};

function buildQuery(params: AccountingExportDateParams): string {
  const q = new URLSearchParams();
  q.set("from", params.from);
  q.set("to", params.to);
  if (params.asOf) q.set("asOf", params.asOf);
  if (params.priorFrom) q.set("priorFrom", params.priorFrom);
  if (params.priorTo) q.set("priorTo", params.priorTo);
  return q.toString();
}

export function buildIncomeStatementExportUrl(params: AccountingExportDateParams): string {
  return `${API_BASE}/api/v1/accounting/reports/export/income-statement?${buildQuery(params)}`;
}

export function buildPeriodComparisonExportUrl(params: AccountingExportDateParams): string {
  return `${API_BASE}/api/v1/accounting/reports/export/period-comparison?${buildQuery(params)}`;
}

export function buildFinancialPositionExportUrl(params: AccountingExportDateParams): string {
  return `${API_BASE}/api/v1/accounting/reports/export/financial-position?${buildQuery(params)}`;
}

export async function downloadIncomeStatementExcel(params: AccountingExportDateParams) {
  await downloadReportWithAuth(
    buildIncomeStatementExportUrl(params),
    `income-statement-${params.from}.xlsx`,
  );
}

export async function downloadPeriodComparisonExcel(params: AccountingExportDateParams) {
  await downloadReportWithAuth(
    buildPeriodComparisonExportUrl(params),
    `pl-comparison-${params.from}.xlsx`,
  );
}

export async function downloadFinancialPositionExcel(params: AccountingExportDateParams) {
  await downloadReportWithAuth(
    buildFinancialPositionExportUrl({ ...params, asOf: params.asOf ?? params.to }),
    `financial-position-${params.asOf ?? params.to}.xlsx`,
  );
}

export type JournalAuditExportParams = {
  from: string;
  to: string;
  status?: number;
  search?: string;
};

function buildJournalAuditQuery(params: JournalAuditExportParams): string {
  const q = new URLSearchParams();
  q.set("from", params.from);
  q.set("to", params.to);
  if (params.status != null) q.set("status", String(params.status));
  if (params.search) q.set("search", params.search);
  return q.toString();
}

export function buildJournalAuditExportUrl(params: JournalAuditExportParams): string {
  return `${API_BASE}/api/v1/accounting/reports/export/journal-audit?${buildJournalAuditQuery(params)}`;
}

export function buildTrialBalanceExportUrl(asOf: string): string {
  return `${API_BASE}/api/v1/accounting/reports/export/trial-balance?asOf=${encodeURIComponent(asOf)}`;
}

export async function downloadJournalAuditExcel(params: JournalAuditExportParams) {
  await downloadReportWithAuth(
    buildJournalAuditExportUrl(params),
    `journal-audit-${params.from}.xlsx`,
  );
}

export async function downloadTrialBalanceExcel(asOf: string) {
  await downloadReportWithAuth(buildTrialBalanceExportUrl(asOf), `trial-balance-${asOf}.xlsx`);
}

export type GeneralLedgerExportParams = {
  from: string;
  to: string;
  accountId?: number;
};

function buildGeneralLedgerExportQuery(
  params: GeneralLedgerExportParams,
  format?: "xlsx" | "pdf",
): string {
  const q = new URLSearchParams();
  q.set("from", params.from);
  q.set("to", params.to);
  if (params.accountId != null) q.set("accountId", String(params.accountId));
  if (format) q.set("format", format);
  return q.toString();
}

export function buildGeneralLedgerExportUrl(
  params: GeneralLedgerExportParams,
  format?: "xlsx" | "pdf",
): string {
  return `${API_BASE}/api/v1/accounting/reports/export/general-ledger?${buildGeneralLedgerExportQuery(params, format)}`;
}

export async function downloadGeneralLedgerExcel(params: GeneralLedgerExportParams) {
  await downloadReportWithAuth(
    buildGeneralLedgerExportUrl(params, "xlsx"),
    `general-ledger-${params.from}-${params.to}.xlsx`,
  );
}

export async function downloadGeneralLedgerPrintHtml(params: GeneralLedgerExportParams) {
  await downloadReportWithAuth(
    buildGeneralLedgerExportUrl(params, "pdf"),
    `general-ledger-${params.from}-${params.to}.html`,
  );
}

export function buildChartOfAccountsExportUrl(format: "xlsx" | "pdf" = "xlsx"): string {
  const q = new URLSearchParams();
  q.set("format", format);
  return `${API_BASE}/api/v1/accounting/reports/export/chart-of-accounts?${q}`;
}

export async function downloadChartOfAccountsExcel() {
  await downloadReportWithAuth(buildChartOfAccountsExportUrl("xlsx"), "chart-of-accounts.xlsx");
}

export async function downloadChartOfAccountsPrintHtml() {
  await downloadReportWithAuth(buildChartOfAccountsExportUrl("pdf"), "chart-of-accounts.html");
}

export type ExpenseRegisterExportParams = {
  from: string;
  to: string;
  status?: number;
};

function buildExpenseRegisterQuery(
  params: ExpenseRegisterExportParams,
  format?: "xlsx" | "pdf",
): string {
  const q = new URLSearchParams();
  q.set("from", params.from);
  q.set("to", params.to);
  if (params.status != null) q.set("status", String(params.status));
  if (format) q.set("format", format);
  return q.toString();
}

export function buildExpenseRegisterExportUrl(
  params: ExpenseRegisterExportParams,
  format?: "xlsx" | "pdf",
): string {
  const query = buildExpenseRegisterQuery(params, format === "xlsx" ? "xlsx" : undefined);
  if (format === "pdf") {
    return `${API_BASE}/api/v1/accounting/reports/export/expense-register/pdf?${query}`;
  }
  return `${API_BASE}/api/v1/accounting/reports/export/expense-register?${query}`;
}

export async function downloadExpenseRegisterExcel(params: ExpenseRegisterExportParams) {
  await downloadReportWithAuth(
    buildExpenseRegisterExportUrl(params, "xlsx"),
    `expense-register-${params.from}-${params.to}.xlsx`,
  );
}

export async function downloadExpenseRegisterPrintHtml(params: ExpenseRegisterExportParams) {
  await downloadReportWithAuth(
    buildExpenseRegisterExportUrl(params, "pdf"),
    `expense-register-${params.from}-${params.to}.html`,
  );
}
