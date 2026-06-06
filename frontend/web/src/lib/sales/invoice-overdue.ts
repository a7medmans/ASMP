import { todayIso } from "./date-presets";
import type { SalesInvoiceListItem } from "@/lib/api/sales";

type InvoiceLike = Pick<
  SalesInvoiceListItem,
  "status" | "paymentStatus" | "balanceDue" | "dueDate"
>;

export function isInvoiceOpen(invoice: InvoiceLike): boolean {
  return (
    invoice.status !== 5 &&
    invoice.status !== 6 &&
    invoice.balanceDue > 0.01 &&
    (invoice.paymentStatus === 1 || invoice.paymentStatus === 2)
  );
}

export function isInvoiceOverdue(invoice: InvoiceLike, today = todayIso()): boolean {
  if (!isInvoiceOpen(invoice) || !invoice.dueDate) return false;
  return invoice.dueDate < today;
}

export function isInvoiceDueToday(invoice: InvoiceLike, today = todayIso()): boolean {
  if (!isInvoiceOpen(invoice) || !invoice.dueDate) return false;
  return invoice.dueDate === today;
}
