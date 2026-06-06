"use client";

import { Loader2 } from "lucide-react";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";
import type { PaginationState } from "./types";

type DataTablePaginationProps = {
  pagination: PaginationState;
  onPageChange: (page: number) => void;
  isFetching?: boolean;
  className?: string;
  itemLabel?: string;
};

export function DataTablePagination({
  pagination,
  onPageChange,
  isFetching,
  className,
  itemLabel = "عنصر",
}: DataTablePaginationProps) {
  if (pagination.totalPages <= 1) return null;

  const from = (pagination.page - 1) * pagination.pageSize + 1;
  const to = Math.min(pagination.page * pagination.pageSize, pagination.totalItems);

  return (
    <div
      className={cn(
        "flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between border-t px-4 py-3 text-sm",
        className,
      )}
      aria-label="التنقل بين الصفحات"
    >
      <p className="text-muted-foreground">
        {from}–{to} من {pagination.totalItems} {itemLabel}
        {isFetching && <Loader2 className="inline-block ms-2 size-3 animate-spin" aria-hidden />}
      </p>
      <div className="flex items-center gap-2">
        <Button
          variant="outline"
          size="sm"
          disabled={!pagination.hasPrevious || isFetching}
          onClick={() => onPageChange(pagination.page - 1)}
          aria-label="الصفحة السابقة"
        >
          السابق
        </Button>
        <span className="px-2 text-muted-foreground tabular-nums" aria-live="polite">
          {pagination.page} / {pagination.totalPages}
        </span>
        <Button
          variant="outline"
          size="sm"
          disabled={!pagination.hasNext || isFetching}
          onClick={() => onPageChange(pagination.page + 1)}
          aria-label="الصفحة التالية"
        >
          التالي
        </Button>
      </div>
    </div>
  );
}
