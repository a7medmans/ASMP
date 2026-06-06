/** يخمّن هل البحث اسم أم جوال لتعبئة نموذج إضافة المورد السريعة */
export function guessSupplierSearchFields(query: string): {
  nameAr: string;
  phone: string;
} {
  const trimmed = query.trim();
  const digits = trimmed.replace(/\D/g, "");
  if (digits.length >= 9) {
    return { nameAr: "", phone: trimmed };
  }
  return { nameAr: trimmed, phone: "" };
}
