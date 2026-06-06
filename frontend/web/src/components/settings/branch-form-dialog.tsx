"use client";

import { useEffect, useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { Save } from "lucide-react";

import { branchesApi, type BranchListItem } from "@/lib/api/branches";
import { queryKeys } from "@/lib/query/keys";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { Checkbox } from "@/components/ui/checkbox";
import { Label } from "@/components/ui/label";
import {
  AppDialog,
  FormField,
  FormSection,
  FormActions,
  toast,
} from "@/components/shared";

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  branch: BranchListItem | null;
  onSuccess?: () => void;
};

type FormState = {
  code: string;
  name: string;
  nameAr: string;
  isHeadOffice: boolean;
  isActive: boolean;
};

const emptyForm = (): FormState => ({
  code: "",
  name: "",
  nameAr: "",
  isHeadOffice: false,
  isActive: true,
});

export function BranchFormDialog({ open, onOpenChange, branch, onSuccess }: Props) {
  const queryClient = useQueryClient();
  const isEdit = branch !== null;
  const [form, setForm] = useState<FormState>(emptyForm);

  useEffect(() => {
    if (!open) return;
    if (branch) {
      setForm({
        code: branch.code,
        name: branch.name,
        nameAr: branch.nameAr ?? "",
        isHeadOffice: branch.isHeadOffice,
        isActive: branch.isActive,
      });
    } else {
      setForm(emptyForm());
    }
  }, [open, branch]);

  const mutation = useMutation({
    mutationFn: async () => {
      if (!form.code.trim() || !form.name.trim()) {
        throw new Error("الرمز والاسم مطلوبان");
      }

      if (isEdit && branch) {
        return branchesApi.update(branch.id, {
          name: form.name.trim(),
          nameAr: form.nameAr.trim() || null,
          isHeadOffice: form.isHeadOffice,
          isActive: form.isActive,
        });
      }

      return branchesApi.create({
        code: form.code.trim().toUpperCase(),
        name: form.name.trim(),
        nameAr: form.nameAr.trim() || null,
        isHeadOffice: form.isHeadOffice,
      });
    },
    onSuccess: () => {
      toast.success(isEdit ? "تم تحديث الفرع" : "تم إنشاء الفرع");
      queryClient.invalidateQueries({ queryKey: queryKeys.settings.branchesAll });
      onOpenChange(false);
      onSuccess?.();
    },
    onError: (err: Error) => toast.error(err.message),
  });

  return (
    <AppDialog
      open={open}
      onOpenChange={onOpenChange}
      title={isEdit ? "تعديل فرع" : "فرع جديد"}
      description="بيانات الفرع الأساسية"
    >
      <form
        onSubmit={(e) => {
          e.preventDefault();
          mutation.mutate();
        }}
      >
        <FormSection>
          <div className="grid gap-4 sm:grid-cols-2">
            <FormField label="رمز الفرع" htmlFor="branch-code" required>
              <Input
                id="branch-code"
                value={form.code}
                onChange={(e) => setForm((f) => ({ ...f, code: e.target.value.toUpperCase() }))}
                disabled={isEdit}
                placeholder="BR02"
                dir="ltr"
              />
            </FormField>
            <FormField label="الاسم" htmlFor="branch-name" required>
              <Input
                id="branch-name"
                value={form.name}
                onChange={(e) => setForm((f) => ({ ...f, name: e.target.value }))}
              />
            </FormField>
          </div>

          <FormField label="الاسم بالعربية" htmlFor="branch-name-ar">
            <Input
              id="branch-name-ar"
              value={form.nameAr}
              onChange={(e) => setForm((f) => ({ ...f, nameAr: e.target.value }))}
            />
          </FormField>

          <div className="flex flex-col gap-3">
            <div className="flex items-center gap-2">
              <Checkbox
                id="isHeadOffice"
                checked={form.isHeadOffice}
                onCheckedChange={(v) => setForm((f) => ({ ...f, isHeadOffice: v === true }))}
              />
              <Label htmlFor="isHeadOffice">مقر رئيسي</Label>
            </div>

            {isEdit && (
              <div className="flex items-center gap-2">
                <Checkbox
                  id="isActive"
                  checked={form.isActive}
                  onCheckedChange={(v) => setForm((f) => ({ ...f, isActive: v === true }))}
                />
                <Label htmlFor="isActive">فرع نشط</Label>
              </div>
            )}
          </div>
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
    </AppDialog>
  );
}
