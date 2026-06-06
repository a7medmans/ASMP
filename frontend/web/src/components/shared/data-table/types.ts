import type { ReactNode } from "react";

export type ColumnDef<T> = {
  id: string;
  header: string;
  cell: (row: T) => ReactNode;
  className?: string;
  headerClassName?: string;
  /** Hide column below md breakpoint */
  hideOnMobile?: boolean;
  /** Accessible label for mobile card view */
  mobileLabel?: string;
};

export type PaginationState = {
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
  hasNext: boolean;
  hasPrevious: boolean;
};
