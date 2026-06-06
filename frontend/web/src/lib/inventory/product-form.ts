import { productDisplayName } from "@/lib/inventory/product-display";
import type { ProductDetail, ProductType } from "@/lib/api/inventory";
import { suggestProductSku } from "@/lib/purchases/suggest-product-sku";

export type ProductFormValues = {
  sku: string;
  name: string;
  nameAr: string;
  categoryId: string;
  productType: string;
  costPrice: string;
  sellPrice: string;
  taxRate: string;
  minStockLevel: string;
  maxStockLevel: string;
  unitOfMeasure: string;
  barcode: string;
  brand: string;
  notes: string;
  isActive: boolean;
  isStockTracked: boolean;
};

export const defaultProductFormValues = (): ProductFormValues => ({
  sku: "",
  name: "",
  nameAr: "",
  categoryId: "",
  productType: "1",
  costPrice: "0",
  sellPrice: "0",
  taxRate: "15",
  minStockLevel: "0",
  maxStockLevel: "",
  unitOfMeasure: "PCS",
  barcode: "",
  brand: "",
  notes: "",
  isActive: true,
  isStockTracked: true,
});

export function productFormFromDetail(product: ProductDetail): ProductFormValues {
  const display = productDisplayName(product);
  return {
    sku: product.sku,
    name: display,
    nameAr: product.nameAr?.trim() || display,
    categoryId: product.categoryId?.toString() ?? "",
    productType: product.productType.toString(),
    unitOfMeasure: product.unitOfMeasure,
    costPrice: product.costPrice.toString(),
    sellPrice: product.sellPrice.toString(),
    taxRate: product.taxRate.toString(),
    minStockLevel: product.minStockLevel.toString(),
    maxStockLevel: product.maxStockLevel?.toString() ?? "",
    barcode: product.barcode ?? "",
    brand: product.brand ?? "",
    notes: product.notes ?? "",
    isActive: product.isActive,
    isStockTracked: product.isStockTracked,
  };
}

export function productFormFromName(name: string): ProductFormValues {
  const trimmed = name.trim();
  return {
    ...defaultProductFormValues(),
    name: trimmed,
    nameAr: trimmed,
    sku: suggestProductSku(trimmed),
  };
}

export function validateProductForm(
  form: ProductFormValues,
  options: { requireSku?: boolean; isEdit?: boolean } = {},
): Record<string, string> {
  const errors: Record<string, string> = {};
  const requireSku = options.requireSku ?? !options.isEdit;

  if (requireSku && !form.sku.trim()) errors.sku = "رمز المنتج مطلوب";
  if (!form.name.trim()) errors.name = "اسم المنتج مطلوب";

  const cost = Number(form.costPrice);
  if (!Number.isFinite(cost) || cost < 0) errors.costPrice = "أدخل سعر تكلفة صالحاً";

  const sell = Number(form.sellPrice);
  if (!Number.isFinite(sell) || sell < 0) errors.sellPrice = "أدخل سعر بيع صالحاً";

  const min = Number(form.minStockLevel);
  if (!Number.isFinite(min) || min < 0) errors.minStockLevel = "أدخل حداً أدنى صالحاً";

  if (form.maxStockLevel.trim()) {
    const max = Number(form.maxStockLevel);
    if (!Number.isFinite(max) || max < 0) errors.maxStockLevel = "أدخل حداً أقصى صالحاً";
    else if (max < min) errors.maxStockLevel = "الحد الأقصى يجب أن يكون ≥ الحد الأدنى";
  }

  return errors;
}

export function buildProductPayload(form: ProductFormValues, options: { isEdit?: boolean; existingSku?: string } = {}) {
  return {
    sku: (options.isEdit ? options.existingSku! : form.sku.trim()).toUpperCase(),
    name: form.name.trim(),
    nameAr: form.nameAr.trim() || form.name.trim(),
    categoryId: form.categoryId ? Number(form.categoryId) : null,
    productType: Number(form.productType) as ProductType,
    unitOfMeasure: form.unitOfMeasure.trim() || "PCS",
    costPrice: Number(form.costPrice),
    sellPrice: Number(form.sellPrice),
    taxRate: 15,
    minStockLevel: Number(form.minStockLevel),
    maxStockLevel: form.maxStockLevel ? Number(form.maxStockLevel) : null,
    barcode: form.barcode.trim() || null,
    brand: form.brand.trim() || null,
    notes: form.notes.trim() || null,
    isStockTracked: form.isStockTracked,
    isActive: form.isActive,
  };
}

/** هامش الربح التقريبي بين التكلفة وسعر البيع */
export function productMarginHint(costPrice: string, sellPrice: string): string | null {
  const cost = Number(costPrice);
  const sell = Number(sellPrice);
  if (!Number.isFinite(cost) || !Number.isFinite(sell) || cost <= 0 || sell <= 0) return null;
  const margin = ((sell - cost) / sell) * 100;
  return `هامش الربح التقريبي: ${margin.toFixed(1)}%`;
}
