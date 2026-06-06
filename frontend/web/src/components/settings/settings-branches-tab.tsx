"use client";

import { useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Building2, Edit, Plus, Power } from "lucide-react";

import { branchesApi, type BranchListItem } from "@/lib/api/branches";
import { queryKeys } from "@/lib/query/keys";
import { useDebounce } from "@/hooks/use-debounce";
import { usePermissions } from "@/hooks/use-permissions";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  ContentCard,
  DataTable,
  EmptyState,
  FilterBar,
  SearchInput,
  SelectFilter,
  ConfirmDialog,
  toast,
  type ColumnDef,
} from "@/components/shared";
import { BranchFormDialog } from "./branch-form-dialog";

export function SettingsBranchesTab() {
  const queryClient = useQueryClient();
  const { canWriteBranches } = usePermissions();
  const [search, setSearch] = useState("");
  const [statusFilter, setStatusFilter] = useState("all");
  const debouncedSearch = useDebounce(search);
  const [editBranch, setEditBranch] = useState<BranchListItem | null>(null);
  const [showCreate, setShowCreate] = useState(false);
  const [deactivateId, setDeactivateId] = useState<number | null>(null);

  const { data, isLoading } = useQuery({
    queryKey: queryKeys.settings.branches,
    queryFn: branchesApi.list,
  });

  const filteredItems = useMemo(() => {
    const q = debouncedSearch.trim().toLowerCase();
    return (data ?? []).filter((b) => {
      if (statusFilter === "active" && !b.isActive) return false;
      if (statusFilter === "inactive" && b.isActive) return false;
      if (!q) return true;
      const haystack = [b.code, b.name, b.nameAr ?? ""].join(" ").toLowerCase();
      return haystack.includes(q);
    });
  }, [data, debouncedSearch, statusFilter]);

  const hasFilters = debouncedSearch.trim().length > 0 || statusFilter !== "all";

  const deactivateMutation = useMutation({
    mutationFn: branchesApi.deactivate,
    onSuccess: () => {
      toast.success("تم تعطيل الفرع");
      queryClient.invalidateQueries({ queryKey: queryKeys.settings.branchesAll });
      setDeactivateId(null);
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const columns: ColumnDef<BranchListItem>[] = [
    {
      id: "code",
      header: "الرمز",
      cell: (b) => <span className="font-mono font-medium">{b.code}</span>,
    },
    {
      id: "name",
      header: "الفرع",
      mobileLabel: "الفرع",
      cell: (b) => (
        <div>
          <p className="font-medium">{b.nameAr ?? b.name}</p>
          {b.nameAr && b.name !== b.nameAr && (
            <p className="text-xs text-muted-foreground">{b.name}</p>
          )}
        </div>
      ),
    },
    {
      id: "type",
      header: "النوع",
      cell: (b) =>
        b.isHeadOffice ? (
          <Badge>
            <Building2 className="size-3 ml-1" />
            مقر رئيسي
          </Badge>
        ) : (
          <Badge variant="secondary">فرع</Badge>
        ),
    },
    {
      id: "users",
      header: "المستخدمون",
      hideOnMobile: true,
      cell: (b) => b.activeUserCount,
    },
    {
      id: "status",
      header: "الحالة",
      cell: (b) =>
        b.isActive ? (
          <Badge className="bg-emerald-600">نشط</Badge>
        ) : (
          <Badge variant="destructive">معطّل</Badge>
        ),
    },
    {
      id: "actions",
      header: "",
      cell: (b) =>
        canWriteBranches ? (
          <div className="flex gap-1 justify-end">
            <Button size="sm" variant="ghost" onClick={() => setEditBranch(b)}>
              <Edit className="size-4" />
            </Button>
            {b.isActive && !b.isHeadOffice && (
              <Button size="sm" variant="ghost" onClick={() => setDeactivateId(b.id)}>
                <Power className="size-4 text-destructive" />
              </Button>
            )}
          </div>
        ) : null,
    },
  ];

  return (
    <>
      <ContentCard
        title="الفروع"
        description="فروع مركز الخدمة وربط المستخدمين بها"
        toolbar={
          canWriteBranches ? (
            <Button size="sm" onClick={() => setShowCreate(true)}>
              <Plus className="size-4 ml-1" />
              فرع جديد
            </Button>
          ) : undefined
        }
      >
        <FilterBar>
          <SearchInput
            value={search}
            onChange={setSearch}
            placeholder="بحث بالرمز أو الاسم…"
          />
          <SelectFilter
            label="الحالة"
            value={statusFilter}
            allLabel="كل الحالات"
            onChange={setStatusFilter}
            options={[
              { value: "active", label: "نشط" },
              { value: "inactive", label: "معطّل" },
            ]}
          />
        </FilterBar>

        <DataTable
          columns={columns}
          data={filteredItems}
          getRowId={(b) => b.id}
          isLoading={isLoading}
          emptyState={
            hasFilters ? (
              <EmptyState
                title="لا نتائج"
                description="جرّب تغيير البحث أو فلتر الحالة"
              />
            ) : (
              <EmptyState title="لا فروع" description="أضف فرعاً جديداً للبدء" />
            )
          }
        />
      </ContentCard>

      <BranchFormDialog
        open={showCreate || editBranch !== null}
        onOpenChange={(open) => {
          if (!open) {
            setShowCreate(false);
            setEditBranch(null);
          }
        }}
        branch={editBranch}
      />

      <ConfirmDialog
        open={deactivateId !== null}
        onOpenChange={(o) => !o && setDeactivateId(null)}
        title="تعطيل الفرع"
        description="لا يمكن تعطيل فرع مرتبط بمستخدمين نشطين."
        confirmText="تعطيل"
        destructive
        onConfirm={() => deactivateId && deactivateMutation.mutate(deactivateId)}
        loading={deactivateMutation.isPending}
      />
    </>
  );
}
