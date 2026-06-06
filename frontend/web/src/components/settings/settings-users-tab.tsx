"use client";

import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Edit, KeyRound, Plus, UserCheck, UserX } from "lucide-react";

import { usersApi, type UserListItem } from "@/lib/api/users";
import { queryKeys } from "@/lib/query/keys";
import { useDebounce } from "@/hooks/use-debounce";
import { usePermissions } from "@/hooks/use-permissions";
import { userRoleLabels } from "@/lib/settings/labels";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import {
  ContentCard,
  DataTable,
  DataTablePagination,
  EmptyState,
  FilterBar,
  SearchInput,
  SelectFilter,
  ConfirmDialog,
  AppDialog,
  FormActions,
  toast,
  type ColumnDef,
} from "@/components/shared";
import { UserFormDialog } from "./user-form-dialog";

export function SettingsUsersTab() {
  const queryClient = useQueryClient();
  const { canWriteUsers, canManageUsers } = usePermissions();
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const [statusFilter, setStatusFilter] = useState("all");
  const debouncedSearch = useDebounce(search);
  const [editUser, setEditUser] = useState<UserListItem | null>(null);
  const [showCreate, setShowCreate] = useState(false);
  const [deactivateId, setDeactivateId] = useState<number | null>(null);
  const [reactivateId, setReactivateId] = useState<number | null>(null);
  const [resetPasswordUser, setResetPasswordUser] = useState<UserListItem | null>(null);
  const [newPassword, setNewPassword] = useState("");

  const { data, isLoading } = useQuery({
    queryKey: queryKeys.settings.usersList({ page, search: debouncedSearch }),
    queryFn: () => usersApi.list({ page, pageSize: 15, search: debouncedSearch || undefined }),
  });

  const filteredItems =
    data?.items.filter((u) => {
      if (statusFilter === "active") return u.isActive;
      if (statusFilter === "inactive") return !u.isActive;
      return true;
    }) ?? [];

  const invalidate = () => queryClient.invalidateQueries({ queryKey: queryKeys.settings.usersAll });

  const deactivateMutation = useMutation({
    mutationFn: usersApi.deactivate,
    onSuccess: () => {
      toast.success("تم تعطيل المستخدم");
      invalidate();
      setDeactivateId(null);
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const reactivateMutation = useMutation({
    mutationFn: usersApi.reactivate,
    onSuccess: () => {
      toast.success("تم تفعيل المستخدم");
      invalidate();
      setReactivateId(null);
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const resetPasswordMutation = useMutation({
    mutationFn: ({ id, password }: { id: number; password: string }) => usersApi.resetPassword(id, password),
    onSuccess: () => {
      toast.success("تم تعيين كلمة المرور الجديدة");
      setResetPasswordUser(null);
      setNewPassword("");
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const columns: ColumnDef<UserListItem>[] = [
    {
      id: "name",
      header: "المستخدم",
      mobileLabel: "المستخدم",
      cell: (u) => (
        <div>
          <p className="font-medium">{u.fullName}</p>
          <p className="text-xs text-muted-foreground font-mono" dir="ltr">
            {u.username}
          </p>
        </div>
      ),
    },
    {
      id: "email",
      header: "البريد",
      hideOnMobile: true,
      cell: (u) => <span dir="ltr">{u.email}</span>,
    },
    {
      id: "role",
      header: "الدور",
      cell: (u) => {
        const roleKey = u.roles[0];
        const label =
          roleKey === "Admin"
            ? userRoleLabels[1]
            : roleKey === "Manager"
              ? userRoleLabels[2]
              : roleKey === "Cashier"
                ? userRoleLabels[3]
                : roleKey === "Technician"
                  ? userRoleLabels[4]
                  : userRoleLabels[5];
        return (
          <div className="flex flex-wrap gap-1">
            <Badge variant="secondary">{label}</Badge>
            {u.isGlobalAdmin && <Badge variant="outline">مدير عام</Badge>}
          </div>
        );
      },
    },
    {
      id: "status",
      header: "الحالة",
      cell: (u) =>
        u.isActive ? (
          <Badge className="bg-emerald-600">نشط</Badge>
        ) : (
          <Badge variant="destructive">معطّل</Badge>
        ),
    },
    {
      id: "actions",
      header: "",
      cell: (u) => (
        <div className="flex flex-wrap gap-1 justify-end">
          {canWriteUsers && (
            <Button size="sm" variant="ghost" onClick={() => setEditUser(u)}>
              <Edit className="size-4" />
            </Button>
          )}
          {canManageUsers && u.isActive && (
            <Button size="sm" variant="ghost" onClick={() => setDeactivateId(u.id)}>
              <UserX className="size-4 text-destructive" />
            </Button>
          )}
          {canManageUsers && !u.isActive && (
            <Button size="sm" variant="ghost" onClick={() => setReactivateId(u.id)}>
              <UserCheck className="size-4 text-emerald-600" />
            </Button>
          )}
          {canManageUsers && (
            <Button size="sm" variant="ghost" onClick={() => setResetPasswordUser(u)}>
              <KeyRound className="size-4" />
            </Button>
          )}
        </div>
      ),
    },
  ];

  return (
    <>
      <ContentCard
        title="المستخدمون"
        description="إدارة حسابات الدخول والأدوار والفروع"
        toolbar={
          canWriteUsers ? (
            <Button size="sm" onClick={() => setShowCreate(true)}>
              <Plus className="size-4 ml-1" />
              مستخدم جديد
            </Button>
          ) : undefined
        }
      >
        <FilterBar>
          <SearchInput value={search} onChange={setSearch} placeholder="بحث بالاسم أو البريد…" />
          <SelectFilter
            label="الحالة"
            value={statusFilter}
            allLabel="كل الحالات"
            onChange={(v) => {
              setStatusFilter(v);
              setPage(1);
            }}
            options={[
              { value: "active", label: "نشط" },
              { value: "inactive", label: "معطّل" },
            ]}
          />
        </FilterBar>

        <DataTable
          columns={columns}
          data={filteredItems}
          getRowId={(u) => u.id}
          isLoading={isLoading}
          emptyState={<EmptyState title="لا مستخدمين" description="لم يتم العثور على مستخدمين" />}
        />

        {data && data.totalPages > 1 && (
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
          />
        )}
      </ContentCard>

      <UserFormDialog
        open={showCreate || editUser !== null}
        onOpenChange={(open) => {
          if (!open) {
            setShowCreate(false);
            setEditUser(null);
          }
        }}
        user={editUser}
      />

      <ConfirmDialog
        open={deactivateId !== null}
        onOpenChange={(o) => !o && setDeactivateId(null)}
        title="تعطيل المستخدم"
        description="سيتم منع المستخدم من تسجيل الدخول. يمكن إعادة التفعيل لاحقاً."
        confirmText="تعطيل"
        destructive
        onConfirm={() => deactivateId && deactivateMutation.mutate(deactivateId)}
        loading={deactivateMutation.isPending}
      />

      <ConfirmDialog
        open={reactivateId !== null}
        onOpenChange={(o) => !o && setReactivateId(null)}
        title="تفعيل المستخدم"
        description="سيتمكن المستخدم من تسجيل الدخول مجدداً."
        confirmText="تفعيل"
        onConfirm={() => reactivateId && reactivateMutation.mutate(reactivateId)}
        loading={reactivateMutation.isPending}
      />

      <AppDialog
        open={resetPasswordUser !== null}
        onOpenChange={(open) => {
          if (!open) {
            setResetPasswordUser(null);
            setNewPassword("");
          }
        }}
        title="إعادة تعيين كلمة المرور"
        description={resetPasswordUser ? `المستخدم: ${resetPasswordUser.fullName}` : undefined}
      >
        <div className="space-y-4">
          <Input
            type="password"
            placeholder="كلمة المرور الجديدة (6 أحرف على الأقل)"
            value={newPassword}
            onChange={(e) => setNewPassword(e.target.value)}
          />
          <FormActions>
            <Button
              type="button"
              variant="outline"
              onClick={() => {
                setResetPasswordUser(null);
                setNewPassword("");
              }}
            >
              إلغاء
            </Button>
            <Button
              type="button"
              disabled={resetPasswordMutation.isPending}
              onClick={() => {
                if (resetPasswordUser && newPassword.length >= 6) {
                  resetPasswordMutation.mutate({ id: resetPasswordUser.id, password: newPassword });
                } else {
                  toast.error("كلمة المرور يجب أن تكون 6 أحرف على الأقل");
                }
              }}
            >
              {resetPasswordMutation.isPending ? "جاري التعيين…" : "تعيين"}
            </Button>
          </FormActions>
        </div>
      </AppDialog>
    </>
  );
}
