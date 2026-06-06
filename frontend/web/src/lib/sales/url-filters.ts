import type { SalesCollectionFilter } from "./collection-filter";
import type { SalesDatePreset } from "./date-presets";

export type SalesUrlState = {
  tab?: string;
  collectionFilter?: SalesCollectionFilter;
  statusFilter?: string;
  typeFilter?: string;
  datePreset?: SalesDatePreset;
  dateFrom?: string;
  dateTo?: string;
  search?: string;
  customerId?: number;
  vehicleId?: number;
};

export function readSalesUrlState(): SalesUrlState {
  if (typeof window === "undefined") return {};
  const p = new URLSearchParams(window.location.search);
  const state: SalesUrlState = {};
  const tab = p.get("tab");
  if (tab) state.tab = tab;
  const cf = p.get("collection");
  if (cf && ["all", "follow-up", "overdue", "due-today"].includes(cf)) {
    state.collectionFilter = cf as SalesCollectionFilter;
  }
  const status = p.get("status");
  if (status) state.statusFilter = status;
  const type = p.get("type");
  if (type) state.typeFilter = type;
  const preset = p.get("preset");
  if (preset) state.datePreset = preset as SalesDatePreset;
  const from = p.get("from");
  if (from) state.dateFrom = from;
  const to = p.get("to");
  if (to) state.dateTo = to;
  const search = p.get("q");
  if (search) state.search = search;
  const cid = p.get("customerId");
  if (cid) state.customerId = Number(cid);
  const vid = p.get("vehicleId");
  if (vid) state.vehicleId = Number(vid);
  return state;
}

export function writeSalesUrlState(state: SalesUrlState) {
  if (typeof window === "undefined") return;
  const p = new URLSearchParams();
  if (state.tab && state.tab !== "invoices") p.set("tab", state.tab);
  if (state.collectionFilter && state.collectionFilter !== "all") p.set("collection", state.collectionFilter);
  if (state.statusFilter && state.statusFilter !== "all") p.set("status", state.statusFilter);
  if (state.typeFilter && state.typeFilter !== "all") p.set("type", state.typeFilter);
  if (state.datePreset && state.datePreset !== "month") p.set("preset", state.datePreset);
  if (state.dateFrom) p.set("from", state.dateFrom);
  if (state.dateTo) p.set("to", state.dateTo);
  if (state.search?.trim()) p.set("q", state.search.trim());
  if (state.customerId) p.set("customerId", String(state.customerId));
  if (state.vehicleId) p.set("vehicleId", String(state.vehicleId));
  const qs = p.toString();
  const url = qs ? `${window.location.pathname}?${qs}` : window.location.pathname;
  window.history.replaceState(null, "", url);
}
