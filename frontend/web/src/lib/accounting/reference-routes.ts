/** روابط المستندات المصدر من مرجع القيد */

export type JournalReferenceRoute = {
  href: string;
  label: string;
};

export function getJournalReferenceRoute(
  referenceType?: string | null,
  referenceId?: number | null,
): JournalReferenceRoute | null {
  if (!referenceType || referenceId == null) return null;

  switch (referenceType) {
    case "manual":
    case "manual_journal":
      return null;
    case "sales_invoice":
      return { href: `/sales/${referenceId}`, label: "فتح فاتورة المبيعات" };
    case "purchase_invoice":
      return { href: `/purchases/${referenceId}`, label: "فتح فاتورة المشتريات" };
    case "expense":
      return { href: `/accounting?tab=expenses`, label: "عرض المصروفات" };
    case "customer_payment":
    case "customer_payment_bank":
    case "customer_payment_bnpl":
      return { href: `/sales?tab=payments`, label: "عرض مدفوعات العملاء" };
    case "supplier_payment":
    case "supplier_refund":
    case "supplier_refund_bank":
    case "supplier_credit_application":
      return { href: `/purchases?tab=invoices`, label: "عرض مشتريات المورد" };
    case "bnpl_settlement_payout":
      return { href: `/sales?tab=bnpl`, label: "تسويات تابي/تمارا" };
    case "purchase_return":
      return { href: `/purchases?tab=returns`, label: "عرض مرتجعات المشتريات" };
    case "sales_return":
      return { href: `/sales?tab=returns`, label: "عرض مرتجعات المبيعات" };
    case "service_order":
      return { href: `/workshop/orders/${referenceId}`, label: "فتح أمر الصيانة" };
    default:
      return null;
  }
}
