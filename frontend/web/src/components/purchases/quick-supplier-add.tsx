"use client";

import { useEffect, useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { RefreshCw, Truck } from "lucide-react";
import { purchasesApi } from "@/lib/api/purchases";
import { queryKeys } from "@/lib/query/keys";
import { suggestSupplierCode } from "@/lib/purchases/suggest-supplier-code";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { FormField, FormSection, FormActions, toast } from "@/components/shared";

type QuickSupplierAddProps = {
  onCreated: (supplier: { id: number; name: string; nameAr?: string | null; code: string }) => void;
  open?: boolean;
  onOpenChange?: (open: boolean) => void;
  initialNameAr?: string;
  initialPhone?: string;
  /** إخفاء زر «مورد جديد» عند استخدام + من البحث */
  hideTrigger?: boolean;
};

export function QuickSupplierAdd({
  onCreated,
  open: controlledOpen,
  onOpenChange,
  initialNameAr = "",
  initialPhone = "",
  hideTrigger = false,
}: QuickSupplierAddProps) {
  const queryClient = useQueryClient();
  const [internalOpen, setInternalOpen] = useState(false);
  const open = controlledOpen ?? internalOpen;
  const setOpen = onOpenChange ?? setInternalOpen;

  const [code, setCode] = useState("");
  const [nameAr, setNameAr] = useState("");
  const [phone, setPhone] = useState("");
  const [paymentTermsDays, setPaymentTermsDays] = useState("30");
  const [codeTouched, setCodeTouched] = useState(false);
  const [errors, setErrors] = useState<Record<string, string>>({});

  useEffect(() => {
    if (!open) return;
    setNameAr(initialNameAr);
    setPhone(initialPhone);
    setPaymentTermsDays("30");
    setCodeTouched(false);
    setCode(suggestSupplierCode(initialNameAr));
    setErrors({});
  }, [open, initialNameAr, initialPhone]);

  useEffect(() => {
    if (!open || codeTouched) return;
    setCode(suggestSupplierCode(nameAr));
  }, [nameAr, open, codeTouched]);

  const clearError = (key: string) => {
    if (errors[key]) setErrors((p) => ({ ...p, [key]: "" }));
  };

  const mutation = useMutation({
    mutationFn: () =>
      purchasesApi.suppliers.create({
        code: code.trim().toUpperCase(),
        name: nameAr.trim(),
        nameAr: nameAr.trim(),
        phone: phone.trim() || null,
        paymentTermsDays: Number(paymentTermsDays) || 30,
      }),
    onSuccess: (saved) => {
      toast.success("تم إضافة المورد وربطه بالفاتورة");
      queryClient.invalidateQueries({ queryKey: queryKeys.purchases.all });
      onCreated({
        id: saved.id,
        name: saved.nameAr ?? saved.name,
        nameAr: saved.nameAr,
        code: saved.code,
      });
      setOpen(false);
    },
    onError: (err: Error) => toast.error(err.message),
  });

  const handleSave = () => {
    const next: Record<string, string> = {};
    if (!code.trim()) next.code = "رمز المورد مطلوب";
    if (!nameAr.trim()) next.nameAr = "اسم المورد مطلوب";
    if (!phone.trim()) next.phone = "الجوال مطلوب للتواصل";
    const terms = Number(paymentTermsDays);
    if (!Number.isFinite(terms) || terms < 1) next.paymentTermsDays = "أدخل مدة سداد صالحة";
    if (Object.keys(next).length > 0) {
      setErrors(next);
      return;
    }
    mutation.mutate();
  };

  if (!open) {
    if (hideTrigger) return null;
    return (
      <Button type="button" variant="outline" size="sm" className="gap-1.5" onClick={() => setOpen(true)}>
        <Truck className="size-4" />
        مورد جديد
      </Button>
    );
  }

  return (
    <div className="rounded-xl border border-dashed border-primary/40 bg-primary/5 p-4 space-y-4">
      <div className="flex items-start gap-3">
        <div className="p-2 rounded-lg bg-primary/10 text-primary shrink-0">
          <Truck className="size-4" />
        </div>
        <div className="min-w-0">
          <p className="text-sm font-medium">إضافة مورد سريعة</p>
          <p className="text-xs text-muted-foreground mt-0.5">
            الحقول الأساسية فقط — يُربط المورد بالفاتورة مباشرة. يمكنك تعديل التفاصيل لاحقاً.
          </p>
        </div>
      </div>

      <FormSection columns={2}>
        <FormField htmlFor="quick-supplier-name" label="اسم المورد" required error={errors.nameAr}>
          <Input
            id="quick-supplier-name"
            value={nameAr}
            placeholder="مثال: شركة قطع الغيار"
            onChange={(e) => {
              setNameAr(e.target.value);
              clearError("nameAr");
            }}
          />
        </FormField>

        <FormField
          htmlFor="quick-supplier-code"
          label="الرمز"
          required
          error={errors.code}
          hint="يُقترح تلقائياً من الاسم"
        >
          <div className="flex gap-2">
            <Input
              id="quick-supplier-code"
              dir="ltr"
              value={code}
              placeholder="SUP-001"
              className="flex-1 min-w-0 font-mono text-sm"
              onChange={(e) => {
                setCodeTouched(true);
                setCode(e.target.value.toUpperCase());
                clearError("code");
              }}
            />
            <Button
              type="button"
              variant="outline"
              size="sm"
              className="shrink-0 gap-1"
              onClick={() => {
                setCodeTouched(false);
                setCode(suggestSupplierCode(nameAr));
              }}
            >
              <RefreshCw className="size-3.5" />
            </Button>
          </div>
        </FormField>

        <FormField htmlFor="quick-supplier-phone" label="الجوال" required error={errors.phone}>
          <Input
            id="quick-supplier-phone"
            dir="ltr"
            type="tel"
            placeholder="05XXXXXXXX"
            value={phone}
            onChange={(e) => {
              setPhone(e.target.value);
              clearError("phone");
            }}
          />
        </FormField>

        <FormField
          htmlFor="quick-supplier-terms"
          label="مدة السداد (يوم)"
          required
          error={errors.paymentTermsDays}
        >
          <Input
            id="quick-supplier-terms"
            type="number"
            min={1}
            dir="ltr"
            value={paymentTermsDays}
            onChange={(e) => {
              setPaymentTermsDays(e.target.value);
              clearError("paymentTermsDays");
            }}
          />
        </FormField>
      </FormSection>

      <FormActions className="pt-0 border-0" onCancel={() => setOpen(false)}>
        <Button type="button" size="sm" onClick={handleSave} disabled={mutation.isPending}>
          {mutation.isPending ? "جارٍ الحفظ..." : "حفظ وربط بالفاتورة"}
        </Button>
      </FormActions>
    </div>
  );
}
