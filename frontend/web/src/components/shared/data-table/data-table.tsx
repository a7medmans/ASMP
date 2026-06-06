"use client";

import { cn } from "@/lib/utils";
import { EmptyState } from "../empty-state";
import { TableSkeleton } from "../table-skeleton";
import type { ColumnDef } from "./types";

type DataTableProps<T> = {
  columns: ColumnDef<T>[];
  data: T[];
  getRowId: (row: T, index?: number) => string | number;
  isLoading?: boolean;
  emptyState?: React.ReactNode;
  onRowClick?: (row: T) => void;
  activeRowId?: string | number;
  getRowClassName?: (row: T) => string | undefined;
  className?: string;
  skeletonRows?: number;
};

export function DataTable<T>({
  columns,
  data,
  getRowId,
  isLoading,
  emptyState,
  onRowClick,
  activeRowId,
  getRowClassName,
  className,
  skeletonRows = 5,
}: DataTableProps<T>) {
  if (isLoading) {
    return <TableSkeleton rows={skeletonRows} columns={columns.length} className={className} />;
  }

  if (data.length === 0) {
    return emptyState ?? <EmptyState title="لا توجد بيانات" />;
  }

  const mobileColumns = columns.filter((c) => c.mobileLabel || !c.hideOnMobile);

  return (
    <div className={cn("w-full", className)}>
      {/* Desktop table */}
      <div className="hidden md:block overflow-x-auto">
        <table className="w-full text-sm" role="table">
          <thead className="bg-muted/50 border-y">
            <tr>
              {columns.map((col) => (
                <th
                  key={col.id}
                  scope="col"
                  className={cn(
                    "text-start font-medium px-4 py-3 whitespace-nowrap",
                    col.hideOnMobile && "hidden lg:table-cell",
                    col.headerClassName,
                  )}
                >
                  {col.header}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {data.map((row, index) => (
              <tr
                key={getRowId(row, index)}
                className={cn(
                  "border-b transition-colors",
                  onRowClick && "cursor-pointer hover:bg-muted/30 focus-within:bg-muted/30",
                  activeRowId != null && activeRowId === getRowId(row, index) && "bg-primary/10 ring-1 ring-inset ring-primary/25",
                  getRowClassName?.(row),
                )}
                onClick={onRowClick ? () => onRowClick(row) : undefined}
                tabIndex={onRowClick ? 0 : undefined}
                onKeyDown={
                  onRowClick
                    ? (e) => {
                        if (e.key === "Enter" || e.key === " ") {
                          e.preventDefault();
                          onRowClick(row);
                        }
                      }
                    : undefined
                }
              >
                {columns.map((col) => (
                  <td
                    key={col.id}
                    className={cn(
                      "px-4 py-3 align-middle",
                      col.hideOnMobile && "hidden lg:table-cell",
                      col.className,
                    )}
                  >
                    {col.cell(row)}
                  </td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {/* Mobile cards */}
      <div className="md:hidden divide-y" role="list">
        {data.map((row, index) => (
          <div
            key={getRowId(row, index)}
            role="listitem"
            className={cn(
              "p-4 space-y-2",
              onRowClick && "cursor-pointer active:bg-muted/50",
            )}
            onClick={onRowClick ? () => onRowClick(row) : undefined}
            tabIndex={onRowClick ? 0 : undefined}
          >
            {mobileColumns.map((col) => (
              <div key={col.id} className="flex items-start justify-between gap-3 text-sm">
                <span className="text-muted-foreground shrink-0">{col.mobileLabel ?? col.header}</span>
                <div className="text-end min-w-0">{col.cell(row)}</div>
              </div>
            ))}
          </div>
        ))}
      </div>
    </div>
  );
}
