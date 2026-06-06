"use client";

import { useState } from "react";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { use } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowRight, Printer, RotateCcw, Ban, CreditCard } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { ContentCard, ConfirmDialog, LoadingState, PageShell, toast } from "@/components/shared";
import { salesApi, invoiceTypeLabels } from "@/lib/api/sales";
import { queryKeys } from "@/lib/query/keys";
import { parseRouteNumericId } from "@/lib/routing/parse-route-id";
import { formatCurrency } from "@/lib/utils";
import { useHotkeys } from "@/hooks/use-hotkeys";
import { SalesInvoiceStatusChip } from "@/components/sales/sales-invoice-status-chip";
import { SalesInvoiceBalanceBar } from "@/components/sales/sales-invoice-balance-bar";
import { SalesInvoiceCustomerCard } from "@/components/sales/sales-invoice-customer-card";
import { SalesInvoiceSection } from "@/components/sales/sales-invoice-section";
import { SalesInvoiceAuditList } from "@/components/sales/sales-invoice-audit-list";
import { SalesReturnDialog } from "@/components/sales/sales-return-dialog";
import { SalesReturnQuickView } from "@/components/sales/sales-return-quick-view";
import { RecordPaymentDialog } from "@/components/sales/record-payment-dialog";
import { ReceiptPrint, printReceipt } from "@/components/pos/receipt-print";
import { usePermissions } from "@/hooks/use-permissions";
import { formatReturnReason } from "@/lib/sales/return-reasons";
import type { PosReceipt } from "@/lib/api/pos";

export default function SalesInvoiceDetailPage({ params }: PageProps<"/sales/[id]">) {
  const { id: rawId } = use(params);
  const pathname = usePathname();
  const id = parseRouteNumericId(rawId, pathname, "sales");
  const qc = useQueryClient();
  const { hasPermission } = usePermissions();
  const canViewAudit = hasPermission("users:read");

  const [showReturn, setShowReturn] = useState(false);
  const [showPay, setShowPay] = useState(false);
  const [showVoid, setShowVoid] = useState(false);
  const [returnQuickViewId, setReturnQuickViewId] = useState<number | null>(null);
  const [receipt, setReceipt] = useState<PosReceipt | null>(null);

  const { data: invoice, isLoading, isError } = useQuery({
    queryKey: queryKeys.sales.detail(id),
    queryFn: () => salesApi.getInvoice(id),
    enabled: !Number.isNaN(id),
  });

  const { data: audit = [] } = useQuery({
    queryKey: queryKeys.sales.audit(id),
    queryFn: () => salesApi.audit(id),
    enabled: !Number.isNaN(id) && canViewAudit,
  });

  const voidMutation = useMutation({
    mutationFn: () => salesApi.voidInvoice(id, "إلغاء من واجهة المبيعات"),
    onSuccess: () => {
      toast.success("تم إلغاء الفاتورة");
      qc.invalidateQueries({ queryKey: queryKeys.sales.all });
      setShowVoid(false);
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const printMutation = useMutation({
    mutationFn: () => salesApi.printInvoice(id),
    onSuccess: (r) => {
      setReceipt(r);
      setTimeout(() => printReceipt(), 300);
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const canReturn =
    !!invoice &&
    invoice.status !== 5 &&
    invoice.status !== 6 &&
    invoice.lines.some((l) => l.returnableQuantity > 0);

  useHotkeys(
    {
      "Shift+P": () => printMutation.mutate(),
      R: () => {
        if (canReturn) setShowReturn(true);
      },
    },
    !!invoice &&
      !showReturn &&
      !showPay &&
      !showVoid &&
      returnQuickViewId == null &&
      !Number.isNaN(id),
  );

  if (Number.isNaN(id)) {
    return <div className="text-center py-12 text-muted-foreground">معرّف غير صالح</div>;
  }
  if (isLoading) return <LoadingState label="جارٍ تحميل الفاتورة..." />;
  if (isError || !invoice) {
    return (
      <div className="text-center py-12 space-y-4">
        <p className="text-muted-foreground">الفاتورة غير موجودة</p>
        <Button asChild variant="outline">
          <Link href="/sales">العودة</Link>
        </Button>
      </div>
    );
  }

  const canPay = invoice.balanceDue > 0.01 && invoice.status !== 5;
  const canVoid = invoice.status !== 5 && invoice.paidAmount < 0.01;

  const headerActions = (
    <div className="flex flex-wrap gap-2">
      <Button variant="outline" onClick={() => printMutation.mutate()} disabled={printMutation.isPending}>
        <Printer className="h-4 w-4 ml-1" />
        طباعة
      </Button>
      {canPay && (
        <Button variant="outline" onClick={() => setShowPay(true)}>
          <CreditCard className="h-4 w-4 ml-1" />
          دفع
        </Button>
      )}
      {canReturn && (
        <Button variant="outline" onClick={() => setShowReturn(true)}>
          <RotateCcw className="h-4 w-4 ml-1" />
          مرتجع
        </Button>
      )}
      {canVoid && (
        <Button variant="destructive" onClick={() => setShowVoid(true)}>
          <Ban className="h-4 w-4 ml-1" />
          إلغاء
        </Button>
      )}
    </div>
  );

  return (
    <div className="space-y-6">
      <Button asChild variant="ghost" size="sm" className="gap-2 -ms-2">
        <Link href="/sales">
          <ArrowRight className="size-4" />
          العودة للمبيعات
        </Link>
      </Button>

      {canPay && (
        <SalesInvoiceBalanceBar balanceDue={invoice.balanceDue} onPay={() => setShowPay(true)} />
      )}

      <PageShell
        title={invoice.invoiceNumber}
        description={`${invoiceTypeLabels[invoice.invoiceType]} · ${invoice.invoiceDate}`}
        actions={headerActions}
      >
        <div className="mb-4">
          <SalesInvoiceStatusChip invoice={invoice} />
        </div>

        <div className="grid gap-6 lg:grid-cols-3">
          <div className="lg:col-span-2 space-y-4">
            <ContentCard title="البنود" noPadding contentClassName="overflow-x-auto">
              <table className="w-full text-sm">
                <thead>
                  <tr className="border-b bg-muted/30 text-muted-foreground">
                    <th className="text-right py-3 px-4 font-medium">الوصف</th>
                    <th className="text-right py-3 px-4 font-medium">الكمية</th>
                    <th className="text-right py-3 px-4 font-medium">السعر</th>
                    <th className="text-right py-3 px-4 font-medium">ض.ق.م</th>
                    <th className="text-right py-3 px-4 font-medium">الإجمالي</th>
                  </tr>
                </thead>
                <tbody>
                  {invoice.lines.map((l) => (
                    <tr key={l.id} className="border-b last:border-0">
                      <td className="py-3 px-4">{l.description}</td>
                      <td className="py-3 px-4 tabular-nums">{l.quantity}</td>
                      <td className="py-3 px-4 tabular-nums">{formatCurrency(l.unitPrice)}</td>
                      <td className="py-3 px-4 tabular-nums">{l.taxRate}%</td>
                      <td className="py-3 px-4 tabular-nums font-medium">{formatCurrency(l.lineTotal)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </ContentCard>

            <SalesInvoiceSection
              title="المدفوعات"
              count={invoice.payments.length}
              defaultOpen={invoice.payments.length > 0}
            >
              {invoice.payments.length === 0 ? (
                <p className="py-3 text-sm text-muted-foreground">لا توجد مدفوعات</p>
              ) : (
                <ul className="divide-y">
                  {invoice.payments.map((p) => (
                    <li key={p.id} className="flex justify-between gap-4 py-3 text-sm first:pt-1">
                      <div className="min-w-0">
                        <p className="font-medium">{p.paymentNumber}</p>
                        <p className="text-muted-foreground text-xs mt-0.5">
                          {p.methodNameAr ?? p.methodName}
                          {p.referenceNumber && ` · ${p.referenceNumber}`}
                          {` · ${p.paymentDate}`}
                        </p>
                      </div>
                      <span className="shrink-0 tabular-nums font-medium">{formatCurrency(p.amount)}</span>
                    </li>
                  ))}
                </ul>
              )}
            </SalesInvoiceSection>

            <SalesInvoiceSection
              title="المرتجعات"
              count={invoice.returns.length}
              defaultOpen={invoice.returns.length > 0}
            >
              {invoice.returns.length === 0 ? (
                <p className="py-3 text-sm text-muted-foreground">لا توجد مرتجعات</p>
              ) : (
                <ul className="divide-y">
                  {invoice.returns.map((r) => (
                    <li key={r.id}>
                      <button
                        type="button"
                        className="flex w-full justify-between gap-4 py-3 text-sm first:pt-1 text-right hover:bg-muted/40 px-1 -mx-1 rounded-md"
                        onClick={() => setReturnQuickViewId(r.id)}
                      >
                        <div className="min-w-0">
                          <p className="font-medium text-primary">{r.returnNumber}</p>
                          <p className="text-muted-foreground text-xs mt-0.5">{r.returnDate}</p>
                          {r.reason && (
                            <p className="text-xs mt-1">{formatReturnReason(r.reason)}</p>
                          )}
                        </div>
                        <span className="shrink-0 tabular-nums font-medium text-destructive">
                          {formatCurrency(r.grandTotal)}
                        </span>
                      </button>
                    </li>
                  ))}
                </ul>
              )}
            </SalesInvoiceSection>

            {canViewAudit && (
              <SalesInvoiceSection title="سجل التغييرات" count={audit.length} defaultOpen={false}>
                <SalesInvoiceAuditList events={audit} />
              </SalesInvoiceSection>
            )}
          </div>

          <aside className="space-y-4">
            <SalesInvoiceCustomerCard
              customerId={invoice.customerId}
              customerName={invoice.customerName}
              vehicleId={invoice.vehicleId}
              vehiclePlate={invoice.vehiclePlate}
              serviceOrderId={invoice.serviceOrderId}
              invoiceDate={invoice.invoiceDate}
              dueDate={invoice.dueDate}
              notes={invoice.notes}
            />

            <Card>
              <CardHeader className="pb-3">
                <CardTitle className="text-base">الملخص المالي</CardTitle>
              </CardHeader>
              <CardContent className="space-y-2 text-sm">
                {[
                  { label: "المجموع", value: invoice.subtotal },
                  { label: "الخصم", value: invoice.discountAmount },
                  { label: "الضريبة", value: invoice.taxAmount },
                ].map((row) => (
                  <div key={row.label} className="flex justify-between gap-2">
                    <span className="text-muted-foreground">{row.label}</span>
                    <span className="tabular-nums">{formatCurrency(row.value)}</span>
                  </div>
                ))}
                <div className="border-t pt-2 flex justify-between gap-2 font-semibold">
                  <span>الإجمالي</span>
                  <span className="tabular-nums">{formatCurrency(invoice.grandTotal)}</span>
                </div>
                <div className="flex justify-between gap-2">
                  <span className="text-muted-foreground">المدفوع</span>
                  <span className="tabular-nums text-green-700 dark:text-green-400">
                    {formatCurrency(invoice.paidAmount)}
                  </span>
                </div>
                {invoice.balanceDue > 0.01 && (
                  <div className="flex justify-between gap-2 font-semibold text-amber-700 dark:text-amber-400">
                    <span>المتبقي</span>
                    <span className="tabular-nums">{formatCurrency(invoice.balanceDue)}</span>
                  </div>
                )}
              </CardContent>
            </Card>
          </aside>
        </div>
      </PageShell>

      <SalesReturnDialog
        invoice={invoice}
        open={showReturn}
        onOpenChange={setShowReturn}
        onSuccess={() => {
          qc.invalidateQueries({ queryKey: queryKeys.sales.detail(id) });
          qc.invalidateQueries({ queryKey: queryKeys.sales.all });
        }}
      />
      <RecordPaymentDialog
        invoiceId={id}
        balanceDue={invoice.balanceDue}
        open={showPay}
        onOpenChange={setShowPay}
        onSuccess={() => {
          qc.invalidateQueries({ queryKey: queryKeys.sales.detail(id) });
          qc.invalidateQueries({ queryKey: queryKeys.sales.all });
        }}
      />
      <ConfirmDialog
        open={showVoid}
        onOpenChange={setShowVoid}
        title="إلغاء الفاتورة"
        description="هل أنت متأكد؟ لا يمكن التراجع عن الإلغاء."
        confirmText="إلغاء الفاتورة"
        destructive
        onConfirm={() => voidMutation.mutate()}
        loading={voidMutation.isPending}
      />
      {receipt && <ReceiptPrint receipt={receipt} />}

      <SalesReturnQuickView
        returnId={returnQuickViewId}
        open={returnQuickViewId != null}
        onOpenChange={(open) => !open && setReturnQuickViewId(null)}
      />
    </div>
  );
}
