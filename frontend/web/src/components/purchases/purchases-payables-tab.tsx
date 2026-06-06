"use client";

import { useMemo } from "react";
import { useRouter } from "next/navigation";
import { FileText, Wallet } from "lucide-react";
import type { ColumnDef } from "@/components/shared";
import {
  ContentCard,
  DataTable,
  DataTablePagination,
  EmptyState,
  FilterBar,
  FilterGroup,
  SearchInput,
  SelectFilter,
} from "@/components/shared";
import { Button } from "@/components/ui/button";
import { PurchaseApAging } from "@/components/purchases/purchase-ap-aging";
import { PurchasesCollectionFilters } from "@/components/purchases/purchases-collection-filters";
import { PurchaseInvoiceRowActions } from "@/components/purchases/purchase-invoice-row-actions";
import { PurchaseStatusChip } from "@/components/purchases/purchase-status-chip";
import type { ApAgingReport, PurchaseInvoiceListItem, PagedResult } from "@/lib/api/purchases";
import {
  formatPurchaseBalanceDue,
  purchaseBalanceDueTone,
} from "@/lib/purchases/purchase-invoice-display";
import { purchaseAgingBucketLabel } from "@/lib/purchases/purchase-aging-bucket";
import {
  purchaseCollectionFilterLabels,
  type PurchaseCollectionFilter,
} from "@/lib/purchases/collection-filter";
import { purchaseOverdueLabel } from "@/lib/purchases/purchase-payables-display";
import { cn } from "@/lib/utils";

type Props = {
  apReport: ApAgingReport | undefined;
  apLoading: boolean;
  apError?: boolean;
  invoices: PagedResult<PurchaseInvoiceListItem> | undefined;
  invoicesLoading: boolean;
  isFetching?: boolean;
  search: string;
  onSearchChange: (value: string) => void;
  supplierFilter: string;
  onSupplierFilterChange: (value: string) => void;
  supplierFilterOptions: { value: string; label: string }[];
  collectionFilter: PurchaseCollectionFilter;
  onCollectionFilterChange: (filter: PurchaseCollectionFilter) => void;
  agingBucket: string | null;
  onAgingBucketChange: (bucket: string | null) => void;
  page: number;
  onPageChange: (page: number) => void;
  canWritePurchases: boolean;
  onPreview: (id: number) => void;
  onPrint: (id: number) => void;
  onPay: (id: number, balanceDue: number, supplierId: number) => void;
  onReturn: (id: number) => void;
  onBulkPay?: () => void;
  bulkPayCount?: number;
  emptyState: { title: string; description: string; action?: { label: string; onClick: () => void } };
};

export function PurchasesPayablesTab({
  apReport,
  apLoading,
  apError,
  invoices,
  invoicesLoading,
  isFetching,
  search,
  onSearchChange,
  supplierFilter,
  onSupplierFilterChange,
  supplierFilterOptions,
  collectionFilter,
  onCollectionFilterChange,
  agingBucket,
  onAgingBucketChange,
  page,
  onPageChange,
  canWritePurchases,
  onPreview,
  onPrint,
  onPay,
  onReturn,
  onBulkPay,
  bulkPayCount,
  emptyState,
}: Props) {
  const router = useRouter();
  const searchActive = search.trim().length > 0;
  const collectionActive = collectionFilter !== "all";

  const handleCollectionChange = (filter: PurchaseCollectionFilter) => {
    onAgingBucketChange(null);
    onCollectionFilterChange(filter);
  };

  const handleBucketClick = (key: string) => {
    onCollectionFilterChange("all");
    onAgingBucketChange(agingBucket === key ? null : key);
    onPageChange(1);
  };

  const clearAllFilters = () => {
    onCollectionFilterChange("all");
    onAgingBucketChange(null);
    onPageChange(1);
  };

  const columns = useMemo((): ColumnDef<PurchaseInvoiceListItem>[] => {
    return [
      {
        id: "num",
        header: "رقم الفاتورة",
        cell: (r) => (
          <button
            type="button"
            className="text-primary font-medium hover:underline"
            onClick={() => router.push(`/purchases/${r.id}`)}
          >
            {r.invoiceNumber}
          </button>
        ),
      },
      { id: "sup", header: "المورد", cell: (r) => r.supplierName },
      { id: "date", header: "تاريخ الفاتورة", hideOnMobile: true, cell: (r) => r.invoiceDate },
      {
        id: "due",
        header: "الاستحقاق",
        cell: (r) => r.dueDate ?? "—",
      },
      {
        id: "balance",
        header: "المتبقي",
        mobileLabel: "المتبقي",
        cell: (r) => (
          <span
            className={
              purchaseBalanceDueTone(r.status, r.balanceDue) === "due"
                ? "text-amber-700 dark:text-amber-400 font-medium"
                : "text-muted-foreground"
            }
          >
            {formatPurchaseBalanceDue(r.status, r.balanceDue)}
          </span>
        ),
      },
      {
        id: "late",
        header: "التأخير",
        hideOnMobile: true,
        cell: (r) => {
          const days = purchaseOverdueLabel(r.dueDate);
          if (days === "—") return <span className="text-muted-foreground">—</span>;
          return (
            <span className="text-amber-700 dark:text-amber-400 text-xs font-medium">{days}</span>
          );
        },
      },
      {
        id: "st",
        header: "الحالة",
        cell: (r) => <PurchaseStatusChip status={r.status} balanceDue={r.balanceDue} />,
      },
      {
        id: "actions",
        header: "",
        cell: (r) => (
          <PurchaseInvoiceRowActions
            invoice={r}
            onPreview={() => onPreview(r.id)}
            onPrint={() => onPrint(r.id)}
            onPay={
              canWritePurchases && r.balanceDue > 0.01 && r.status !== 5 && r.status !== 1
                ? () => onPay(r.id, r.balanceDue, r.supplierId)
                : undefined
            }
            onReturn={
              canWritePurchases && r.status !== 5 && r.status !== 1
                ? () => onReturn(r.id)
                : undefined
            }
          />
        ),
      },
    ];
  }, [router, canWritePurchases, onPreview, onPrint, onPay, onReturn]);

  const activeFilterHint = agingBucket
    ? purchaseAgingBucketLabel(agingBucket)
    : collectionActive
      ? purchaseCollectionFilterLabels[collectionFilter]
      : null;

  return (
    <div className="space-y-4">
      <PurchaseApAging
        report={apReport}
        isLoading={apLoading}
        isError={apError}
        selectedBucket={agingBucket}
        onBucketClick={handleBucketClick}
        variant="full"
      />

      <FilterBar>
        <FilterGroup className="flex-1 min-w-[200px]">
          <SearchInput
            id="purchase-payables-search"
            value={search}
            onChange={(v) => {
              onSearchChange(v);
              onPageChange(1);
            }}
            placeholder="بحث برقم الفاتورة أو المورد..."
            aria-label="بحث في مستحقات الموردين"
            className="max-w-xs"
          />
          {searchActive && (
            <p className="text-xs text-muted-foreground">البحث يشمل كل المستحقات المفتوحة</p>
          )}
          {activeFilterHint && !searchActive && (
            <p className="text-xs text-amber-600 dark:text-amber-500">
              عرض: {activeFilterHint}
            </p>
          )}
        </FilterGroup>
        <FilterGroup>
          <SelectFilter
            label="المورد"
            value={supplierFilter}
            allLabel="كل الموردين"
            onChange={(v) => {
              onSupplierFilterChange(v);
              onPageChange(1);
            }}
            options={supplierFilterOptions}
          />
        </FilterGroup>
      </FilterBar>

      <PurchasesCollectionFilters
        collectionFilter={collectionFilter}
        onCollectionFilterChange={handleCollectionChange}
        onClearFilters={clearAllFilters}
        agingBucket={agingBucket}
        onClearAgingBucket={() => {
          onAgingBucketChange(null);
          onPageChange(1);
        }}
        trailing={
          canWritePurchases && onBulkPay && bulkPayCount != null && bulkPayCount > 0 ? (
            <Button type="button" size="sm" variant="secondary" onClick={onBulkPay}>
              <Wallet className="h-4 w-4 ml-1" />
              دفع جماعي ({bulkPayCount})
            </Button>
          ) : undefined
        }
      />

      <ContentCard noPadding>
        <DataTable
          columns={columns}
          data={invoices?.items ?? []}
          getRowId={(r) => r.id}
          isLoading={invoicesLoading}
          onRowClick={(r) => onPreview(r.id)}
          emptyState={
            <EmptyState
              title={emptyState.title}
              description={emptyState.description}
              icon={FileText}
              action={emptyState.action}
            />
          }
        />
        {invoices && (
          <DataTablePagination
            pagination={{
              page: invoices.page,
              pageSize: 15,
              totalItems: invoices.totalItems,
              totalPages: invoices.totalPages,
              hasNext: invoices.page < invoices.totalPages,
              hasPrevious: invoices.page > 1,
            }}
            onPageChange={onPageChange}
            isFetching={isFetching}
            itemLabel="فاتورة"
          />
        )}
      </ContentCard>
    </div>
  );
}
