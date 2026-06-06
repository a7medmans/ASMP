import { hasArabic } from "./category-display";

/** اسم المنتج/الخدمة للعرض — العربي أولاً مع fallback للإنجليزي */
export function productDisplayName(p: { name: string; nameAr?: string | null }): string {
  if (p.nameAr && hasArabic(p.nameAr)) return p.nameAr;
  if (hasArabic(p.name)) return p.name;
  return p.nameAr?.trim() || p.name;
}
