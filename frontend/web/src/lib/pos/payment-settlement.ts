export const PAYMENT_SETTLEMENT = {
  immediateCash: 1,
  immediateBank: 2,
  onAccount: 3,
  bnplPlatform: 4,
} as const;

export function isOnAccountMethod(method: { settlementKind?: number; code?: string }) {
  if (method.settlementKind != null) return method.settlementKind === PAYMENT_SETTLEMENT.onAccount;
  return method.code === "Credit";
}

export function isImmediateMethod(method: { settlementKind?: number; code?: string }) {
  if (method.settlementKind != null) {
    return (
      method.settlementKind === PAYMENT_SETTLEMENT.immediateCash ||
      method.settlementKind === PAYMENT_SETTLEMENT.immediateBank
    );
  }
  return method.code !== "Credit" && method.code !== "Tabby" && method.code !== "Tamara";
}

export function isBnplMethod(method: { settlementKind?: number; code?: string }) {
  if (method.settlementKind != null) return method.settlementKind === PAYMENT_SETTLEMENT.bnplPlatform;
  return method.code === "Tabby" || method.code === "Tamara";
}
