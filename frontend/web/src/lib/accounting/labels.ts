/** تسميات عربية لواجهة المحاسبة — لا تعرض رموز الـ API للمستخدم */

export const journalStatusLabels: Record<number, string> = {
  1: "مسودة",
  2: "مرحّل",
  3: "ملغى",
};

export const expenseStatusLabels: Record<number, string> = {
  1: "مسودة",
  2: "مرحّل",
  3: "ملغى",
};

/** أنواع الحسابات (معرّفات النظام) */
export const accountTypeLabels: Record<number, string> = {
  1: "أصول",
  2: "خصوم",
  3: "حقوق ملكية",
  4: "إيرادات",
  5: "مصروفات",
  6: "تكلفة البضاعة المباعة",
};

/** ترجمة مرجع القيد (ReferenceType / DocumentType) */
export const journalReferenceLabels: Record<string, string> = {
  sales_invoice: "فاتورة مبيعات",
  purchase_invoice: "فاتورة مشتريات",
  goods_receipt: "استلام بضاعة",
  expense: "مصروف",
  expense_void: "إلغاء مصروف",
  customer_payment: "تحصيل عميل",
  customer_payment_bnpl: "تحصيل آجل (تابي/تمارا)",
  customer_payment_credit: "تحصيل على الحساب",
  supplier_payment: "دفع مورد",
  supplier_refund: "استرداد من مورد",
  supplier_credit_application: "تطبيق رصيد مسترد",
  purchase_return: "مرتجع مشتريات",
  sales_return: "مرتجع مبيعات",
  bnpl_settlement_payout: "تسوية تابي/تمارا",
  service_order: "أمر صيانة",
  stock_adjustment: "تسوية مخزون",
  manual: "قيد يدوي",
  manual_journal: "قيد يدوي",
  customer_payment_bank: "تحصيل بنكي",
  supplier_refund_bank: "استرداد بنكي من مورد",
};

export function formatJournalReference(
  referenceType?: string | null,
  referenceId?: number | null,
): string {
  if (!referenceType) return "قيد يدوي";
  const label = journalReferenceLabels[referenceType] ?? referenceType.replaceAll("_", " ");
  if (referenceId != null) return `${label} #${referenceId}`;
  return label;
}

export const accountingTabLabels: Record<string, string> = {
  overview: "نظرة عامة",
  accounts: "دليل الحسابات",
  journal: "قيود اليومية",
  ledger: "دفتر الأستاذ",
  expenses: "المصروفات",
  trial: "ميزان المراجعة",
  pl: "الأرباح والخسائر",
  posting: "قواعد الترحيل",
  fiscal: "الفترات المالية",
};

export const fiscalPeriodStatusLabels: Record<number, string> = {
  1: "مفتوحة",
  2: "مغلقة",
};

export const postingLineTypeLabels: Record<string, string> = {
  subtotal: "صافي الفاتورة",
  tax: "ضريبة",
  cogs: "تكلفة البضاعة",
  amount: "مبلغ",
};
