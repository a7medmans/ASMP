"use client";

import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import {
  ChevronLeft,
  ChevronRight,
  ExternalLink,
  Printer,
  CreditCard,
  RotateCcw,
  User,
  Car,
  Wrench,
} from "lucide-react";
import {
  Sheet,
  SheetContent,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { LoadingState } from "@/components/shared";
import { salesApi, invoiceTypeLabels } from "@/lib/api/sales";
import { queryKeys } from "@/lib/query/keys";
import { formatCurrency } from "@/lib/utils";
import { SalesInvoiceStatusChip } from "@/components/sales/sales-invoice-status-chip";

type Props = {
  invoiceId: number | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onPrint: (id: number) => void;
  onPay: (id: number, balanceDue: number) => void;
  onReturn: (id: number) => void;
  onNavigate?: (direction: "prev" | "next") => void;
  hasPrev?: boolean;
  hasNext?: boolean;
};

export function SalesInvoiceQuickView({
  invoiceId,
  open,
  onOpenChange,
  onPrint,
  onPay,
  onReturn,
  onNavigate,
  hasPrev,
  hasNext,
}: Props) {
  const { data: invoice, isLoading, isError } = useQuery({
    queryKey: queryKeys.sales.detail(invoiceId ?? 0),
    queryFn: () => salesApi.getInvoice(invoiceId!),
    enabled: open && invoiceId != null,
  });

  const canPay = invoice && invoice.balanceDue > 0.01 && invoice.status !== 5;
  const canReturn =
    invoice &&
    invoice.status !== 5 &&
    invoice.status !== 6 &&
    invoice.lines.some((l) => l.returnableQuantity > 0);

  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetContent side="left" className="w-full sm:max-w-md overflow-y-auto" dir="rtl">
        <SheetHeader>
          <div className="flex items-center justify-between gap-2">
            <SheetTitle>{invoice?.invoiceNumber ?? "معاينة فاتورة"}</SheetTitle>
            {onNavigate && (hasPrev || hasNext) && (
              <div className="flex gap-1">
                <Button
                  type="button"
                  variant="outline"
                  size="icon"
                  className="h-8 w-8"
                  disabled={!hasPrev}
                  onClick={() => onNavigate("prev")}
                  aria-label="الفاتورة السابقة"
                >
                  <ChevronRight className="h-4 w-4" />
                </Button>
                <Button
                  type="button"
                  variant="outline"
                  size="icon"
                  className="h-8 w-8"
                  disabled={!hasNext}
                  onClick={() => onNavigate("next")}
                  aria-label="الفاتورة التالية"
                >
                  <ChevronLeft className="h-4 w-4" />
                </Button>
              </div>
            )}
          </div>
        </SheetHeader>

        {isLoading && <LoadingState label="جارٍ التحميل..." className="py-12" />}
        {isError && (
          <p className="text-sm text-muted-foreground py-8 text-center">تعذّر تحميل الفاتورة</p>
        )}

        {invoice && (
          <div className="mt-4 space-y-5">
            <div className="space-y-2">
              <p className="text-sm text-muted-foreground">
                {invoiceTypeLabels[invoice.invoiceType]} · {invoice.invoiceDate}
              </p>
              <SalesInvoiceStatusChip invoice={invoice} />
              {(() => {
                const parts = invoice.payments.map((p) => p.methodNameAr ?? p.methodName);
                if (invoice.balanceDue > 0.01 && !parts.includes("آجل")) parts.push("آجل");
                if (parts.length === 0) return null;
                return (
                  <Badge variant="secondary" className="font-normal">
                    {parts.join(" + ")}
                  </Badge>
                );
              })()}
            </div>

            {(invoice.customerName || invoice.vehiclePlate) && (
              <div className="rounded-lg border p-3 space-y-2 text-sm">
                {invoice.customerName && (
                  <div className="flex items-center gap-2">
                    <User className="h-4 w-4 text-muted-foreground shrink-0" />
                    {invoice.customerId ? (
                      <Link
                        href={`/customers/${invoice.customerId}`}
                        className="font-medium text-primary hover:underline"
                      >
                        {invoice.customerName}
                      </Link>
                    ) : (
                      <span>{invoice.customerName}</span>
                    )}
                  </div>
                )}
                {invoice.vehiclePlate && (
                  <div className="flex items-center gap-2">
                    <Car className="h-4 w-4 text-muted-foreground shrink-0" />
                    {invoice.vehicleId ? (
                      <Link
                        href={`/vehicles/${invoice.vehicleId}`}
                        className="font-medium text-primary hover:underline"
                      >
                        {invoice.vehiclePlate}
                      </Link>
                    ) : (
                      <span>{invoice.vehiclePlate}</span>
                    )}
                  </div>
                )}
                {invoice.serviceOrderId && (
                  <div className="flex items-center gap-2">
                    <Wrench className="h-4 w-4 text-muted-foreground shrink-0" />
                    <Link href="/workshop" className="font-medium text-primary hover:underline">
                      أمر خدمة #{invoice.serviceOrderId}
                    </Link>
                  </div>
                )}
              </div>
            )}

            <div className="grid grid-cols-2 gap-2 text-sm">
              <div className="rounded-md bg-muted/50 p-2">
                <p className="text-muted-foreground text-xs">الإجمالي</p>
                <p className="font-semibold">{formatCurrency(invoice.grandTotal)}</p>
              </div>
              <div className="rounded-md bg-muted/50 p-2">
                <p className="text-muted-foreground text-xs">المدفوع</p>
                <p className="font-semibold">{formatCurrency(invoice.paidAmount)}</p>
              </div>
              {invoice.balanceDue > 0.01 && (
                <div className="col-span-2 rounded-md bg-amber-500/10 border border-amber-500/30 p-2">
                  <p className="text-amber-700 dark:text-amber-400 text-xs">متبقي</p>
                  <p className="font-bold text-amber-700 dark:text-amber-400">
                    {formatCurrency(invoice.balanceDue)}
                  </p>
                </div>
              )}
            </div>

            <div>
              <p className="text-sm font-medium mb-2">البنود</p>
              <ul className="divide-y rounded-lg border text-sm">
                {invoice.lines.slice(0, 8).map((l) => (
                  <li key={l.id} className="flex justify-between gap-2 px-3 py-2">
                    <span className="truncate flex-1">{l.description}</span>
                    <span className="shrink-0 tabular-nums text-muted-foreground">
                      {l.quantity} × {formatCurrency(l.unitPrice)}
                    </span>
                  </li>
                ))}
                {invoice.lines.length > 8 && (
                  <li className="px-3 py-2 text-xs text-muted-foreground text-center">
                    +{invoice.lines.length - 8} بند إضافي
                  </li>
                )}
              </ul>
            </div>

            <div className="flex flex-col gap-2 pt-2">
              <Button asChild>
                <Link href={`/sales/${invoice.id}`}>
                  <ExternalLink className="h-4 w-4 ml-2" />
                  فتح التفاصيل الكاملة
                </Link>
              </Button>
              <div className="grid grid-cols-3 gap-2">
                <Button type="button" variant="outline" size="sm" onClick={() => onPrint(invoice.id)}>
                  <Printer className="h-4 w-4 ml-1" />
                  طباعة
                </Button>
                {canPay && (
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    onClick={() => onPay(invoice.id, invoice.balanceDue)}
                  >
                    <CreditCard className="h-4 w-4 ml-1" />
                    دفع
                  </Button>
                )}
                {canReturn && (
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    onClick={() => onReturn(invoice.id)}
                  >
                    <RotateCcw className="h-4 w-4 ml-1" />
                    مرتجع
                  </Button>
                )}
              </div>
            </div>
          </div>
        )}
      </SheetContent>
    </Sheet>
  );
}
