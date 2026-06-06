type NamedSupplier = {
  name: string;
  nameAr?: string | null;
};

/** الاسم المعروض للمورد — العربي أولاً إن وُجد. */
export function supplierDisplayName(s: NamedSupplier): string {
  return s.nameAr?.trim() || s.name;
}
