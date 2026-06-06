import { getSalesDateRange, type SalesDatePreset } from "@/lib/sales/date-presets";
import type { PurchaseCollectionFilter } from "./collection-filter";

export type PurchaseFilterState = {
  search: string;
  statusFilter: string;
  supplierFilter: string;
  collectionFilter: PurchaseCollectionFilter;
  datePreset: SalesDatePreset;
  dateFrom: string;
  dateTo: string;
};

export type PurchaseSavedFilter = {
  id: string;
  label: string;
  state: PurchaseFilterState;
  builtin?: boolean;
};

const STORAGE_KEY = "asmp.purchases.savedFilters";

export const BUILTIN_PURCHASE_FILTERS: PurchaseSavedFilter[] = [
  {
    id: "today",
    label: "فواتير اليوم",
    builtin: true,
    state: {
      search: "",
      statusFilter: "all",
      supplierFilter: "all",
      collectionFilter: "all",
      datePreset: "today",
      dateFrom: getSalesDateRange("today").from,
      dateTo: getSalesDateRange("today").to,
    },
  },
  {
    id: "drafts",
    label: "مسودات",
    builtin: true,
    state: {
      search: "",
      statusFilter: "1",
      supplierFilter: "all",
      collectionFilter: "all",
      datePreset: "month",
      dateFrom: getSalesDateRange("month").from,
      dateTo: getSalesDateRange("month").to,
    },
  },
  {
    id: "follow-up",
    label: "مستحقات فقط",
    builtin: true,
    state: {
      search: "",
      statusFilter: "all",
      supplierFilter: "all",
      collectionFilter: "follow-up",
      datePreset: "month",
      dateFrom: getSalesDateRange("month").from,
      dateTo: getSalesDateRange("month").to,
    },
  },
  {
    id: "overdue",
    label: "متأخرة",
    builtin: true,
    state: {
      search: "",
      statusFilter: "all",
      supplierFilter: "all",
      collectionFilter: "overdue",
      datePreset: "month",
      dateFrom: getSalesDateRange("month").from,
      dateTo: getSalesDateRange("month").to,
    },
  },
  {
    id: "due-soon",
    label: "مستحقة خلال 3 أيام",
    builtin: true,
    state: {
      search: "",
      statusFilter: "all",
      supplierFilter: "all",
      collectionFilter: "due-soon",
      datePreset: "month",
      dateFrom: getSalesDateRange("month").from,
      dateTo: getSalesDateRange("month").to,
    },
  },
];

export function loadCustomPurchaseFilters(): PurchaseSavedFilter[] {
  if (typeof window === "undefined") return [];
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) return [];
    const parsed = JSON.parse(raw) as PurchaseSavedFilter[];
    return Array.isArray(parsed) ? parsed.filter((f) => !f.builtin) : [];
  } catch {
    return [];
  }
}

export function saveCustomPurchaseFilter(filter: PurchaseSavedFilter) {
  const custom = loadCustomPurchaseFilters().filter((f) => f.id !== filter.id);
  custom.push({ ...filter, builtin: false });
  localStorage.setItem(STORAGE_KEY, JSON.stringify(custom));
}

export function deleteCustomPurchaseFilter(id: string) {
  const custom = loadCustomPurchaseFilters().filter((f) => f.id !== id);
  localStorage.setItem(STORAGE_KEY, JSON.stringify(custom));
}

export function allPurchaseFilters(): PurchaseSavedFilter[] {
  return [...BUILTIN_PURCHASE_FILTERS, ...loadCustomPurchaseFilters()];
}
