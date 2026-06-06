/** يخمّن هل البحث اسم أم جوال لتعبئة نموذج الإضافة السريعة */
export function guessCustomerSearchFields(query: string): {
  displayName: string;
  phone: string;
} {
  const trimmed = query.trim();
  const digits = trimmed.replace(/\D/g, "");
  if (digits.length >= 9) {
    return { displayName: "", phone: trimmed };
  }
  return { displayName: trimmed, phone: "" };
}
