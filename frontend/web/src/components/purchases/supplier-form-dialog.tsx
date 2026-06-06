"use client";

import { useEffect, useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { RefreshCw, Save } from "lucide-react";
import {
  purchasesApi,
  type SupplierDetail,
  type SupplierListItem,
} from "@/lib/api/purchases";
import { queryKeys } from "@/lib/query/keys";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { Button } from "@/components/ui/button";
import { Label } from "@/components/ui/label";
import {
  AppDialog,
  FormField,
  FormSection,
  FormActions,
  toast,
} from "@/components/shared";
import { suggestSupplierCode } from "@/lib/purchases/suggest-supplier-code";

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  supplier: SupplierListItem | SupplierDetail | null;
  onSuccess?: (supplier: SupplierDetail) => void;
};

type FormState = {
  code: string;
  name: string;
  nameAr: string;
  contactPerson: string;
  phone: string;
  email: string;
  taxNumber: string;
  paymentTermsDays: string;
  notes: string;
  isActive: boolean;
};

const empty: FormState = {
  code: "",
  name: "",
  nameAr: "",
  contactPerson: "",
  phone: "",
  email: "",
  taxNumber: "",
  paymentTermsDays: "30",
  notes: "",
  isActive: true,
};

export function SupplierFormDialog({ open, onOpenChange, supplier, onSuccess }: Props) {
  const queryClient = useQueryClient();
  const isEdit = supplier !== null;
  const [form, setForm] = useState<FormState>(empty);
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [codeTouched, setCodeTouched] = useState(false);

  useEffect(() => {
    if (!open) return;
    if (supplier) {
      const detail = supplier as SupplierDetail;
      setForm({
        code: supplier.code,
        name: supplier.name,
        nameAr: supplier.nameAr ?? "",
        contactPerson: detail.contactPerson ?? "",
        phone: supplier.phone ?? "",
        email: detail.email ?? "",
        taxNumber: detail.taxNumber ?? "",
        paymentTermsDays: String(detail.paymentTermsDays ?? 30),
        notes: detail.notes ?? "",
        isActive: supplier.isActive ?? true,
      });
    } else {
      setForm(empty);
    }
    setErrors({});
    setCodeTouched(false);
  }, [supplier, open]);

  useEffect(() => {
    if (!open || isEdit || codeTouched) return;
    setForm((prev) => ({
      ...prev,
      code: suggestSupplierCode(prev.nameAr, prev.name),
    }));
  }, [form.nameAr, form.name, open, isEdit, codeTouched]);

  const patchForm = (patch: Partial<FormState>) => {
    setForm((prev) => ({ ...prev, ...patch }));
    const keys = Object.keys(patch);
    if (keys.length > 0) {
      setErrors((prev) => {
        const next = { ...prev };
        keys.forEach((k) => delete next[k]);
        return next;
      });
    }
  };

  const mutation = useMutation({
    mutationFn: async () => {
      const nameAr = form.nameAr.trim();
      const name = form.name.trim() || nameAr;
      const payload = {
        code: form.code.trim(),
        name,
        nameAr: nameAr || name,
        contactPerson: form.contactPerson.trim() || null,
        phone: form.phone.trim() || null,
        email: form.email.trim() || null,
        taxNumber: form.taxNumber.trim() || null,
        paymentTermsDays: Number(form.paymentTermsDays) || 30,
        notes: form.notes.trim() || null,
        ...(isEdit ? { isActive: form.isActive } : {}),
      };

      if (isEdit && supplier) {
        return purchasesApi.suppliers.update(supplier.id, payload);
      }
      return purchasesApi.suppliers.create(payload);
    },
    onSuccess: (saved) => {
      toast.success(isEdit ? "تم تحديث المورد" : "تمت إضافة المورد");
      queryClient.invalidateQueries({ queryKey: queryKeys.purchases.all });
      onOpenChange(false);
      onSuccess?.(saved);
    },
    onError: (err: Error) => toast.error(err.message),
  });

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    const next: Record<string, string> = {};
    if (!form.code.trim()) next.code = "رمز المورد مطلوب";
    if (!form.nameAr.trim() && !form.name.trim()) next.nameAr = "اسم المورد مطلوب";
    const terms = Number(form.paymentTermsDays);
    if (!Number.isFinite(terms) || terms < 1) next.paymentTermsDays = "أدخل مدة سداد صالحة";
    if (Object.keys(next).length > 0) {
      setErrors(next);
      return;
    }
    mutation.mutate();
  };

  const suggestCode = () => {
    setCodeTouched(false);
    patchForm({ code: suggestSupplierCode(form.nameAr, form.name) });
  };

  return (
    <AppDialog
      open={open}
      onOpenChange={onOpenChange}
      title={isEdit ? "تعديل مورد" : "مورد جديد"}
      description={
        isEdit
          ? "عدّل بيانات المورد وشروط الدفع."
          : "أدخل البيانات الأساسية — يمكنك إكمال التفاصيل لاحقاً من ملف المورد."
      }
      size="lg"
    >
      <form onSubmit={handleSubmit} className="space-y-6">
        {isEdit && (
          <div className="flex items-center justify-between rounded-lg border bg-muted/40 px-4 py-3">
            <div>
              <p className="text-sm font-medium">حالة المورد</p>
              <p className="text-xs text-muted-foreground mt-0.5">
                {form.isActive ? "نشط — يظهر في البحث والفواتير" : "غير نشط — مخفي من القوائم"}
              </p>
            </div>
            <div className="flex items-center gap-2">
              <input
                id="supplierActive"
                type="checkbox"
                checked={form.isActive}
                onChange={(e) => patchForm({ isActive: e.target.checked })}
                className="size-4 rounded border border-input accent-primary"
              />
              <Label htmlFor="supplierActive" className="text-sm font-normal cursor-pointer">
                {form.isActive ? "نشط" : "موقوف"}
              </Label>
            </div>
          </div>
        )}

        <FormSection title="البيانات الأساسية" description="الاسم والرمز ومدة السداد" columns={2}>
          <FormField label="اسم المورد" htmlFor="supplierNameAr" required error={errors.nameAr}>
            <Input
              id="supplierNameAr"
              value={form.nameAr}
              placeholder="مثال: شركة الزيوت المتحدة"
              onChange={(e) => patchForm({ nameAr: e.target.value })}
            />
          </FormField>
          <FormField label="الاسم (إنجليزي — اختياري)" htmlFor="supplierName">
            <Input
              id="supplierName"
              dir="ltr"
              value={form.name}
              onChange={(e) => patchForm({ name: e.target.value })}
              placeholder="United Oils Co."
            />
          </FormField>
          <FormField
            label="الرمز"
            htmlFor="supplierCode"
            required
            error={errors.code}
            hint={isEdit ? undefined : "معرّف داخلي للبحث — يُقترح من الاسم"}
          >
            <div className="flex gap-2">
              <Input
                id="supplierCode"
                dir="ltr"
                value={form.code}
                className="flex-1 min-w-0 font-mono text-sm"
                onChange={(e) => {
                  setCodeTouched(true);
                  patchForm({ code: e.target.value.toUpperCase() });
                }}
                placeholder="SUP-OILS"
              />
              {!isEdit && (
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  className="shrink-0 gap-1.5"
                  onClick={suggestCode}
                >
                  <RefreshCw className="size-3.5" />
                  اقتراح
                </Button>
              )}
            </div>
          </FormField>
          <FormField
            label="مدة السداد (يوم)"
            htmlFor="paymentTermsDays"
            required
            error={errors.paymentTermsDays}
            hint="عدد أيام الائتمان قبل استحقاق الدفع"
          >
            <Input
              id="paymentTermsDays"
              type="number"
              min={1}
              dir="ltr"
              value={form.paymentTermsDays}
              onChange={(e) => patchForm({ paymentTermsDays: e.target.value })}
            />
          </FormField>
        </FormSection>

        <FormSection title="التواصل" description="اختياري — لتسهيل المتابعة والتواصل" columns={2}>
          <FormField label="الجوال" htmlFor="supplierPhone">
            <Input
              id="supplierPhone"
              dir="ltr"
              type="tel"
              value={form.phone}
              onChange={(e) => patchForm({ phone: e.target.value })}
              placeholder="05XXXXXXXX"
            />
          </FormField>
          <FormField label="البريد الإلكتروني" htmlFor="supplierEmail">
            <Input
              id="supplierEmail"
              dir="ltr"
              type="email"
              value={form.email}
              onChange={(e) => patchForm({ email: e.target.value })}
              placeholder="info@supplier.com"
            />
          </FormField>
          <FormField label="مسؤول التواصل" htmlFor="contactPerson">
            <Input
              id="contactPerson"
              value={form.contactPerson}
              onChange={(e) => patchForm({ contactPerson: e.target.value })}
              placeholder="اسم الشخص المسؤول"
            />
          </FormField>
          <FormField label="الرقم الضريبي" htmlFor="taxNumber">
            <Input
              id="taxNumber"
              dir="ltr"
              value={form.taxNumber}
              onChange={(e) => patchForm({ taxNumber: e.target.value })}
              placeholder="3XXXXXXXXXXXXX3"
            />
          </FormField>
        </FormSection>

        <FormSection title="ملاحظات" columns={2}>
          <FormField label="ملاحظات داخلية (اختياري)" htmlFor="supplierNotes" className="sm:col-span-2">
            <Textarea
              id="supplierNotes"
              rows={2}
              value={form.notes}
              placeholder="ملاحظات للفريق — لا تظهر للمورد"
              className="resize-none"
              onChange={(e) => patchForm({ notes: e.target.value })}
            />
          </FormField>
        </FormSection>

        <FormActions onCancel={() => onOpenChange(false)} isSubmitting={mutation.isPending}>
          <Button type="submit" disabled={mutation.isPending}>
            <Save className="size-4" />
            {mutation.isPending ? "جارٍ الحفظ..." : isEdit ? "حفظ التعديلات" : "إضافة المورد"}
          </Button>
        </FormActions>
      </form>
    </AppDialog>
  );
}
