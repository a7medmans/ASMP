/** مرجع محلي فريد — يُستخدم كاحتياط إذا تعذّر الاقتراح من الخادم */
export function suggestSupplierInvoiceRefLocal(): string {
  const bytes = new Uint8Array(4);
  crypto.getRandomValues(bytes);
  const suffix = Array.from(bytes)
    .map((b) => b.toString(16).padStart(2, "0"))
    .join("")
    .toUpperCase();
  return `SREF-${suffix}`;
}
