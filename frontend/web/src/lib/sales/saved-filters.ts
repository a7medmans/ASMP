import { getSalesDateRange, type SalesDatePreset } from "./date-presets";
import type { SalesCollectionFilter } from "./collection-filter";

export type SalesFilterState = {
  search: string;
  statusFilter: string;
  typeFilter: string;
  collectionFilter: SalesCollectionFilter;
  datePreset: SalesDatePreset;
  dateFrom: string;
  dateTo: string;
};

export type SalesSavedFilter = {
  id: string;
  label: string;
  state: SalesFilterState;
  builtin?: boolean;
};

const STORAGE_KEY = "asmp.sales.savedFilters";

export const BUILTIN_SALES_FILTERS: SalesSavedFilter[] = [
  {
    id: "today",
    label: "فواتير اليوم",
    builtin: true,
    state: {
      search: "",
      statusFilter: "all",
      typeFilter: "all",
      collectionFilter: "all",
      datePreset: "today",
      dateFrom: getSalesDateRange("today").from,
      dateTo: getSalesDateRange("today").to,
    },
  },
  {
    id: "pos-today",
    label: "فواتير POS اليوم",
    builtin: true,
    state: {
      search: "",
      statusFilter: "all",
      typeFilter: "2",
      collectionFilter: "all",
      datePreset: "today",
      dateFrom: getSalesDateRange("today").from,
      dateTo: getSalesDateRange("today").to,
    },
  },
  {
    id: "follow-up",
    label: "تحتاج متابعة",
    builtin: true,
    state: {
      search: "",
      statusFilter: "all",
      typeFilter: "all",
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
      typeFilter: "all",
      collectionFilter: "overdue",
      datePreset: "month",
      dateFrom: getSalesDateRange("month").from,
      dateTo: getSalesDateRange("month").to,
    },
  },
  {
    id: "due-today",
    label: "مستحقة اليوم",
    builtin: true,
    state: {
      search: "",
      statusFilter: "all",
      typeFilter: "all",
      collectionFilter: "due-today",
      datePreset: "month",
      dateFrom: getSalesDateRange("month").from,
      dateTo: getSalesDateRange("month").to,
    },
  },
];

export function loadCustomSalesFilters(): SalesSavedFilter[] {
  if (typeof window === "undefined") return [];
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) return [];
    const parsed = JSON.parse(raw) as SalesSavedFilter[];
    return Array.isArray(parsed) ? parsed.filter((f) => !f.builtin) : [];
  } catch {
    return [];
  }
}

export function saveCustomSalesFilter(filter: SalesSavedFilter) {
  const custom = loadCustomSalesFilters().filter((f) => f.id !== filter.id);
  custom.push({ ...filter, builtin: false });
  localStorage.setItem(STORAGE_KEY, JSON.stringify(custom));
}

export function deleteCustomSalesFilter(id: string) {
  const custom = loadCustomSalesFilters().filter((f) => f.id !== id);
  localStorage.setItem(STORAGE_KEY, JSON.stringify(custom));
}

export function allSalesFilters(): SalesSavedFilter[] {
  return [...BUILTIN_SALES_FILTERS, ...loadCustomSalesFilters()];
}
