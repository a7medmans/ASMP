"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import Link from "next/link";
import { Plus, Edit, Trash2, Car, ExternalLink } from "lucide-react";

import { vehiclesApi, fuelTypeLabels, type VehicleListItem } from "@/lib/api/vehicles";
import { queryKeys } from "@/lib/query/keys";
import { useDebounce } from "@/hooks/use-debounce";
import { formatDate } from "@/lib/utils";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  PageShell,
  ContentCard,
  SearchInput,
  FilterBar,
  DataTable,
  DataTablePagination,
  EmptyState,
  ConfirmDialog,
  toast,
  type ColumnDef,
} from "@/components/shared";
import { VehicleFormDialog } from "@/components/vehicles/vehicle-form-dialog";
import { VehicleLookup } from "@/components/vehicles/vehicle-lookup";

export default function VehiclesPage() {
  const router = useRouter();
  const queryClient = useQueryClient();
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const [plateSearch, setPlateSearch] = useState("");
  const [lookupQuery, setLookupQuery] = useState("");
  const debouncedSearch = useDebounce(search);
  const debouncedPlate = useDebounce(plateSearch);
  const [editingId, setEditingId] = useState<number | null>(null);
  const [showCreate, setShowCreate] = useState(false);
  const [deletingId, setDeletingId] = useState<number | null>(null);

  const { data, isLoading, isFetching } = useQuery({
    queryKey: queryKeys.vehicles.list({ page, search: debouncedSearch, plate: debouncedPlate }),
    queryFn: () =>
      vehiclesApi.list({
        page,
        pageSize: 10,
        search: debouncedSearch || undefined,
        plate: debouncedPlate || undefined,
      }),
  });

  const deleteMutation = useMutation({
    mutationFn: vehiclesApi.delete,
    onSuccess: () => {
      toast.success("تم حذف المركبة");
      queryClient.invalidateQueries({ queryKey: queryKeys.vehicles.all });
      setDeletingId(null);
    },
    onError: (err: Error) => toast.error(err.message),
  });

  const { data: editingVehicle } = useQuery({
    queryKey: queryKeys.vehicles.detail(editingId ?? 0),
    queryFn: () => vehiclesApi.get(editingId!),
    enabled: editingId !== null,
  });

  const plateLookupMutation = useMutation({
    mutationFn: vehiclesApi.byPlate,
    onSuccess: (vehicle) => router.push(`/vehicles/${vehicle.id}`),
    onError: (err: Error) => toast.error(err.message),
  });

  const columns: ColumnDef<VehicleListItem>[] = [
    {
      id: "plate",
      header: "اللوحة",
      mobileLabel: "اللوحة",
      cell: (v) => <span className="font-mono font-medium" dir="ltr">{v.plateNumber}</span>,
    },
    {
      id: "vehicle",
      header: "المركبة",
      cell: (v) => (
        <div>
          <p className="font-medium">{[v.makeName, v.modelName].filter(Boolean).join(" ") || "—"}</p>
          {v.modelYear && <p className="text-xs text-muted-foreground">{v.modelYear}</p>}
        </div>
      ),
    },
    {
      id: "customer",
      header: "العميل",
      hideOnMobile: true,
      cell: (v) => (
        <Link href={`/customers/${v.customerId}`} className="text-primary hover:underline" onClick={(e) => e.stopPropagation()}>
          {v.customerName}
        </Link>
      ),
    },
    {
      id: "mileage",
      header: "العداد",
      mobileLabel: "العداد",
      cell: (v) => (
        <span className="tabular-nums">{v.currentMileage != null ? `${v.currentMileage.toLocaleString()} كم` : "—"}</span>
      ),
    },
    {
      id: "fuel",
      header: "الوقود",
      hideOnMobile: true,
      cell: (v) => (v.fuelType ? fuelTypeLabels[v.fuelType] : "—"),
    },
    {
      id: "status",
      header: "الحالة",
      hideOnMobile: true,
      cell: (v) => (
        <Badge variant={v.isActive ? "secondary" : "outline"}>{v.isActive ? "نشطة" : "غير نشطة"}</Badge>
      ),
    },
    {
      id: "createdAt",
      header: "التسجيل",
      hideOnMobile: true,
      cell: (v) => <span className="text-xs text-muted-foreground">{formatDate(v.createdAt)}</span>,
    },
    {
      id: "actions",
      header: "إجراءات",
      headerClassName: "text-end",
      className: "text-end",
      cell: (v) => (
        <div className="flex items-center justify-end gap-1">
          <Button
            size="icon"
            variant="ghost"
            aria-label="عرض الملف"
            onClick={(e) => {
              e.stopPropagation();
              if (!v.id) {
                toast.error("معرّف المركبة غير متوفر");
                return;
              }
              router.push(`/vehicles/${v.id}`);
            }}
          >
            <ExternalLink className="size-4" />
          </Button>
          <Button size="icon" variant="ghost" aria-label="تعديل" onClick={(e) => { e.stopPropagation(); setEditingId(v.id); }}>
            <Edit className="size-4" />
          </Button>
          <Button size="icon" variant="ghost" className="text-destructive hover:text-destructive" aria-label="حذف" onClick={(e) => { e.stopPropagation(); setDeletingId(v.id); }}>
            <Trash2 className="size-4" />
          </Button>
        </div>
      ),
    },
  ];

  return (
    <PageShell
      title="المركبات"
      description="تسجيل وإدارة مركبات العملاء"
      actions={
        <Button onClick={() => setShowCreate(true)}>
          <Plus className="size-4" />
          مركبة جديدة
        </Button>
      }
    >
      <VehicleLookup value={lookupQuery} onChange={setLookupQuery} className="max-w-xl" />

      <ContentCard
        title="قائمة المركبات"
        description={data ? `إجمالي ${data.totalItems} مركبة` : undefined}
        toolbar={
          <FilterBar>
            <SearchInput
              value={search}
              onChange={(v) => { setSearch(v); setPage(1); }}
              placeholder="بحث عام..."
              className="max-w-xs"
            />
            <SearchInput
              value={plateSearch}
              onChange={(v) => { setPlateSearch(v); setPage(1); }}
              placeholder="بحث باللوحة..."
              aria-label="بحث باللوحة"
              className="max-w-xs"
            />
            {plateSearch.trim().length >= 3 && (
              <Button variant="outline" size="sm" onClick={() => plateLookupMutation.mutate(plateSearch.trim())} disabled={plateLookupMutation.isPending}>
                بحث دقيق باللوحة
              </Button>
            )}
          </FilterBar>
        }
        noPadding
      >
        <DataTable
          columns={columns}
          data={data?.items ?? []}
          getRowId={(v) => v.id}
          isLoading={isLoading}
          onRowClick={(v) => {
            if (!v.id) {
              toast.error("معرّف المركبة غير متوفر");
              return;
            }
            router.push(`/vehicles/${v.id}`);
          }}
          emptyState={
            <EmptyState
              icon={Car}
              title="لا توجد مركبات"
              description={debouncedSearch || debouncedPlate ? "جرّب تغيير معايير البحث" : "ابدأ بتسجيل مركبة جديدة"}
              action={!debouncedSearch && !debouncedPlate ? { label: "تسجيل مركبة", onClick: () => setShowCreate(true) } : undefined}
            />
          }
        />

        {data && (
          <DataTablePagination
            pagination={{
              page: data.page,
              pageSize: data.pageSize,
              totalItems: data.totalItems,
              totalPages: data.totalPages,
              hasNext: data.hasNext,
              hasPrevious: data.hasPrevious,
            }}
            onPageChange={setPage}
            isFetching={isFetching}
            itemLabel="مركبة"
          />
        )}
      </ContentCard>

      {showCreate && <VehicleFormDialog open={showCreate} onOpenChange={setShowCreate} vehicle={null} />}

      {editingVehicle && editingId !== null && (
        <VehicleFormDialog
          open={!!editingId}
          onOpenChange={(o) => !o && setEditingId(null)}
          vehicle={editingVehicle}
        />
      )}

      <ConfirmDialog
        open={deletingId !== null}
        onOpenChange={(o) => !o && setDeletingId(null)}
        title="تأكيد الحذف"
        description="هل أنت متأكد من حذف هذه المركبة؟"
        confirmText="حذف"
        confirmIcon={<Trash2 className="size-4" />}
        destructive
        loading={deleteMutation.isPending}
        onConfirm={() => deletingId && deleteMutation.mutate(deletingId)}
      />
    </PageShell>
  );
}
