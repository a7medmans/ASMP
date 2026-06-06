import type { PaymentMethod } from "@/lib/api/pos";

/** يطابق SupplierCredit.SupplierCreditMethodId في الـ Backend */
export const SUPPLIER_CREDIT_METHOD_ID = 9;

const EXCLUDED_FROM_CASH = new Set(["Credit", "Tabby", "Tamara", "SupplierCredit"]);

/** طرق الدفع النقدية/البنكية للمشتريات — بدون آجل أو BNPL أو رصيد مسترد */
export function filterPurchaseCashMethods(methods: PaymentMethod[]): PaymentMethod[] {
  return methods.filter((m) => !EXCLUDED_FROM_CASH.has(m.code));
}

export function isSupplierCreditMethodId(methodId: number): boolean {
  return methodId === SUPPLIER_CREDIT_METHOD_ID;
}

export type RemainderHandling = "defer" | "cash";

export type PurchaseSettlementSubmit = {
  creditAmount: number;
  cashAmount: number;
  cashPaymentMethodId?: number;
  referenceNumber?: string;
};

export type SupplierCreditBreakdown = {
  creditAmount: number;
  remainder: number;
  cashAmount: number;
  coversAll: boolean;
};

/** حساب توزيع الرصيد المسترد والمتبقي */
export function computeSupplierCreditBreakdown(
  totalDue: number,
  availableCredit: number,
  remainderHandling: RemainderHandling,
): SupplierCreditBreakdown {
  const creditAmount = Math.min(Math.max(0, totalDue), Math.max(0, availableCredit));
  const remainder = Math.max(0, totalDue - creditAmount);
  const cashAmount = remainderHandling === "cash" ? remainder : 0;
  return {
    creditAmount,
    remainder,
    cashAmount,
    coversAll: remainder <= 0.01,
  };
}

/** تحويل خطة التسوية إلى طلبات دفع للـ API */
export function settlementToPayments(plan: PurchaseSettlementSubmit): {
  paymentMethodId: number;
  amount: number;
  referenceNumber?: string;
}[] {
  const out: { paymentMethodId: number; amount: number; referenceNumber?: string }[] = [];
  if (plan.creditAmount > 0.01) {
    out.push({ paymentMethodId: SUPPLIER_CREDIT_METHOD_ID, amount: plan.creditAmount });
  }
  if (plan.cashAmount > 0.01 && plan.cashPaymentMethodId) {
    out.push({
      paymentMethodId: plan.cashPaymentMethodId,
      amount: plan.cashAmount,
      referenceNumber: plan.referenceNumber,
    });
  }
  return out;
}

/** تنفيذ خطة تسوية (رصيد + نقدي) عبر طلبات دفع متتابعة */
export async function executePurchaseSettlement(
  pay: (body: { paymentMethodId: number; amount: number; referenceNumber?: string }) => Promise<unknown>,
  plan: PurchaseSettlementSubmit,
): Promise<void> {
  const payments = settlementToPayments(plan);
  if (payments.length === 0) {
    throw new Error("لا توجد مدفوعات للتسجيل");
  }
  for (const p of payments) {
    await pay(p);
  }
}

export function purchaseSettlementSuccessMessage(plan: PurchaseSettlementSubmit): string {
  const hasCredit = plan.creditAmount > 0.01;
  const hasCash = plan.cashAmount > 0.01;
  if (hasCredit && hasCash) return "تمت التسوية — رصيد مسترد ودفع نقدي";
  if (hasCredit) return "تم تطبيق الرصيد المسترد";
  return "تم تسجيل الدفع";
}
