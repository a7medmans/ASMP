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
} from "lucide-react";
import {
  Sheet,
  SheetContent,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { Button } from "@/components/ui/button";
import { LoadingState } from "@/components/shared";
import { purchasesApi } from "@/lib/api/purchases";
import { queryKeys } from "@/lib/query/keys";
import {
  formatPurchaseBalanceDue,
  purchaseBalanceDueTone,
} from "@/lib/purchases/purchase-invoice-display";
import { formatCurrency } from "@/lib/utils";
import { PurchaseStatusChip } from "@/components/purchases/purchase-status-chip";

type Props = {
  invoiceId: number | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onPrint: (id: number) => void;
  onPay: (id: number, balanceDue: number, supplierId: number) => void;
  onReturn: (id: number) => void;
  onNavigate?: (direction: "prev" | "next") => void;
  hasPrev?: boolean;
  hasNext?: boolean;
};

export function PurchaseInvoiceQuickView({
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
    queryKey: queryKeys.purchases.detail(invoiceId ?? 0),
    queryFn: () => purchasesApi.invoices.get(invoiceId!),
    enabled: open && invoiceId != null,
  });

  const canPay =
    invoice && invoice.balanceDue > 0.01 && invoice.status !== 5 && invoice.status !== 1 && invoice.status !== 6;
  const canReturn =
    invoice &&
    invoice.status !== 5 &&
    invoice.status !== 1 &&
    invoice.status !== 6 &&
    invoice.lines.some((l) => (l.returnableQuantity ?? 0) > 0);

  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetContent side="left" className="w-full sm:max-w-md overflow-y-auto" dir="rtl">
        <SheetHeader>
          <div className="flex items-center justify-between gap-2">
            <SheetTitle>{invoice?.invoiceNumber ?? "معاينة فاتورة شراء"}</SheetTitle>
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
                {invoice.supplierName} · {invoice.invoiceDate}
              </p>
              <PurchaseStatusChip status={invoice.status} balanceDue={invoice.balanceDue} />
            </div>

            <div className="grid grid-cols-2 gap-3 text-sm">
              <div>
                <p className="text-muted-foreground">الإجمالي</p>
                <p className="font-semibold">{formatCurrency(invoice.grandTotal)}</p>
              </div>
              <div>
                <p className="text-muted-foreground">المتبقي</p>
                <p
                  className={
                    purchaseBalanceDueTone(invoice.status, invoice.balanceDue) === "due"
                      ? "font-semibold text-amber-700 dark:text-amber-400"
                      : "font-semibold text-muted-foreground"
                  }
                >
                  {formatPurchaseBalanceDue(invoice.status, invoice.balanceDue)}
                </p>
              </div>
            </div>

            <div>
              <p className="text-sm font-medium mb-2">البنود ({invoice.lines.length})</p>
              <ul className="space-y-2 text-sm">
                {invoice.lines.slice(0, 5).map((l) => (
                  <li key={l.id} className="flex justify-between gap-2 border-b pb-2">
                    <span className="truncate">{l.productName}</span>
                    <span className="tabular-nums shrink-0">{formatCurrency(l.lineTotal)}</span>
                  </li>
                ))}
                {invoice.lines.length > 5 && (
                  <li className="text-xs text-muted-foreground">+{invoice.lines.length - 5} بنود أخرى</li>
                )}
              </ul>
            </div>

            <div className="flex flex-wrap gap-2 pt-2">
              <Button size="sm" variant="outline" onClick={() => onPrint(invoice.id)}>
                <Printer className="h-4 w-4 ml-1" />
                طباعة
              </Button>
              {canPay && (
                <Button size="sm" variant="outline" onClick={() => onPay(invoice.id, invoice.balanceDue, invoice.supplierId)}>
                  <CreditCard className="h-4 w-4 ml-1" />
                  دفع
                </Button>
              )}
              {canReturn && (
                <Button size="sm" variant="outline" onClick={() => onReturn(invoice.id)}>
                  <RotateCcw className="h-4 w-4 ml-1" />
                  مرتجع
                </Button>
              )}
              <Button size="sm" asChild>
                <Link href={`/purchases/${invoice.id}`}>
                  <ExternalLink className="h-4 w-4 ml-1" />
                  التفاصيل
                </Link>
              </Button>
            </div>
          </div>
        )}
      </SheetContent>
    </Sheet>
  );
}
