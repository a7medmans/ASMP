import { transactionTypeLabels, type InventoryTransactionType } from "@/lib/api/inventory";

export function ledgerReferenceLabel(referenceType: string, referenceId: number): string {
  const type = referenceType?.toLowerCase() ?? "";
  if (type.includes("purchase") || type.includes("invoice")) return `فاتورة شراء #${referenceId}`;
  if (type.includes("sale") || type.includes("pos")) return `مبيعات #${referenceId}`;
  if (type.includes("adjust")) return `تسوية #${referenceId}`;
  if (type.includes("transfer")) return `تحويل #${referenceId}`;
  if (type.includes("return")) return `مرتجع #${referenceId}`;
  if (type.includes("grn") || type.includes("receipt")) return `استلام #${referenceId}`;
  if (referenceType) return `${referenceType} #${referenceId}`;
  return `#${referenceId}`;
}

export function ledgerTransactionLabel(type: InventoryTransactionType): string {
  return transactionTypeLabels[type] ?? "حركة";
}

export function ledgerQuantityTone(delta: number): string {
  if (delta > 0) return "text-emerald-600 dark:text-emerald-400";
  if (delta < 0) return "text-red-600 dark:text-red-400";
  return "text-muted-foreground";
}
