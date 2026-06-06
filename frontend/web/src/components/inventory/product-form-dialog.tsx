"use client";

import { useEffect, useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { Save } from "lucide-react";
import { productsApi, type ProductDetail } from "@/lib/api/inventory";
import { queryKeys } from "@/lib/query/keys";
import {
  buildProductPayload,
  defaultProductFormValues,
  productFormFromDetail,
  validateProductForm,
  type ProductFormValues,
} from "@/lib/inventory/product-form";
import { ProductEssentialFields } from "@/components/inventory/product-essential-fields";
import { Button } from "@/components/ui/button";
import { AppDialog, FormActions, toast } from "@/components/shared";

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  product: ProductDetail | null;
  onSuccess?: () => void;
};

export function ProductFormDialog({ open, onOpenChange, product, onSuccess }: Props) {
  const queryClient = useQueryClient();
  const isEdit = product !== null;
  const [form, setForm] = useState<ProductFormValues>(defaultProductFormValues);
  const [skuTouched, setSkuTouched] = useState(false);
  const [errors, setErrors] = useState<Record<string, string>>({});

  useEffect(() => {
    if (!open) return;
    if (product) {
      setForm(productFormFromDetail(product));
      setSkuTouched(true);
    } else {
      setForm(defaultProductFormValues());
      setSkuTouched(false);
    }
    setErrors({});
  }, [product, open]);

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
    mutationFn: async () => {
      const payload = buildProductPayload(form, { isEdit, existingSku: product?.sku });
      if (isEdit && product) return productsApi.update(product.id, payload);
      return productsApi.create(payload);
    },
    onSuccess: () => {
      toast.success(isEdit ? "تم تحديث المنتج" : "تمت إضافة المنتج");
      queryClient.invalidateQueries({ queryKey: queryKeys.inventory.all });
      onOpenChange(false);
      onSuccess?.();
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    const nextErrors = validateProductForm(form, { isEdit });
    if (Object.keys(nextErrors).length > 0) {
      setErrors(nextErrors);
      return;
    }
    mutation.mutate();
  };

  return (
    <AppDialog
      open={open}
      onOpenChange={onOpenChange}
      title={isEdit ? "تعديل منتج" : "منتج جديد"}
      description={
        isEdit
          ? "عدّل بيانات المنتج والتسعير. رمز المنتج (SKU) ثابت بعد الإنشاء."
          : "أدخل البيانات الأساسية — امسح الباركود مباشرة من قارئ الباركود في الحقل المخصّص."
      }
      size="xl"
    >
      <form onSubmit={handleSubmit} className="space-y-6">
        {isEdit && (
          <div className="rounded-lg border bg-muted/40 px-4 py-3 text-sm flex flex-wrap items-center gap-x-4 gap-y-1">
            <span>
              <span className="text-muted-foreground">رمز المنتج: </span>
              <span dir="ltr" className="font-mono font-medium">
                {product!.sku}
              </span>
            </span>
            {product!.categoryName && (
              <span>
                <span className="text-muted-foreground">الفئة الحالية: </span>
                <span className="font-medium">{product!.categoryName}</span>
              </span>
            )}
          </div>
        )}

        <ProductEssentialFields
          form={form}
          onChange={patchForm}
          errors={errors}
          enabled={open}
          suggestSku={!isEdit}
          skuTouched={skuTouched}
          onSkuTouched={setSkuTouched}
          showIdentityExtras
          showNotes
          includeInactiveCategoryId={product?.categoryId}
          idPrefix="product-form"
        />

        <FormActions onCancel={() => onOpenChange(false)} isSubmitting={mutation.isPending}>
          <Button type="submit" disabled={mutation.isPending}>
            <Save className="size-4" />
            {mutation.isPending ? "جارٍ الحفظ..." : isEdit ? "حفظ التعديلات" : "إضافة المنتج"}
          </Button>
        </FormActions>
      </form>
    </AppDialog>
  );
}
