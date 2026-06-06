import type { ExpenseCategory } from "@/lib/api/accounting";

const ARABIC_RE = /[\u0600-\u06FF]/;

function hasArabic(text?: string | null): boolean {
  return Boolean(text && ARABIC_RE.test(text));
}

/** اسم تصنيف المصروف للعرض — عربي أولاً (يدعم البيانات المعكوسة name/nameAr). */
export function expenseCategoryDisplayName(
  category: Pick<ExpenseCategory, "name" | "nameAr">,
): string {
  if (category.nameAr && hasArabic(category.nameAr)) return category.nameAr.trim();
  if (hasArabic(category.name)) return category.name.trim();
  return (category.nameAr ?? category.name).trim();
}
