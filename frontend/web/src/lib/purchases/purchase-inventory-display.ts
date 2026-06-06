import type { InventoryTransactionType } from "@/lib/api/inventory";
import { transactionTypeLabels } from "@/lib/api/inventory";
import type { PurchaseInvoiceDetail } from "@/lib/api/purchases";

export type PurchaseLineInventoryMovement = {
  ledgerId: number;
  transactionType: InventoryTransactionType;
  referenceType: string;
  referenceId: number;
  quantityDelta: number;
  unitCost: number;
  quantityAfter: number;
  wacAfter: number;
  occurredAt: string;
};

const referenceTypeLabels: Record<string, string> = {
  purchase_invoice: "فاتورة شراء",
  goods_receipt: "إشعار استلام",
  sales_invoice: "فاتورة مبيعات",
  purchase_return: "مرتجع مشتريات",
  stock_adjustment: "تسوية مخزون",
};

export function inventoryReferenceLabel(referenceType: string, referenceId: number): string {
  const type = referenceTypeLabels[referenceType] ?? referenceType;
  return `${type} #${referenceId}`;
}

export function inventoryTransactionLabel(type: InventoryTransactionType): string {
  return transactionTypeLabels[type] ?? String(type);
}

export function countPostedMovements(lines: PurchaseInvoiceDetail["lines"]): number {
  return lines.filter((l) => l.inventoryMovement || l.inventoryLedgerId).length;
}

export function totalReceivedQuantity(lines: PurchaseInvoiceDetail["lines"]): number {
  return lines.reduce((sum, l) => sum + (l.inventoryMovement?.quantityDelta ?? 0), 0);
}
