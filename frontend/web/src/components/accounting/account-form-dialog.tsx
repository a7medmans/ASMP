"use client";

import { useEffect, useState } from "react";
import { useMutation, useQuery } from "@tanstack/react-query";
import {
  Dialog,
  DialogContent,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { accountingApi } from "@/lib/api/accounting";
import { queryKeys } from "@/lib/query/keys";
import { accountTypeLabels } from "@/lib/accounting/labels";
import { toast } from "@/components/shared";

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  accountId?: number | null;
  parentOptions: { id: number; label: string }[];
  onSuccess: () => void;
};

export function AccountFormDialog({ open, onOpenChange, accountId, parentOptions, onSuccess }: Props) {
  const isEdit = accountId != null && accountId > 0;

  const { data: existing } = useQuery({
    queryKey: queryKeys.accounting.accountDetail(accountId ?? 0),
    queryFn: () => accountingApi.accounts.get(accountId!),
    enabled: open && isEdit,
  });

  const [form, setForm] = useState({
    accountCode: "",
    name: "",
    nameAr: "",
    accountTypeId: "1",
    parentId: "",
    isPostable: true,
    isActive: true,
    description: "",
  });

  useEffect(() => {
    if (!open) return;
    if (existing) {
      setForm({
        accountCode: existing.accountCode,
        name: existing.name,
        nameAr: existing.nameAr ?? "",
        accountTypeId: String(existing.accountTypeId),
        parentId: existing.parentId ? String(existing.parentId) : "",
        isPostable: existing.isPostable,
        isActive: existing.isActive,
        description: existing.description ?? "",
      });
    } else if (!isEdit) {
      setForm({
        accountCode: "",
        name: "",
        nameAr: "",
        accountTypeId: "5",
        parentId: "",
        isPostable: true,
        isActive: true,
        description: "",
      });
    }
  }, [open, existing, isEdit]);

  const save = useMutation({
    mutationFn: async () => {
      if (isEdit && accountId) {
        return accountingApi.accounts.update(accountId, {
          name: form.name.trim(),
          nameAr: form.nameAr.trim() || undefined,
          isPostable: form.isPostable,
          isActive: form.isActive,
          description: form.description.trim() || undefined,
        });
      }
      return accountingApi.accounts.create({
        accountCode: form.accountCode.trim(),
        name: form.name.trim(),
        nameAr: form.nameAr.trim() || undefined,
        accountTypeId: Number(form.accountTypeId),
        parentId: form.parentId ? Number(form.parentId) : undefined,
        isPostable: form.isPostable,
        description: form.description.trim() || undefined,
      });
    },
    onSuccess: () => {
      toast.success(isEdit ? "تم تحديث الحساب" : "تم إنشاء الحساب");
      onOpenChange(false);
      onSuccess();
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const valid = isEdit
    ? form.name.trim().length > 0
    : form.accountCode.trim().length > 0 && form.name.trim().length > 0;

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent dir="rtl" className="max-w-md">
        <DialogHeader>
          <DialogTitle>{isEdit ? "تعديل حساب" : "حساب جديد"}</DialogTitle>
        </DialogHeader>
        <div className="grid gap-3">
          {!isEdit && (
            <div>
              <Label>رمز الحساب</Label>
              <Input
                className="mt-1"
                value={form.accountCode}
                onChange={(e) => setForm({ ...form, accountCode: e.target.value })}
                placeholder="مثال: 6105"
              />
            </div>
          )}
          <div>
            <Label>الاسم (عربي)</Label>
            <Input className="mt-1" value={form.nameAr} onChange={(e) => setForm({ ...form, nameAr: e.target.value })} />
          </div>
          <div>
            <Label>الاسم (إنجليزي — اختياري)</Label>
            <Input className="mt-1" value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} />
          </div>
          {!isEdit && (
            <>
              <div>
                <Label>نوع الحساب</Label>
                <Select value={form.accountTypeId} onValueChange={(v) => setForm({ ...form, accountTypeId: v })}>
                  <SelectTrigger className="mt-1">
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    {Object.entries(accountTypeLabels).map(([id, label]) => (
                      <SelectItem key={id} value={id}>
                        {label}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              </div>
              {parentOptions.length > 0 && (
                <div>
                  <Label>الحساب الأب (اختياري)</Label>
                  <Select value={form.parentId || "none"} onValueChange={(v) => setForm({ ...form, parentId: v === "none" ? "" : v })}>
                    <SelectTrigger className="mt-1">
                      <SelectValue placeholder="بدون أب" />
                    </SelectTrigger>
                    <SelectContent>
                      <SelectItem value="none">— بدون —</SelectItem>
                      {parentOptions.map((p) => (
                        <SelectItem key={p.id} value={String(p.id)}>
                          {p.label}
                        </SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                </div>
              )}
            </>
          )}
          <div>
            <Label>الوصف</Label>
            <Input className="mt-1" value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} />
          </div>
          <label className="flex items-center gap-2 text-sm">
            <input
              type="checkbox"
              checked={form.isPostable}
              onChange={(e) => setForm({ ...form, isPostable: e.target.checked })}
            />
            قابل للترحيل
          </label>
          {isEdit && (
            <label className="flex items-center gap-2 text-sm">
              <input
                type="checkbox"
                checked={form.isActive}
                onChange={(e) => setForm({ ...form, isActive: e.target.checked })}
                disabled={existing?.isSystem}
              />
              نشط
            </label>
          )}
        </div>
        <DialogFooter>
          <Button variant="outline" onClick={() => onOpenChange(false)}>
            إلغاء
          </Button>
          <Button onClick={() => save.mutate()} disabled={!valid || save.isPending}>
            حفظ
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
