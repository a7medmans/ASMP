"use client";

import { useEffect, useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { Save } from "lucide-react";

import {
  customersApi,
  type CustomerDetail,
  type CustomerListItem,
  type CreateCustomerRequest,
  type CustomerType,
} from "@/lib/api/customers";
import { queryKeys } from "@/lib/query/keys";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { Button } from "@/components/ui/button";
import {
  AppDialog,
  FormField,
  FormSection,
  FormActions,
  toast,
} from "@/components/shared";
import {
  createCustomerFormSchema,
  updateCustomerFormSchema,
} from "@/lib/validations/customer.schema";
import { cn } from "@/lib/utils";

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  customer: CustomerListItem | null;
  onSuccess?: () => void;
};

type FormState = {
  type: CustomerType;
  displayName: string;
  displayNameAr: string;
  email: string;
  phone: string;
  taxNumber: string;
  notes: string;
  creditLimit: string;
};

const empty: FormState = {
  type: 1,
  displayName: "",
  displayNameAr: "",
  email: "",
  phone: "",
  taxNumber: "",
  notes: "",
  creditLimit: "0",
};

export function CustomerFormDialog({ open, onOpenChange, customer, onSuccess }: Props) {
  const queryClient = useQueryClient();
  const isEdit = customer !== null;
  const [form, setForm] = useState<FormState>(empty);
  const [nameError, setNameError] = useState<string>();
  const [phoneError, setPhoneError] = useState<string>();

  useEffect(() => {
    if (customer) {
      const detail = customer as CustomerDetail;
      setForm({
        type: customer.type,
        displayName: customer.displayName,
        displayNameAr: customer.displayNameAr ?? "",
        email: customer.email ?? "",
        phone: customer.phone ?? "",
        taxNumber: detail.taxNumber ?? "",
        notes: detail.notes ?? "",
        creditLimit: customer.creditLimit.toString(),
      });
    } else {
      setForm(empty);
    }
    setNameError(undefined);
    setPhoneError(undefined);
  }, [customer, open]);

  const mutation = useMutation({
    mutationFn: async () => {
      const payload: CreateCustomerRequest = {
        type: form.type,
        displayName: form.displayName.trim(),
        displayNameAr: form.displayNameAr.trim() || null,
        email: form.email.trim() || null,
        phone: isEdit ? form.phone.trim() || null : form.phone.trim(),
        taxNumber: form.taxNumber.trim() || null,
        notes: form.notes.trim() || null,
        creditLimit: parseFloat(form.creditLimit) || 0,
      };
      if (isEdit && customer) {
        return customersApi.update(customer.id, { ...payload, creditLimit: payload.creditLimit ?? 0 });
      }
      return customersApi.create(payload);
    },
    onSuccess: () => {
      toast.success(isEdit ? "تم تحديث بيانات العميل" : "تمت إضافة العميل بنجاح");
      queryClient.invalidateQueries({ queryKey: queryKeys.customers.all });
      onOpenChange(false);
      onSuccess?.();
    },
    onError: (err: Error) => toast.error(err.message),
  });

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    const schema = isEdit ? updateCustomerFormSchema : createCustomerFormSchema;
    const parsed = schema.safeParse({
      type: form.type,
      displayName: form.displayName,
      displayNameAr: form.displayNameAr || undefined,
      email: form.email || undefined,
      phone: form.phone,
      taxNumber: form.taxNumber || undefined,
      notes: form.notes || undefined,
      creditLimit: form.creditLimit,
    });
    if (!parsed.success) {
      const errors = parsed.error.flatten().fieldErrors;
      setNameError(errors.displayName?.[0]);
      setPhoneError(errors.phone?.[0]);
      if (errors.email?.[0]) toast.error(errors.email[0]);
      return;
    }
    mutation.mutate();
  };

  return (
    <AppDialog
      open={open}
      onOpenChange={onOpenChange}
      title={isEdit ? "تعديل بيانات عميل" : "إضافة عميل جديد"}
      description="أدخل بيانات العميل أدناه. الحقول المعلّمة بـ * مطلوبة."
      size="xl"
    >
      <form onSubmit={handleSubmit} className="space-y-6">
        <div className="grid grid-cols-2 gap-3" role="radiogroup" aria-label="نوع العميل">
          {([
            { type: 1 as CustomerType, label: "👤 عميل فرد" },
            { type: 2 as CustomerType, label: "🏢 شركة" },
          ]).map(({ type, label }) => (
            <button
              key={type}
              type="button"
              role="radio"
              aria-checked={form.type === type}
              onClick={() => setForm((f) => ({ ...f, type }))}
              className={cn(
                "p-3 border rounded-lg text-sm font-medium transition-all focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring",
                form.type === type ? "border-primary bg-primary/10 text-primary" : "hover:bg-accent",
              )}
            >
              {label}
            </button>
          ))}
        </div>

        <FormSection columns={2}>
          <FormField label="الاسم" htmlFor="displayName" required error={nameError}>
            <Input
              id="displayName"
              value={form.displayName}
              onChange={(e) => {
                setForm({ ...form, displayName: e.target.value });
                if (nameError) setNameError(undefined);
              }}
            />
          </FormField>
          <FormField label="الاسم (إنجليزي/بديل)" htmlFor="displayNameAr">
            <Input
              id="displayNameAr"
              dir="ltr"
              value={form.displayNameAr}
              onChange={(e) => setForm({ ...form, displayNameAr: e.target.value })}
            />
          </FormField>
          <FormField label="الجوال" htmlFor="phone" required={!isEdit} error={phoneError}>
            <Input
              id="phone"
              dir="ltr"
              type="tel"
              required={!isEdit}
              placeholder="05XXXXXXXX"
              value={form.phone}
              onChange={(e) => {
                setForm({ ...form, phone: e.target.value });
                if (phoneError) setPhoneError(undefined);
              }}
            />
          </FormField>
          <FormField label="البريد الإلكتروني" htmlFor="email">
            <Input
              id="email"
              type="email"
              dir="ltr"
              value={form.email}
              onChange={(e) => setForm({ ...form, email: e.target.value })}
            />
          </FormField>
          {form.type === 2 && (
            <FormField label="الرقم الضريبي" htmlFor="taxNumber" className="sm:col-span-2">
              <Input
                id="taxNumber"
                dir="ltr"
                placeholder="3001234567XXXXX"
                value={form.taxNumber}
                onChange={(e) => setForm({ ...form, taxNumber: e.target.value })}
              />
            </FormField>
          )}
          <FormField label="الحد الائتماني (ر.س)" htmlFor="creditLimit" className="sm:col-span-2">
            <Input
              id="creditLimit"
              type="number"
              step="0.01"
              min="0"
              dir="ltr"
              value={form.creditLimit}
              onChange={(e) => setForm({ ...form, creditLimit: e.target.value })}
            />
          </FormField>
          <FormField label="ملاحظات" htmlFor="notes" className="sm:col-span-2">
            <Textarea
              id="notes"
              rows={3}
              value={form.notes}
              onChange={(e) => setForm({ ...form, notes: e.target.value })}
            />
          </FormField>
        </FormSection>

        <FormActions
          onCancel={() => onOpenChange(false)}
          isSubmitting={mutation.isPending}
          submitLabel={isEdit ? "حفظ التعديلات" : "إضافة العميل"}
        >
          <Button type="submit" disabled={mutation.isPending}>
            <Save className="size-4" />
            {mutation.isPending ? "جارٍ الحفظ..." : isEdit ? "حفظ التعديلات" : "إضافة العميل"}
          </Button>
        </FormActions>
      </form>
    </AppDialog>
  );
}
