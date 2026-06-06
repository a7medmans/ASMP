import type { Category, ProductType } from "@/lib/api/inventory";

const ARABIC_RE = /[\u0600-\u06FF]/;

/** يكتشف النص العربي حتى مع البيانات القديمة المعكوسة في name/nameAr */
export function hasArabic(text?: string | null): boolean {
  return Boolean(text && ARABIC_RE.test(text));
}

/** اسم الفئة بالعربية — يتعامل مع البيانات القديمة حيث كان الحقلان معكوسين */
export function categoryDisplayName(category: Pick<Category, "name" | "nameAr">): string {
  if (category.nameAr && hasArabic(category.nameAr)) return category.nameAr;
  if (hasArabic(category.name)) return category.name;
  return category.nameAr ?? category.name;
}

export type CategoryOption = {
  id: number;
  label: string;
  depth: number;
  isActive: boolean;
  sortOrder: number;
};

/** قائمة مسطّحة مرتّبة: الأب ثم أبناؤه — لعرض كل الفئات في القائمة */
export function buildCategoryOptions(
  categories: Category[],
  options: { includeInactiveId?: number | null } = {},
): CategoryOption[] {
  const includeId = options.includeInactiveId ?? null;
  const visible = categories.filter((c) => c.isActive || c.id === includeId);
  const byParent = new Map<number | null, Category[]>();

  for (const cat of visible) {
    const key = cat.parentId ?? null;
    const bucket = byParent.get(key);
    if (bucket) bucket.push(cat);
    else byParent.set(key, [cat]);
  }

  for (const bucket of byParent.values()) {
    bucket.sort((a, b) => a.sortOrder - b.sortOrder || categoryDisplayName(a).localeCompare(categoryDisplayName(b), "ar"));
  }

  const out: CategoryOption[] = [];
  const walk = (parentId: number | null, depth: number) => {
    const nodes = byParent.get(parentId);
    if (!nodes) return;
    for (const cat of nodes) {
      out.push({
        id: cat.id,
        label: categoryDisplayName(cat),
        depth,
        isActive: cat.isActive,
        sortOrder: cat.sortOrder,
      });
      walk(cat.id, depth + 1);
    }
  };

  walk(null, 0);
  return out;
}

export type ProductTypeOption = {
  value: ProductType;
  label: string;
  description: string;
};

/** كل أنواع المنتج المعرفة في النظام */
export const productTypeOptions: ProductTypeOption[] = [
  {
    value: 1,
    label: "قطعة غيار",
    description: "قطع مادية قابلة للتخزين والبيع — فلاتر، فرامل، كفرات...",
  },
  {
    value: 2,
    label: "مستهلكات",
    description: "مواد تُستهلك بانتظام — زيوت، سوائل، شمع...",
  },
  {
    value: 3,
    label: "خدمة",
    description: "عمل أو خدمة بدون مخزون — تركيب، فحص، صيانة...",
  },
];

export function productTypeLabel(type: ProductType): string {
  return productTypeOptions.find((o) => o.value === type)?.label ?? "—";
}
