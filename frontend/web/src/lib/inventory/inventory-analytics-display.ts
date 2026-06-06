import { transactionTypeLabels, type InventoryTransactionType } from "@/lib/api/inventory";

/** Backend analytics returns enum names — map to Arabic labels. */
const movementEnumLabels: Record<string, string> = {
  PurchaseReceipt: transactionTypeLabels[1],
  SaleIssue: transactionTypeLabels[2],
  ServiceConsumption: transactionTypeLabels[3],
  AdjustmentIn: transactionTypeLabels[4],
  AdjustmentOut: transactionTypeLabels[5],
  TransferOut: transactionTypeLabels[6],
  TransferIn: transactionTypeLabels[7],
  ReturnToSupplier: transactionTypeLabels[8],
  CustomerReturn: transactionTypeLabels[9],
};

export function inventoryMovementSummaryLabel(
  transactionType: string,
  transactionTypeLabel?: string,
): string {
  if (transactionTypeLabel?.trim()) return transactionTypeLabel;
  if (movementEnumLabels[transactionType]) return movementEnumLabels[transactionType];
  const asNum = Number(transactionType);
  if (Number.isFinite(asNum) && transactionTypeLabels[asNum as InventoryTransactionType]) {
    return transactionTypeLabels[asNum as InventoryTransactionType];
  }
  return transactionType;
}

type MovementRow = { count: number; quantityDelta: number };

export function inventoryPeriodMovementCount(movements: MovementRow[]): number {
  return movements.reduce((sum, m) => sum + m.count, 0);
}

export function inventoryPeriodNetQuantity(movements: MovementRow[]): number {
  return movements.reduce((sum, m) => sum + m.quantityDelta, 0);
}

export function inventoryPeriodInboundQuantity(movements: MovementRow[]): number {
  return movements.filter((m) => m.quantityDelta > 0).reduce((sum, m) => sum + m.quantityDelta, 0);
}

export function inventoryPeriodOutboundQuantity(movements: MovementRow[]): number {
  return Math.abs(
    movements.filter((m) => m.quantityDelta < 0).reduce((sum, m) => sum + m.quantityDelta, 0),
  );
}
