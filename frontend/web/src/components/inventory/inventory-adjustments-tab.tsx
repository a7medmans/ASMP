"use client";

import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ClipboardList, Eye, Plus, Send, Trash2 } from "lucide-react";
import type { ColumnDef } from "@/components/shared";
import {
  ContentCard,
  DataTable,
  DataTablePagination,
  EmptyState,
  FilterBar,
  ConfirmDialog,
  LoadingState,
  toast,
} from "@/components/shared";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import {
  inventoryApi,
  type AdjustmentListItem,
  type AdjustmentStatus,
} from "@/lib/api/inventory";
import { queryKeys } from "@/lib/query/keys";
import { formatDate } from "@/lib/utils";
import {
  adjustmentDeltaTone,
  adjustmentDetailQuantityHeader,
  adjustmentReasonLabels,
  adjustmentStatusLabels,
} from "@/lib/inventory/adjustment-display";
import { InventoryAdjustmentFormDialog } from "@/components/inventory/inventory-adjustment-form-dialog";
import { AppDialog } from "@/components/shared";
import { usePermissions } from "@/hooks/use-permissions";

type Props = {
  enabled?: boolean;
};

export function InventoryAdjustmentsTab({ enabled = true }: Props) {
  const queryClient = useQueryClient();
  const { canWriteInventory } = usePermissions();
  const [page, setPage] = useState(1);
  const [statusFilter, setStatusFilter] = useState<AdjustmentStatus | "all">("all");
  const [showCreate, setShowCreate] = useState(false);
  const [viewId, setViewId] = useState<number | null>(null);
  const [postId, setPostId] = useState<number | null>(null);
  const [cancelId, setCancelId] = useState<number | null>(null);

  const { data, isLoading, isFetching } = useQuery({
    queryKey: queryKeys.inventory.adjustments({ page, status: statusFilter }),
    queryFn: () =>
      inventoryApi.listAdjustments({
        page,
        pageSize: 10,
        status: statusFilter === "all" ? undefined : statusFilter,
      }),
    enabled,
  });

  const { data: detail, isLoading: detailLoading } = useQuery({
    queryKey: queryKeys.inventory.adjustmentDetail(viewId ?? 0),
    queryFn: () => inventoryApi.getAdjustment(viewId!),
    enabled: viewId != null,
  });

  const postMutation = useMutation({
    mutationFn: (id: number) => inventoryApi.postAdjustment(id),
    onSuccess: () => {
      toast.success("تم ترحيل التسوية وتحديث المخزون");
      queryClient.invalidateQueries({ queryKey: queryKeys.inventory.all });
      setPostId(null);
      setViewId(null);
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const cancelMutation = useMutation({
    mutationFn: (id: number) => inventoryApi.cancelAdjustment(id),
    onSuccess: () => {
      toast.success("تم إلغاء المسودة");
      queryClient.invalidateQueries({ queryKey: queryKeys.inventory.all });
      setCancelId(null);
      setViewId(null);
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const columns: ColumnDef<AdjustmentListItem>[] = [
    {
      id: "number",
      header: "رقم التسوية",
      mobileLabel: "التسوية",
      cell: (a) => <span className="font-mono text-xs" dir="ltr">{a.adjustmentNumber}</span>,
    },
    {
      id: "reason",
      header: "السبب",
      cell: (a) => adjustmentReasonLabels[a.reason],
    },
    {
      id: "status",
      header: "الحالة",
      cell: (a) => (
        <Badge variant={a.status === 2 ? "secondary" : "outline"}>
          {adjustmentStatusLabels[a.status]}
        </Badge>
      ),
    },
    {
      id: "lines",
      header: "الأصناف",
      hideOnMobile: true,
      cell: (a) => <span className="tabular-nums">{a.lineCount}</span>,
    },
    {
      id: "delta",
      header: "صافي الفرق",
      cell: (a) => (
        <span className={`font-mono tabular-nums font-medium ${adjustmentDeltaTone(a.totalDelta)}`}>
          {a.totalDelta > 0 ? "+" : ""}
          {a.totalDelta.toLocaleString()}
        </span>
      ),
    },
    {
      id: "date",
      header: "التاريخ",
      hideOnMobile: true,
      cell: (a) => formatDate(a.createdAt),
    },
    {
      id: "actions",
      header: "",
      className: "text-end",
      cell: (a) => (
        <div className="flex justify-end gap-1">
          <Button type="button" size="sm" variant="ghost" onClick={() => setViewId(a.id)}>
            <Eye className="size-4" />
            عرض
          </Button>
          {canWriteInventory && a.status === 1 && (
            <>
              <Button type="button" size="sm" variant="outline" onClick={() => setPostId(a.id)}>
                <Send className="size-3.5" />
                ترحيل
              </Button>
              <Button type="button" size="sm" variant="ghost" onClick={() => setCancelId(a.id)}>
                <Trash2 className="size-3.5" />
                إلغاء
              </Button>
            </>
          )}
        </div>
      ),
    },
  ];

  return (
    <>
      <ContentCard
        title="تسويات المخزون"
        toolbar={
          <FilterBar>
            <Select
              value={statusFilter === "all" ? "all" : String(statusFilter)}
              onValueChange={(v) => {
                setStatusFilter(v === "all" ? "all" : (Number(v) as AdjustmentStatus));
                setPage(1);
              }}
            >
              <SelectTrigger className="w-[160px]">
                <SelectValue placeholder="الحالة" />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="all">كل الحالات</SelectItem>
                <SelectItem value="1">مسودة</SelectItem>
                <SelectItem value="2">مُرحّلة</SelectItem>
              </SelectContent>
            </Select>
            {canWriteInventory && (
              <Button type="button" size="sm" onClick={() => setShowCreate(true)}>
                <Plus className="size-4" />
                تسوية جديدة
              </Button>
            )}
          </FilterBar>
        }
        noPadding
      >
        <DataTable
          columns={columns}
          data={data?.items ?? []}
          getRowId={(a) => a.id}
          isLoading={isLoading}
          emptyState={
            <EmptyState
              icon={ClipboardList}
              title="لا توجد تسويات"
              description="أنشئ تسوية جرد لضبط الفروقات بين النظام والعد الفعلي"
              action={
                canWriteInventory
                  ? { label: "تسوية جديدة", onClick: () => setShowCreate(true) }
                  : undefined
              }
            />
          }
        />
        {data && (
          <DataTablePagination
            pagination={data}
            onPageChange={setPage}
            isFetching={isFetching}
            itemLabel="تسوية"
          />
        )}
      </ContentCard>

      <InventoryAdjustmentFormDialog
        open={showCreate}
        onOpenChange={setShowCreate}
        onSuccess={(id) => setViewId(id)}
      />

      <AppDialog
        open={viewId != null}
        onOpenChange={(o) => !o && setViewId(null)}
        title={detail?.adjustmentNumber ?? "تفاصيل التسوية"}
        size="lg"
      >
        {detailLoading || !detail ? (
          <LoadingState label="جارٍ التحميل..." />
        ) : (
          <div className="space-y-4">
            <div className="flex flex-wrap gap-2 text-sm">
              <Badge variant={detail.status === 2 ? "secondary" : "outline"}>
                {adjustmentStatusLabels[detail.status]}
              </Badge>
              <span className="text-muted-foreground">{adjustmentReasonLabels[detail.reason]}</span>
              <span className="text-muted-foreground">· {formatDate(detail.createdAt)}</span>
              {detail.postedAt && (
                <span className="text-muted-foreground">· رُحّل {formatDate(detail.postedAt)}</span>
              )}
            </div>
            {detail.notes && <p className="text-sm text-muted-foreground">{detail.notes}</p>}

            <div className="overflow-x-auto rounded-lg border">
              <table className="w-full text-sm">
                <thead>
                  <tr className="border-b bg-muted/40 text-muted-foreground text-xs">
                    <th className="text-start py-2 px-3 font-medium">المنتج</th>
                    <th className="text-end py-2 px-3 font-medium">النظام</th>
                    <th className="text-end py-2 px-3 font-medium">
                      {detail ? adjustmentDetailQuantityHeader(detail.reason) : "بعد التسوية"}
                    </th>
                    <th className="text-end py-2 px-3 font-medium">الفرق</th>
                  </tr>
                </thead>
                <tbody>
                  {detail.lines.map((line) => (
                    <tr key={line.id} className="border-b last:border-0">
                      <td className="py-2 px-3">{line.productName}</td>
                      <td className="py-2 px-3 text-end tabular-nums">{line.systemQuantity.toLocaleString()}</td>
                      <td className="py-2 px-3 text-end tabular-nums">{line.countedQuantity.toLocaleString()}</td>
                      <td className={`py-2 px-3 text-end tabular-nums font-medium ${adjustmentDeltaTone(line.quantityDelta)}`}>
                        {line.quantityDelta > 0 ? "+" : ""}
                        {line.quantityDelta.toLocaleString()}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {canWriteInventory && detail.status === 1 && (
              <div className="flex flex-col sm:flex-row gap-2">
                <Button type="button" className="flex-1" onClick={() => setPostId(detail.id)}>
                  <Send className="size-4" />
                  ترحيل التسوية
                </Button>
                <Button type="button" variant="outline" className="flex-1" onClick={() => setCancelId(detail.id)}>
                  <Trash2 className="size-4" />
                  إلغاء المسودة
                </Button>
              </div>
            )}
          </div>
        )}
      </AppDialog>

      <ConfirmDialog
        open={postId != null}
        onOpenChange={(o) => !o && setPostId(null)}
        title="ترحيل التسوية"
        description="سيتم تسجيل حركات المخزون وفق الفروقات — لا يمكن التراجع بعد الترحيل."
        loading={postMutation.isPending}
        onConfirm={() => postId && postMutation.mutate(postId)}
      />

      <ConfirmDialog
        open={cancelId != null}
        onOpenChange={(o) => !o && setCancelId(null)}
        title="إلغاء المسودة"
        description="سيتم حذف التسوية المسودة ولن تؤثر على المخزون. لا يمكن التراجع عن هذا الإجراء."
        confirmText="إلغاء المسودة"
        destructive
        loading={cancelMutation.isPending}
        onConfirm={() => cancelId && cancelMutation.mutate(cancelId)}
      />
    </>
  );
}
