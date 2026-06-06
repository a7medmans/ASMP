"use client";

import { useState } from "react";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { ContentCard, DataTable, DataTablePagination, EmptyState, type ColumnDef } from "@/components/shared";
import { salesApi, type SalesInvoiceListItem } from "@/lib/api/sales";
import { queryKeys } from "@/lib/query/keys";
import { formatCurrency } from "@/lib/utils";
import { SalesInvoiceStatusChip } from "@/components/sales/sales-invoice-status-chip";
import { Button } from "@/components/ui/button";

type Props = {
  customerId?: number;
  vehicleId?: number;
};

export function SalesEntityInvoicesPanel({ customerId, vehicleId }: Props) {
  const [page, setPage] = useState(1);

  const { data, isLoading } = useQuery({
    queryKey: queryKeys.sales.invoices({
      page,
      customerId,
      vehicleId,
      scope: "entity",
    }),
    queryFn: () =>
      salesApi.listInvoices({
        page,
        pageSize: 10,
        customerId,
        vehicleId,
        outstandingOnly: false,
        overdueOnly: false,
        dueTodayOnly: false,
      }),
    enabled: (customerId != null && customerId > 0) || (vehicleId != null && vehicleId > 0),
  });

  const columns: ColumnDef<SalesInvoiceListItem>[] = [
    {
      id: "num",
      header: "الفاتورة",
      cell: (r) => (
        <Link href={`/sales/${r.id}`} className="text-primary hover:underline font-medium">
          {r.invoiceNumber}
        </Link>
      ),
    },
    { id: "date", header: "التاريخ", cell: (r) => r.invoiceDate },
    {
      id: "total",
      header: "المبلغ",
      cell: (r) => (
        <div className="tabular-nums">
          <p>{formatCurrency(r.grandTotal)}</p>
          {r.balanceDue > 0.01 && (
            <p className="text-xs text-amber-600">متبقي {formatCurrency(r.balanceDue)}</p>
          )}
        </div>
      ),
    },
    { id: "status", header: "الحالة", cell: (r) => <SalesInvoiceStatusChip invoice={r} /> },
  ];

  const listHref =
    customerId != null
      ? `/sales?customerId=${customerId}`
      : vehicleId != null
        ? `/sales?vehicleId=${vehicleId}`
        : "/sales";

  return (
    <ContentCard
      title="فواتير المبيعات"
      toolbar={
        <Button asChild variant="outline" size="sm">
          <Link href={listHref}>عرض الكل في المبيعات</Link>
        </Button>
      }
    >
      <DataTable
        columns={columns}
        data={data?.items ?? []}
        getRowId={(r) => r.id}
        isLoading={isLoading}
        emptyState={<EmptyState title="لا توجد فواتير" description="لم تُسجّل فواتير مبيعات بعد" />}
      />
      {data && data.totalPages > 1 && (
        <DataTablePagination
          pagination={{
            page: data.page,
            pageSize: 10,
            totalItems: data.totalItems,
            totalPages: data.totalPages,
            hasNext: data.page < data.totalPages,
            hasPrevious: data.page > 1,
          }}
          onPageChange={setPage}
          itemLabel="فاتورة"
        />
      )}
    </ContentCard>
  );
}
