import type { ProductBrand } from "@/lib/api/inventory";

const ARABIC_RE = /[\u0600-\u06FF]/;
const LATIN_RE = /[A-Za-z]/;

export function isPureArabic(text: string | null | undefined): boolean {
  if (!text?.trim()) return false;
  return ARABIC_RE.test(text) && !LATIN_RE.test(text);
}

export function isPureLatin(text: string | null | undefined): boolean {
  if (!text?.trim()) return false;
  return LATIN_RE.test(text) && !ARABIC_RE.test(text);
}

export function sanitizeNameAr(nameAr: string | null | undefined): string | null {
  if (!nameAr) return null;
  return isPureArabic(nameAr) ? nameAr.trim() : null;
}

/** Primary label: Arabic when available, otherwise English name. */
export function brandDisplayName(brand: Pick<ProductBrand, "name" | "nameAr">): string {
  const ar = sanitizeNameAr(brand.nameAr);
  if (ar) return ar;
  return brand.name;
}

/** Secondary English line when Arabic primary is shown. */
export function brandSecondaryName(brand: Pick<ProductBrand, "name" | "nameAr">): string | null {
  const ar = sanitizeNameAr(brand.nameAr);
  if (ar && isPureLatin(brand.name) && brand.name !== ar) return brand.name;
  return null;
}

export function brandMatchesQuery(brand: Pick<ProductBrand, "name" | "nameAr">, query: string): boolean {
  const q = query.trim().toLowerCase();
  if (!q) return true;
  const ar = sanitizeNameAr(brand.nameAr);
  return brand.name.toLowerCase().includes(q) || (ar?.toLowerCase().includes(q) ?? false);
}

export function buildCreateBrandPayload(name: string): { name: string; nameAr?: string } {
  const trimmed = name.trim();
  if (isPureArabic(trimmed)) return { name: trimmed, nameAr: trimmed };
  return { name: trimmed };
}
