/** قيمة الفلتر لمنتجات بدون فئة — تُرسل كـ onlyUncategorized للـ API */
export const UNCATEGORIZED_FILTER_VALUE = "__uncategorized__";

export const UNCATEGORIZED_LABEL = "غير مصنف";

export function parseReportCategoryFilter(value: string): {
  categoryId?: number;
  onlyUncategorized?: boolean;
} {
  if (!value) return {};
  if (value === UNCATEGORIZED_FILTER_VALUE) return { onlyUncategorized: true };
  const id = Number(value);
  if (Number.isFinite(id) && id > 0) return { categoryId: id };
  return {};
}
