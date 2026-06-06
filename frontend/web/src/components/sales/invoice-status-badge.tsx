import { Badge } from "@/components/ui/badge";
import { invoiceStatusLabels, paymentStatusLabels } from "@/lib/api/sales";

export function InvoiceStatusBadge({ status }: { status: number }) {
  const label = invoiceStatusLabels[status] ?? String(status);
  const variant =
    status === 4 ? "default" : status === 5 ? "destructive" : status === 6 ? "secondary" : "outline";
  return <Badge variant={variant}>{label}</Badge>;
}

export function PaymentStatusBadge({ status }: { status: number }) {
  const label = paymentStatusLabels[status] ?? String(status);
  const variant = status === 3 ? "default" : status === 2 ? "secondary" : "outline";
  return <Badge variant={variant}>{label}</Badge>;
}
