// Shared UI component system — import from here across feature modules.

export { DataTable } from "./data-table/data-table";
export { DataTablePagination } from "./data-table/data-table-pagination";
export type { ColumnDef, PaginationState } from "./data-table/types";

export { SearchInput } from "./search-input";
export { FilterBar, FilterGroup } from "./filter-bar";
export { SelectFilter } from "./select-filter";
export type { FilterOption } from "./select-filter";

export { AppDialog } from "./app-dialog";
export { ConfirmDialog } from "./confirm-dialog";

export { FormField } from "./form/form-field";
export { FormSection } from "./form/form-section";
export { FormActions } from "./form/form-actions";

export { EmptyState } from "./empty-state";
export { LoadingState } from "./loading-state";
export { TableSkeleton } from "./table-skeleton";

export { KpiCard } from "./kpi-card";
export { DashboardWidget } from "./dashboard-widget";

export { PageShell } from "./page-shell";
export { ContentCard } from "./content-card";
export { StatsGrid, WidgetGrid } from "./stats-grid";

export { toast } from "./toast";
