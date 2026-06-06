"use client";

import { useQuery } from "@tanstack/react-query";
import { RefreshCw } from "lucide-react";
import { productsApi } from "@/lib/api/inventory";
import { queryKeys } from "@/lib/query/keys";
import { suggestProductSku } from "@/lib/purchases/suggest-product-sku";
import type { ProductFormValues } from "@/lib/inventory/product-form";
import { productMarginHint } from "@/lib/inventory/product-form";
import { productTypeOptions } from "@/lib/inventory/category-display";
import { CategorySelect } from "@/components/inventory/category-select";
import { BrandLookup } from "@/components/inventory/brand-lookup";
import { BarcodeScanInput } from "@/components/inventory/barcode-scan-input";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { Button } from "@/components/ui/button";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { FormField, FormSection } from "@/components/shared";

type Props = {
  form: ProductFormValues;
  onChange: (patch: Partial<ProductFormValues>) => void;
  errors?: Record<string, string>;
  idPrefix?: string;
  enabled?: boolean;
  /** عند الإنشاء: اقتراح الرمز تلقائياً من الاسم */
  suggestSku?: boolean;
  skuTouched?: boolean;
  onSkuTouched?: (touched: boolean) => void;
  /** إظهار حقل الملاحظات داخل قسم التسعير والمخزون */
  showNotes?: boolean;
  /** إظهار العلامة والباركود في القسم الأساسي */
  showIdentityExtras?: boolean;
  /** عند التعديل: إظهار فئة غير نشطة مرتبطة بالمنتج */
  includeInactiveCategoryId?: number | null;
};

export function ProductEssentialFields({
  form,
  onChange,
  errors = {},
  idPrefix = "product",
  enabled = true,
  suggestSku = false,
  skuTouched = false,
  onSkuTouched,
  showNotes = false,
  showIdentityExtras = false,
  includeInactiveCategoryId,
}: Props) {
  const { data: categories } = useQuery({
    queryKey: queryKeys.inventory.categories,
    queryFn: productsApi.categories,
    enabled,
  });

  const marginHint = productMarginHint(form.costPrice, form.sellPrice);
  const field = (name: keyof ProductFormValues) => `${idPrefix}-${name}`;

  const clearError = (key: string) => {
    if (!errors[key]) return;
    // parent clears errors on change — no-op here
  };

  return (
    <div className="space-y-6">
      <FormSection title="البيانات الأساسية" description="الاسم والرمز والتصنيف">
        <FormField
          htmlFor={field("name")}
          label="اسم المنتج"
          required
          error={errors.name}
          className="sm:col-span-2"
        >
          <Input
            id={field("name")}
            value={form.name}
            placeholder="مثال: فلتر زيت Toyota"
            onChange={(e) => {
              const name = e.target.value;
              const patch: Partial<ProductFormValues> = { name, nameAr: name };
              if (suggestSku && !skuTouched) {
                patch.sku = suggestProductSku(name);
              }
              onChange(patch);
              clearError("name");
            }}
          />
        </FormField>

        {suggestSku && (
          <FormField
            htmlFor={field("sku")}
            label="رمز المنتج"
            required
            error={errors.sku}
            hint="معرّف داخلي فريد للبحث والمخزون والتقارير (Stock Keeping Unit — SKU). ليس الباركود المطبوع على العبوة."
            className="sm:col-span-2"
          >
            <div className="flex gap-2">
              <Input
                id={field("sku")}
                dir="ltr"
                value={form.sku}
                placeholder="PRD-FLTOIL"
                className="flex-1 font-mono text-sm"
                onChange={(e) => {
                  onSkuTouched?.(true);
                  onChange({ sku: e.target.value.toUpperCase() });
                  clearError("sku");
                }}
              />
              <Button
                type="button"
                variant="outline"
                size="sm"
                className="shrink-0 gap-1.5"
                onClick={() => {
                  onSkuTouched?.(false);
                  onChange({ sku: suggestProductSku(form.name) });
                }}
              >
                <RefreshCw className="size-3.5" />
                اقتراح
              </Button>
            </div>
          </FormField>
        )}

        {showIdentityExtras && (
          <>
            <FormField htmlFor={field("brand")} label="العلامة التجارية" className="sm:col-span-2">
              <BrandLookup
                id={field("brand")}
                value={form.brand}
                onChange={(v) => onChange({ brand: v })}
                enabled={enabled}
              />
            </FormField>
            <FormField
              htmlFor={field("barcode")}
              label="الباركود"
              hint="وجّه قارئ الباركود للحقل وامسح — أو اكتب الرقم واضغط Enter"
              className="sm:col-span-2"
            >
              <BarcodeScanInput
                id={field("barcode")}
                value={form.barcode}
                onChange={(v) => onChange({ barcode: v })}
              />
            </FormField>
          </>
        )}

        <FormField
          htmlFor={field("categoryId")}
          label="الفئة"
          error={errors.categoryId}
          hint="اختر تصنيف المنتج — تظهر كل الفئات النشطة"
        >
          <CategorySelect
            id={field("categoryId")}
            categories={categories ?? []}
            value={form.categoryId}
            onChange={(v) => onChange({ categoryId: v })}
            includeInactiveId={includeInactiveCategoryId}
          />
        </FormField>

        <FormField
          htmlFor={field("productType")}
          label="النوع"
          required
          error={errors.productType}
          hint={
            productTypeOptions.find((o) => o.value.toString() === form.productType)?.description
          }
        >
          <Select value={form.productType} onValueChange={(v) => onChange({ productType: v })}>
            <SelectTrigger id={field("productType")}>
              <SelectValue placeholder="اختر النوع" />
            </SelectTrigger>
            <SelectContent>
              {productTypeOptions.map((opt) => (
                <SelectItem key={opt.value} value={opt.value.toString()}>
                  <span className="font-medium">{opt.label}</span>
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </FormField>
      </FormSection>

      <FormSection
        title="التسعير والمخزون"
        description="التكلفة وسعر البيع وحد التنبيه"
        columns={2}
      >
        <FormField htmlFor={field("costPrice")} label="سعر التكلفة" required error={errors.costPrice}>
          <Input
            id={field("costPrice")}
            type="number"
            min={0}
            step="0.01"
            dir="ltr"
            value={form.costPrice}
            onChange={(e) => {
              onChange({ costPrice: e.target.value });
              clearError("costPrice");
            }}
          />
        </FormField>

        <FormField
          htmlFor={field("sellPrice")}
          label="سعر البيع"
          required
          error={errors.sellPrice}
          hint={marginHint ?? undefined}
        >
          <Input
            id={field("sellPrice")}
            type="number"
            min={0}
            step="0.01"
            dir="ltr"
            value={form.sellPrice}
            onChange={(e) => {
              onChange({ sellPrice: e.target.value });
              clearError("sellPrice");
            }}
          />
        </FormField>

        <FormField htmlFor={field("minStockLevel")} label="الحد الأدنى للمخزون" required error={errors.minStockLevel}>
          <Input
            id={field("minStockLevel")}
            type="number"
            min={0}
            step="1"
            dir="ltr"
            value={form.minStockLevel}
            onChange={(e) => {
              onChange({ minStockLevel: e.target.value });
              clearError("minStockLevel");
            }}
          />
        </FormField>

        <FormField
          htmlFor={field("maxStockLevel")}
          label="الحد الأقصى للمخزون"
          hint="اختياري — يُستخدم لحساب كمية إعادة الطلب"
          error={errors.maxStockLevel}
        >
          <Input
            id={field("maxStockLevel")}
            type="number"
            min={0}
            step="1"
            dir="ltr"
            value={form.maxStockLevel}
            placeholder="—"
            onChange={(e) => {
              onChange({ maxStockLevel: e.target.value });
              clearError("maxStockLevel");
            }}
          />
        </FormField>

        {showNotes && (
          <FormField htmlFor={field("notes")} label="ملاحظات (اختياري)">
            <Textarea
              id={field("notes")}
              rows={2}
              value={form.notes}
              placeholder="ملاحظات للفريق"
              className="resize-none min-h-[2.5rem]"
              onChange={(e) => onChange({ notes: e.target.value })}
            />
          </FormField>
        )}
      </FormSection>
    </div>
  );
}
