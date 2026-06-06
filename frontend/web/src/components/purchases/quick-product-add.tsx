"use client";

import { useEffect, useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { productsApi } from "@/lib/api/inventory";
import { queryKeys } from "@/lib/query/keys";
import {
  buildProductPayload,
  productFormFromName,
  validateProductForm,
  type ProductFormValues,
} from "@/lib/inventory/product-form";
import { ProductEssentialFields } from "@/components/inventory/product-essential-fields";
import { Button } from "@/components/ui/button";
import { FormActions, toast } from "@/components/shared";

type QuickProductAddProps = {
  onCreated: (product: { id: number; name: string; nameAr?: string | null; sku: string }) => void;
  open?: boolean;
  onOpenChange?: (open: boolean) => void;
  initialNameAr?: string;
  hideTrigger?: boolean;
};

export function QuickProductAdd({
  onCreated,
  open: controlledOpen,
  onOpenChange,
  initialNameAr = "",
  hideTrigger = false,
}: QuickProductAddProps) {
  const queryClient = useQueryClient();
  const [internalOpen, setInternalOpen] = useState(false);
  const open = controlledOpen ?? internalOpen;
  const setOpen = onOpenChange ?? setInternalOpen;

  const [form, setForm] = useState<ProductFormValues>(() => productFormFromName(""));
  const [skuTouched, setSkuTouched] = useState(false);
  const [errors, setErrors] = useState<Record<string, string>>({});

  useEffect(() => {
    if (!open) return;
    setForm(productFormFromName(initialNameAr));
    setSkuTouched(false);
    setErrors({});
  }, [open, initialNameAr]);

  const patchForm = (patch: Partial<ProductFormValues>) => {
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
    mutationFn: () => productsApi.create(buildProductPayload(form)),
    onSuccess: (saved) => {
      toast.success("تم إضافة المنتج وربطه بالفاتورة");
      queryClient.invalidateQueries({ queryKey: queryKeys.inventory.all });
      onCreated({
        id: saved.id,
        name: saved.name,
        nameAr: saved.nameAr,
        sku: saved.sku,
      });
      setOpen(false);
    },
    onError: (err: Error) => toast.error(err.message),
  });

  const handleSave = () => {
    const nextErrors = validateProductForm(form);
    if (Object.keys(nextErrors).length > 0) {
      setErrors(nextErrors);
      return;
    }
    mutation.mutate();
  };

  if (!open) {
    if (hideTrigger) return null;
    return (
      <Button type="button" variant="outline" size="sm" className="gap-1.5" onClick={() => setOpen(true)}>
        منتج جديد
      </Button>
    );
  }

  return (
    <div className="rounded-xl border border-dashed border-primary/40 bg-primary/5 p-4 space-y-4">
      <div>
        <p className="text-sm font-medium">إضافة منتج سريعة</p>
        <p className="text-xs text-muted-foreground mt-1">
          أدخل البيانات الأساسية — يُضاف المنتج للفاتورة مباشرة بعد الحفظ. يمكنك تعديل التفاصيل لاحقاً من المخزون.
        </p>
      </div>

      <ProductEssentialFields
        form={form}
        onChange={patchForm}
        errors={errors}
        enabled={open}
        suggestSku
        skuTouched={skuTouched}
        onSkuTouched={setSkuTouched}
        idPrefix="quick-product"
      />

      <FormActions className="pt-0 border-0">
        <Button type="button" size="sm" onClick={handleSave} disabled={mutation.isPending}>
          {mutation.isPending ? "جارٍ الحفظ..." : "حفظ المنتج وإضافته"}
        </Button>
        <Button type="button" size="sm" variant="ghost" onClick={() => setOpen(false)}>
          إلغاء
        </Button>
      </FormActions>
    </div>
  );
}
