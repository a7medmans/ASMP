"use client";

import { useEffect, useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Save } from "lucide-react";

import { usersApi, type UserListItem, type UserRole } from "@/lib/api/users";
import { branchesApi } from "@/lib/api/branches";
import { queryKeys } from "@/lib/query/keys";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { Checkbox } from "@/components/ui/checkbox";
import { Label } from "@/components/ui/label";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import {
  AppDialog,
  FormField,
  FormSection,
  FormActions,
  toast,
} from "@/components/shared";
import { usePermissions } from "@/hooks/use-permissions";
import { roleNameToUserRole, userRoleOptions } from "@/lib/settings/labels";

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  user: UserListItem | null;
  onSuccess?: () => void;
};

type FormState = {
  username: string;
  email: string;
  fullName: string;
  fullNameAr: string;
  phone: string;
  password: string;
  role: UserRole;
  branchIds: number[];
  defaultBranchId: number | null;
  isGlobalAdmin: boolean;
  isActive: boolean;
};

const emptyForm = (): FormState => ({
  username: "",
  email: "",
  fullName: "",
  fullNameAr: "",
  phone: "",
  password: "",
  role: 3,
  branchIds: [],
  defaultBranchId: null,
  isGlobalAdmin: false,
  isActive: true,
});

export function UserFormDialog({ open, onOpenChange, user, onSuccess }: Props) {
  const queryClient = useQueryClient();
  const isEdit = user !== null;
  const { canManageUsers, isGlobalAdmin: sessionIsGlobalAdmin } = usePermissions();
  const [form, setForm] = useState<FormState>(emptyForm);

  const { data: branches } = useQuery({
    queryKey: queryKeys.settings.branches,
    queryFn: branchesApi.list,
    enabled: open,
  });

  const { data: userDetail, isLoading: detailLoading } = useQuery({
    queryKey: queryKeys.settings.userDetail(user?.id ?? 0),
    queryFn: () => usersApi.get(user!.id),
    enabled: open && isEdit && !!user,
  });

  const roleOptions = useMemo(
    () => (canManageUsers ? userRoleOptions : userRoleOptions.filter((r) => r.value !== 1)),
    [canManageUsers],
  );

  useEffect(() => {
    if (!open) return;
    if (isEdit && userDetail) {
      const branchIds = userDetail.branches.map((b) => b.id);
      const defaultBranch = userDetail.branches.find((b) => b.isDefault);
      setForm({
        username: userDetail.username,
        email: userDetail.email,
        fullName: userDetail.fullName,
        fullNameAr: userDetail.fullNameAr ?? "",
        phone: userDetail.phone ?? "",
        password: "",
        role: roleNameToUserRole(userDetail.roles[0] ?? "Viewer"),
        branchIds,
        defaultBranchId: defaultBranch?.id ?? userDetail.defaultBranchId ?? branchIds[0] ?? null,
        isGlobalAdmin: userDetail.isGlobalAdmin,
        isActive: userDetail.isActive,
      });
    } else if (!isEdit) {
      const activeBranches = branches?.filter((b) => b.isActive) ?? [];
      setForm({
        ...emptyForm(),
        branchIds: activeBranches.length === 1 ? [activeBranches[0].id] : [],
        defaultBranchId: activeBranches.length === 1 ? activeBranches[0].id : null,
      });
    }
  }, [open, isEdit, userDetail, branches]);

  const toggleBranch = (branchId: number, checked: boolean) => {
    setForm((prev) => {
      const branchIds = checked
        ? [...new Set([...prev.branchIds, branchId])]
        : prev.branchIds.filter((id) => id !== branchId);
      const defaultBranchId =
        prev.defaultBranchId && branchIds.includes(prev.defaultBranchId)
          ? prev.defaultBranchId
          : branchIds[0] ?? null;
      return { ...prev, branchIds, defaultBranchId };
    });
  };

  const mutation = useMutation({
    mutationFn: async () => {
      const payload = {
        email: form.email.trim(),
        fullName: form.fullName.trim(),
        fullNameAr: form.fullNameAr.trim() || null,
        phone: form.phone.trim() || null,
        role: form.role,
        defaultBranchId: form.defaultBranchId,
        branchIds: form.branchIds,
        isGlobalAdmin: canManageUsers ? form.isGlobalAdmin : false,
      };

      if (isEdit && user) {
        return usersApi.update(user.id, { ...payload, isActive: form.isActive });
      }

      if (!form.password.trim() || form.password.length < 6) {
        throw new Error("كلمة المرور مطلوبة (6 أحرف على الأقل)");
      }
      if (!form.username.trim()) {
        throw new Error("اسم المستخدم مطلوب");
      }

      return usersApi.create({
        ...payload,
        username: form.username.trim().toLowerCase(),
        password: form.password,
      });
    },
    onSuccess: () => {
      toast.success(isEdit ? "تم تحديث المستخدم" : "تم إنشاء المستخدم");
      queryClient.invalidateQueries({ queryKey: queryKeys.settings.usersAll });
      onOpenChange(false);
      onSuccess?.();
    },
    onError: (err: Error) => toast.error(err.message),
  });

  const activeBranches = branches?.filter((b) => b.isActive) ?? [];

  return (
    <AppDialog
      open={open}
      onOpenChange={onOpenChange}
      title={isEdit ? "تعديل مستخدم" : "مستخدم جديد"}
      description={isEdit ? "تحديث بيانات الحساب والدور والفروع" : "إنشاء حساب مستخدم جديد"}
      size="lg"
    >
      {isEdit && detailLoading ? (
        <p className="text-sm text-muted-foreground py-8 text-center">جارٍ التحميل…</p>
      ) : (
        <form
          onSubmit={(e) => {
            e.preventDefault();
            mutation.mutate();
          }}
        >
          <FormSection>
            {!isEdit && (
              <FormField label="اسم المستخدم" required>
                <Input
                  value={form.username}
                  onChange={(e) => setForm((f) => ({ ...f, username: e.target.value }))}
                  placeholder="مثال: cashier2"
                  dir="ltr"
                  autoComplete="off"
                />
              </FormField>
            )}

            <div className="grid gap-4 sm:grid-cols-2">
              <FormField label="الاسم الكامل" required>
                <Input
                  value={form.fullName}
                  onChange={(e) => setForm((f) => ({ ...f, fullName: e.target.value }))}
                />
              </FormField>
              <FormField label="الاسم بالعربية">
                <Input
                  value={form.fullNameAr}
                  onChange={(e) => setForm((f) => ({ ...f, fullNameAr: e.target.value }))}
                />
              </FormField>
            </div>

            <div className="grid gap-4 sm:grid-cols-2">
              <FormField label="البريد الإلكتروني" required>
                <Input
                  type="email"
                  value={form.email}
                  onChange={(e) => setForm((f) => ({ ...f, email: e.target.value }))}
                  dir="ltr"
                />
              </FormField>
              <FormField label="الجوال">
                <Input
                  value={form.phone}
                  onChange={(e) => setForm((f) => ({ ...f, phone: e.target.value }))}
                  dir="ltr"
                />
              </FormField>
            </div>

            {!isEdit && (
              <FormField label="كلمة المرور" required>
                <Input
                  type="password"
                  value={form.password}
                  onChange={(e) => setForm((f) => ({ ...f, password: e.target.value }))}
                  autoComplete="new-password"
                />
              </FormField>
            )}

            <div className="grid gap-4 sm:grid-cols-2">
              <FormField label="الدور" required>
                <Select
                  value={String(form.role)}
                  onValueChange={(v) => setForm((f) => ({ ...f, role: Number(v) as UserRole }))}
                >
                  <SelectTrigger>
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    {roleOptions.map((r) => (
                      <SelectItem key={r.value} value={String(r.value)}>
                        {r.label}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              </FormField>

              {isEdit && canManageUsers && (
                <FormField label="الحالة">
                  <Select
                    value={form.isActive ? "active" : "inactive"}
                    onValueChange={(v) => setForm((f) => ({ ...f, isActive: v === "active" }))}
                  >
                    <SelectTrigger>
                      <SelectValue />
                    </SelectTrigger>
                    <SelectContent>
                      <SelectItem value="active">نشط</SelectItem>
                      <SelectItem value="inactive">معطّل</SelectItem>
                    </SelectContent>
                  </Select>
                </FormField>
              )}
            </div>

            {canManageUsers && sessionIsGlobalAdmin && (
              <div className="flex items-center gap-2">
                <Checkbox
                  id="isGlobalAdmin"
                  checked={form.isGlobalAdmin}
                  onCheckedChange={(v) => setForm((f) => ({ ...f, isGlobalAdmin: v === true }))}
                />
                <Label htmlFor="isGlobalAdmin">مدير عام (صلاحيات كاملة على كل الفروع)</Label>
              </div>
            )}

            <FormField label="الفروع المسموحة">
              {activeBranches.length === 0 ? (
                <p className="text-sm text-muted-foreground">لا توجد فروع نشطة</p>
              ) : (
                <div className="space-y-2 rounded-md border p-3">
                  {activeBranches.map((b) => (
                    <div key={b.id} className="flex items-center justify-between gap-2">
                      <div className="flex items-center gap-2">
                        <Checkbox
                          id={`branch-${b.id}`}
                          checked={form.branchIds.includes(b.id)}
                          onCheckedChange={(v) => toggleBranch(b.id, v === true)}
                        />
                        <Label htmlFor={`branch-${b.id}`} className="font-normal">
                          {b.nameAr ?? b.name}{" "}
                          <span className="text-muted-foreground font-mono text-xs">({b.code})</span>
                        </Label>
                      </div>
                      {form.branchIds.includes(b.id) && (
                        <Button
                          type="button"
                          size="sm"
                          variant={form.defaultBranchId === b.id ? "default" : "outline"}
                          onClick={() => setForm((f) => ({ ...f, defaultBranchId: b.id }))}
                        >
                          {form.defaultBranchId === b.id ? "افتراضي" : "تعيين افتراضي"}
                        </Button>
                      )}
                    </div>
                  ))}
                </div>
              )}
            </FormField>
          </FormSection>

          <FormActions>
            <Button type="button" variant="outline" onClick={() => onOpenChange(false)}>
              إلغاء
            </Button>
            <Button type="submit" disabled={mutation.isPending}>
              <Save className="size-4 ml-1" />
              {mutation.isPending ? "جاري الحفظ…" : "حفظ"}
            </Button>
          </FormActions>
        </form>
      )}
    </AppDialog>
  );
}
