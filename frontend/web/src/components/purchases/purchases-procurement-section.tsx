"use client";

import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useRouter } from "next/navigation";
import { Plus, Package, FileInput } from "lucide-react";
import {
  ContentCard,
  DataTable,
  DataTablePagination,
  EmptyState,
  SearchInput,
  toast,
  type ColumnDef,
} from "@/components/shared";
import { Button } from "@/components/ui/button";
import {
  purchasesApi,
  type PurchaseOrderListItem,
  type GoodsReceiptListItem,
} from "@/lib/api/purchases";
import { queryKeys } from "@/lib/query/keys";
import { formatCurrency } from "@/lib/utils";
import { PurchaseOrderStatusChip, GrnStatusChip } from "@/components/purchases/purchase-order-status-chip";
import { PurchaseOrderFormDialog } from "@/components/purchases/purchase-order-form-dialog";
import { GoodsReceiptFormDialog } from "@/components/purchases/goods-receipt-form-dialog";
import { usePermissions } from "@/hooks/use-permissions";

type Props = {
  mode: "orders" | "receipts";
};

export function PurchasesProcurementSection({ mode }: Props) {
  const router = useRouter();
  const qc = useQueryClient();
  const { canWritePurchases } = usePermissions();
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const [showPoForm, setShowPoForm] = useState(false);
  const [receiveOrderId, setReceiveOrderId] = useState<number | null>(null);

  const { data: orders, isLoading: ordersLoading, isFetching: ordersFetching } = useQuery({
    queryKey: queryKeys.purchases.orders({ page, search }),
    queryFn: () => purchasesApi.orders.list({ page, pageSize: 15, search: search || undefined }),
    enabled: mode === "orders",
  });

  const { data: receipts, isLoading: receiptsLoading } = useQuery({
    queryKey: queryKeys.purchases.receipts({ page, search }),
    queryFn: () => purchasesApi.receipts.list({ page, pageSize: 15, search: search || undefined }),
    enabled: mode === "receipts",
  });

  const approve = useMutation({
    mutationFn: (id: number) => purchasesApi.orders.approve(id),
    onSuccess: () => {
      toast.success("تم اعتماد أمر الشراء");
      qc.invalidateQueries({ queryKey: queryKeys.purchases.all });
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const invoiceFromGrn = useMutation({
    mutationFn: (id: number) => purchasesApi.receipts.createInvoice(id),
    onSuccess: (inv) => {
      toast.success("تم إنشاء مسودة فاتورة من الاستلام");
      qc.invalidateQueries({ queryKey: queryKeys.purchases.all });
      router.push(`/purchases/${inv.id}`);
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const orderCols: ColumnDef<PurchaseOrderListItem>[] = [
    { id: "num", header: "رقم الأمر", cell: (r) => <span className="font-medium">{r.orderNumber}</span> },
    { id: "sup", header: "المورد", cell: (r) => r.supplierName },
    { id: "date", header: "التاريخ", cell: (r) => r.orderDate },
    { id: "total", header: "الإجمالي", cell: (r) => formatCurrency(r.grandTotal) },
    {
      id: "recv",
      header: "الاستلام",
      cell: (r) => <span className="tabular-nums">{r.receivedPercent.toFixed(0)}%</span>,
    },
    { id: "st", header: "الحالة", cell: (r) => <PurchaseOrderStatusChip status={r.status} /> },
    {
      id: "act",
      header: "",
      cell: (r) =>
        canWritePurchases ? (
          <div className="flex gap-1 justify-end">
            {r.status === 1 && (
              <Button size="sm" variant="outline" disabled={approve.isPending} onClick={() => approve.mutate(r.id)}>
                اعتماد
              </Button>
            )}
            {(r.status === 2 || r.status === 3) && r.receivedPercent < 100 && (
              <Button size="sm" onClick={() => setReceiveOrderId(r.id)}>
                <Package className="h-3 w-3 ml-1" />
                استلام
              </Button>
            )}
          </div>
        ) : null,
    },
  ];

  const receiptCols: ColumnDef<GoodsReceiptListItem>[] = [
    { id: "num", header: "رقم GRN", cell: (r) => r.grnNumber },
    { id: "po", header: "أمر الشراء", cell: (r) => r.orderNumber },
    { id: "sup", header: "المورد", cell: (r) => r.supplierName },
    { id: "date", header: "التاريخ", cell: (r) => r.receiptDate },
    { id: "qty", header: "الكمية", cell: (r) => r.totalQuantity },
    { id: "st", header: "الحالة", cell: (r) => <GrnStatusChip status={r.status} /> },
    {
      id: "act",
      header: "",
      cell: (r) =>
        canWritePurchases && r.status === 2 ? (
          <Button size="sm" variant="outline" disabled={invoiceFromGrn.isPending} onClick={() => invoiceFromGrn.mutate(r.id)}>
            <FileInput className="h-3 w-3 ml-1" />
            فاتورة
          </Button>
        ) : null,
    },
  ];

  if (mode === "orders") {
    return (
      <div className="space-y-4">
        <div className="flex justify-between gap-2 flex-wrap">
          <SearchInput value={search} onChange={(v) => { setSearch(v); setPage(1); }} placeholder="بحث برقم الأمر أو المورد..." className="max-w-sm" />
          {canWritePurchases && (
            <Button onClick={() => setShowPoForm(true)}>
              <Plus className="h-4 w-4 ml-1" />
              أمر شراء
            </Button>
          )}
        </div>
        <ContentCard noPadding>
          <DataTable
            columns={orderCols}
            data={orders?.items ?? []}
            getRowId={(r) => r.id}
            isLoading={ordersLoading}
            emptyState={<EmptyState title="لا توجد أوامر شراء" icon={Package} action={canWritePurchases ? { label: "أمر جديد", onClick: () => setShowPoForm(true) } : undefined} />}
          />
          {orders && (
            <DataTablePagination
              pagination={{
                page: orders.page,
                pageSize: 15,
                totalItems: orders.totalItems,
                totalPages: orders.totalPages,
                hasNext: orders.page < orders.totalPages,
                hasPrevious: orders.page > 1,
              }}
              onPageChange={setPage}
              isFetching={ordersFetching}
              itemLabel="أمر"
            />
          )}
        </ContentCard>
        {showPoForm && (
          <PurchaseOrderFormDialog
            open
            onOpenChange={setShowPoForm}
            onSuccess={() => qc.invalidateQueries({ queryKey: queryKeys.purchases.all })}
          />
        )}
        {receiveOrderId && (
          <GoodsReceiptFormDialog
            orderId={receiveOrderId}
            open
            onOpenChange={(o) => !o && setReceiveOrderId(null)}
            onSuccess={() => {
              qc.invalidateQueries({ queryKey: queryKeys.purchases.all });
              setReceiveOrderId(null);
            }}
          />
        )}
      </div>
    );
  }

  return (
    <div className="space-y-4">
      <SearchInput value={search} onChange={(v) => { setSearch(v); setPage(1); }} placeholder="بحث..." className="max-w-sm" />
      <ContentCard noPadding>
        <DataTable
          columns={receiptCols}
          data={receipts?.items ?? []}
          getRowId={(r) => r.id}
          isLoading={receiptsLoading}
          emptyState={<EmptyState title="لا توجد إشعارات استلام" description="أنشئ استلاماً من أمر شراء معتمد" icon={Package} />}
        />
        {receipts && (
          <DataTablePagination
            pagination={{
              page: receipts.page,
              pageSize: 15,
              totalItems: receipts.totalItems,
              totalPages: receipts.totalPages,
              hasNext: receipts.page < receipts.totalPages,
              hasPrevious: receipts.page > 1,
            }}
            onPageChange={setPage}
            itemLabel="استلام"
          />
        )}
      </ContentCard>
    </div>
  );
}
