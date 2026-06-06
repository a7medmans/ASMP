import { Badge } from "@/components/ui/badge";
import { invoiceStatusLabels, invoiceTypeLabels, paymentStatusLabels } from "@/lib/api/sales";
import type { SalesInvoiceListItem } from "@/lib/api/sales";
import { isInvoiceDueToday, isInvoiceOverdue } from "@/lib/sales/invoice-overdue";

type Props = {
  invoice: Pick<
    SalesInvoiceListItem,
    "status" | "paymentStatus" | "invoiceType" | "balanceDue" | "dueDate"
  >;
};

/** Combined invoice + payment + type badges for list views. */
export function SalesInvoiceStatusChip({ invoice }: Props) {
  const { status, paymentStatus, invoiceType } = invoice;
  const overdue = isInvoiceOverdue(invoice);
  const dueToday = !overdue && isInvoiceDueToday(invoice);

  if (status === 5) {
    return <Badge variant="destructive">{invoiceStatusLabels[status]}</Badge>;
  }
  if (status === 6) {
    return <Badge variant="secondary">{invoiceStatusLabels[status]}</Badge>;
  }

  const paymentLabel = paymentStatusLabels[paymentStatus];
  const paymentVariant =
    paymentStatus === 3 ? "default" : paymentStatus === 2 ? "secondary" : "outline";

  return (
    <div className="flex flex-wrap gap-1">
      <Badge variant={paymentVariant}>{paymentLabel}</Badge>
      {overdue && (
        <Badge variant="destructive" className="text-[10px] px-1.5">
          متأخرة
        </Badge>
      )}
      {dueToday && (
        <Badge variant="outline" className="text-[10px] px-1.5 border-amber-500 text-amber-700 dark:text-amber-400">
          مستحقة اليوم
        </Badge>
      )}
      {invoiceType === 2 && (
        <Badge variant="outline" className="text-[10px] px-1.5">
          {invoiceTypeLabels[invoiceType]}
        </Badge>
      )}
      {invoiceType === 3 && (
        <Badge variant="outline" className="text-[10px] px-1.5">
          {invoiceTypeLabels[invoiceType]}
        </Badge>
      )}
    </div>
  );
}
