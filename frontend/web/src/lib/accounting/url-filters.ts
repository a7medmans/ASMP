import type { AccountingDatePreset } from "./date-presets";

export type AccountingTab =
  | "overview"
  | "accounts"
  | "journal"
  | "ledger"
  | "expenses"
  | "trial"
  | "pl"
  | "posting"
  | "fiscal";

export type AccountingUrlState = {
  tab?: AccountingTab;
  datePreset?: AccountingDatePreset;
  dateFrom?: string;
  dateTo?: string;
  asOf?: string;
  journalStatus?: string;
  expenseStatus?: string;
  search?: string;
  ledgerAccountId?: number;
  viewMode?: string;
};

export function readAccountingUrlState(): AccountingUrlState {
  if (typeof window === "undefined") return {};
  const p = new URLSearchParams(window.location.search);
  const state: AccountingUrlState = {};
  const tab = p.get("tab");
  if (
    tab &&
    ["overview", "accounts", "journal", "ledger", "expenses", "trial", "pl", "posting", "fiscal"].includes(
      tab,
    )
  ) {
    state.tab = tab as AccountingTab;
  }
  const preset = p.get("preset");
  if (preset) state.datePreset = preset as AccountingDatePreset;
  const from = p.get("from");
  if (from) state.dateFrom = from;
  const to = p.get("to");
  if (to) state.dateTo = to;
  const asOf = p.get("asOf");
  if (asOf) state.asOf = asOf;
  const js = p.get("journalStatus");
  if (js) state.journalStatus = js;
  const es = p.get("expenseStatus");
  if (es) state.expenseStatus = es;
  const q = p.get("q");
  if (q) state.search = q;
  const acc = p.get("accountId");
  if (acc) state.ledgerAccountId = Number(acc);
  const vm = p.get("view");
  if (vm) state.viewMode = vm;
  return state;
}

export function writeAccountingUrlState(state: AccountingUrlState) {
  if (typeof window === "undefined") return;
  const p = new URLSearchParams();
  if (state.tab && state.tab !== "overview") p.set("tab", state.tab);
  if (state.datePreset && state.datePreset !== "month") p.set("preset", state.datePreset);
  if (state.dateFrom) p.set("from", state.dateFrom);
  if (state.dateTo) p.set("to", state.dateTo);
  if (state.asOf) p.set("asOf", state.asOf);
  if (state.journalStatus && state.journalStatus !== "all") p.set("journalStatus", state.journalStatus);
  if (state.expenseStatus && state.expenseStatus !== "all") p.set("expenseStatus", state.expenseStatus);
  if (state.search?.trim()) p.set("q", state.search.trim());
  if (state.ledgerAccountId) p.set("accountId", String(state.ledgerAccountId));
  if (state.viewMode && state.viewMode !== "table") p.set("view", state.viewMode);
  const qs = p.toString();
  const url = qs ? `${window.location.pathname}?${qs}` : window.location.pathname;
  window.history.replaceState(null, "", url);
}
