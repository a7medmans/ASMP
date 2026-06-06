"use client";



import { useState } from "react";

import Link from "next/link";

import { useParams } from "next/navigation";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";

import { ArrowRight, CreditCard, Edit, Send, Printer, RotateCcw, Ban, ExternalLink, Banknote } from "lucide-react";

import { Button } from "@/components/ui/button";

import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";

import { ContentCard, ConfirmDialog, LoadingState, toast } from "@/components/shared";

import { purchasesApi } from "@/lib/api/purchases";

import { queryKeys } from "@/lib/query/keys";

import { formatCurrency } from "@/lib/utils";
import { PurchaseInvoiceAmountsBar } from "@/components/purchases/purchase-invoice-amounts-bar";
import { PurchaseInvoiceInventoryTab } from "@/components/purchases/purchase-invoice-inventory-tab";
import { PurchaseInvoiceJournalTab } from "@/components/purchases/purchase-invoice-journal-tab";
import { PurchaseStatusChip } from "@/components/purchases/purchase-status-chip";

import { RecordPurchasePaymentDialog } from "@/components/purchases/record-purchase-payment-dialog";
import {
  executePurchaseSettlement,
  purchaseSettlementSuccessMessage,
  type PurchaseSettlementSubmit,
} from "@/lib/purchases/purchase-payment";
import { RecordSupplierRefundDialog } from "@/components/purchases/record-supplier-refund-dialog";

import { PurchaseInvoiceFormDialog } from "@/components/purchases/purchase-invoice-form-dialog";

import { PurchaseReturnDialog } from "@/components/purchases/purchase-return-dialog";

import { printPurchaseInvoice } from "@/components/purchases/purchase-invoice-print";

import { ThreeWayMatchPanel } from "@/components/purchases/three-way-match-panel";

import { usePermissions } from "@/hooks/use-permissions";



export default function PurchaseDetailPage() {

  const id = Number(useParams().id);

  const qc = useQueryClient();

  const { canWritePurchases } = usePermissions();

  const [showPay, setShowPay] = useState(false);
  const [showRefund, setShowRefund] = useState(false);

  const [showEditDraft, setShowEditDraft] = useState(false);

  const [showReturn, setShowReturn] = useState(false);

  const [showVoid, setShowVoid] = useState(false);



  const { data: inv, isLoading, isError } = useQuery({

    queryKey: queryKeys.purchases.detail(id),

    queryFn: () => purchasesApi.invoices.get(id),

    enabled: !Number.isNaN(id),

  });

  const { data: supplierCredit } = useQuery({
    queryKey: queryKeys.purchases.supplierCredit(inv?.supplierId ?? 0),
    queryFn: () => purchasesApi.suppliers.credit(inv!.supplierId),
    enabled: !!inv?.supplierId,
  });



  const payMutation = useMutation({
    mutationFn: (plan: PurchaseSettlementSubmit) =>
      executePurchaseSettlement((body) => purchasesApi.invoices.pay(id, body), plan),
    onSuccess: (_data, plan) => {
      toast.success(purchaseSettlementSuccessMessage(plan));
      qc.invalidateQueries({ queryKey: queryKeys.purchases.all });
      setShowPay(false);
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const refundMutation = useMutation({
    mutationFn: (body: { paymentMethodId: number; amount: number; referenceNumber?: string }) =>
      purchasesApi.suppliers.refund(inv!.supplierId, body),
    onSuccess: () => {
      toast.success("تم تسجيل الاسترداد النقدي");
      qc.invalidateQueries({ queryKey: queryKeys.purchases.all });
      setShowRefund(false);
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const postDraft = useMutation({

    mutationFn: () => {

      if (!inv) throw new Error("الفاتورة غير محمّلة");

      return purchasesApi.invoices.post({

        invoiceId: inv.id,

        invoice: {

          supplierId: inv.supplierId,

          supplierInvoiceNumber: inv.supplierInvoiceNumber,

          invoiceDate: inv.invoiceDate,

          dueDate: inv.dueDate,

          attachmentUrl: inv.attachmentUrl,

          notes: inv.notes,

          purchaseOrderId: inv.purchaseOrderId ?? undefined,

          goodsReceiptId: inv.goodsReceiptId ?? undefined,

          lines: inv.lines.map((l) => ({

            productId: l.productId,

            quantity: l.quantity,

            unitCost: l.unitCost,

            taxRate: l.taxRate,

            poLineId: l.poLineId ?? undefined,

            grnLineId: l.grnLineId ?? undefined,

          })),

        },

        payments: [],

      });

    },

    onSuccess: () => {

      toast.success("تم ترحيل الفاتورة وتحديث المخزون");

      qc.invalidateQueries({ queryKey: queryKeys.purchases.all });

    },

    onError: (e: Error) => toast.error(e.message),

  });



  const voidMutation = useMutation({

    mutationFn: () => purchasesApi.invoices.void(id, "إلغاء من واجهة المشتريات"),

    onSuccess: () => {

      toast.success("تم إلغاء الفاتورة");

      qc.invalidateQueries({ queryKey: queryKeys.purchases.all });

      setShowVoid(false);

    },

    onError: (e: Error) => toast.error(e.message),

  });



  if (Number.isNaN(id)) return <div className="text-center py-12">معرّف غير صالح</div>;

  if (isLoading) return <LoadingState label="جارٍ تحميل الفاتورة..." />;

  if (isError || !inv) {

    return (

      <div className="text-center py-12">

        <p className="text-muted-foreground">الفاتورة غير موجودة</p>

        <Button asChild variant="outline" className="mt-4">

          <Link href="/purchases">العودة</Link>

        </Button>

      </div>

    );

  }



  const isDraft = inv.status === 1;

  const canPay = !isDraft && inv.balanceDue > 0.01 && inv.status !== 5 && inv.status !== 6;

  const invoiceCredit = inv.supplierCreditAmount ?? 0;

  const supplierAvailableCredit = supplierCredit?.availableCredit ?? 0;

  const canRefundCash =
    canWritePurchases &&
    !isDraft &&
    inv.status !== 5 &&
    invoiceCredit > 0.01 &&
    supplierAvailableCredit > 0.01;

  const refundMaxAmount = Math.min(invoiceCredit, supplierAvailableCredit);

  const canReturn =

    !isDraft &&

    inv.status !== 5 &&

    inv.status !== 6 &&

    inv.lines.some((l) => (l.returnableQuantity ?? 0) > 0);

  const canVoid =

    canWritePurchases &&

    !isDraft &&

    inv.status !== 5 &&

    inv.paidAmount < 0.01 &&

    (inv.returns?.length ?? 0) === 0;



  const handlePrint = () => printPurchaseInvoice(inv);



  return (

    <div className="space-y-6">

      <div className="flex flex-wrap items-center gap-4">

        <Button variant="ghost" size="icon" asChild>

          <Link href="/purchases">

            <ArrowRight className="h-5 w-5" />

          </Link>

        </Button>

        <div className="flex-1 min-w-0">

          <h1 className="text-2xl font-bold">{inv.invoiceNumber}</h1>

          <p className="text-muted-foreground text-sm">

            <Link href={`/purchases/suppliers/${inv.supplierId}`} className="text-primary hover:underline">

              {inv.supplierName}

            </Link>

            {" · "}

            {inv.invoiceDate}

            {inv.supplierInvoiceNumber && (

              <span className="ms-2" dir="ltr">

                ({inv.supplierInvoiceNumber})

              </span>

            )}

          </p>

          <div className="mt-2 flex flex-wrap items-center gap-2">

            <PurchaseStatusChip status={inv.status} balanceDue={inv.balanceDue} />

            {inv.orderNumber && inv.purchaseOrderId && (
              <Button variant="link" size="sm" className="h-auto p-0 text-muted-foreground" asChild>
                <Link href={`/purchases?tab=orders`}>
                  <ExternalLink className="h-3 w-3 ml-1" />
                  أمر {inv.orderNumber}
                </Link>
              </Button>
            )}

            {inv.grnNumber && inv.goodsReceiptId && (
              <Button variant="link" size="sm" className="h-auto p-0 text-muted-foreground" asChild>
                <Link href={`/purchases?tab=receipts`}>
                  <ExternalLink className="h-3 w-3 ml-1" />
                  GRN {inv.grnNumber}
                </Link>
              </Button>
            )}

          </div>

        </div>

        <div className="flex flex-wrap gap-2">

          {!isDraft && (

            <Button variant="outline" onClick={handlePrint}>

              <Printer className="h-4 w-4 ml-1" />

              طباعة

            </Button>

          )}

          {isDraft && canWritePurchases && (

            <>

              <Button variant="outline" onClick={() => setShowEditDraft(true)}>

                <Edit className="h-4 w-4 ml-1" />

                تعديل المسودة

              </Button>

              <Button onClick={() => postDraft.mutate()} disabled={postDraft.isPending}>

                <Send className="h-4 w-4 ml-1" />

                {postDraft.isPending ? "جارٍ الترحيل..." : "ترحيل الفاتورة"}

              </Button>

            </>

          )}

          {canPay && canWritePurchases && (

            <Button onClick={() => setShowPay(true)}>

              <CreditCard className="h-4 w-4 ml-1" />

              دفع للمورد

            </Button>

          )}

          {canRefundCash && (

            <Button variant="outline" onClick={() => setShowRefund(true)}>

              <Banknote className="h-4 w-4 ml-1" />

              استرداد نقدي

            </Button>

          )}

          {canReturn && canWritePurchases && (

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

          {inv.attachmentUrl && (

            <Button variant="outline" asChild>

              <a href={inv.attachmentUrl} target="_blank" rel="noreferrer">

                المرفق

              </a>

            </Button>

          )}

        </div>

      </div>



      {isDraft && (

        <ContentCard className="p-4 border-amber-200 bg-amber-50 dark:bg-amber-950/20 dark:border-amber-900">

          <p className="text-sm text-amber-900 dark:text-amber-200">

            هذه فاتورة <strong>مسودة</strong> — لم يتم تحديث المخزون أو تسجيل القيد المحاسبي بعد.

            {inv.goodsReceiptId && " المخزون مُحدَّث مسبقاً عبر إشعار الاستلام."}

          </p>

        </ContentCard>

      )}

      <ThreeWayMatchPanel match={inv.match} />

      <PurchaseInvoiceAmountsBar
        subtotal={inv.subtotal}
        taxAmount={inv.taxAmount}
        grandTotal={inv.grandTotal}
        paidAmount={inv.paidAmount}
        balanceDue={inv.balanceDue}
        supplierCreditAmount={inv.supplierCreditAmount}
        status={inv.status}
      />



      <Tabs defaultValue="lines">

        <TabsList>

          <TabsTrigger value="lines">البنود</TabsTrigger>

          <TabsTrigger value="payments">المدفوعات ({inv.payments.length})</TabsTrigger>

          <TabsTrigger value="inventory">المخزون</TabsTrigger>

          <TabsTrigger value="journal">القيد</TabsTrigger>

          {(inv.returns?.length ?? 0) > 0 && (

            <TabsTrigger value="returns">المرتجعات ({inv.returns!.length})</TabsTrigger>

          )}

        </TabsList>



        <TabsContent value="lines" className="mt-4">

          <ContentCard title="بنود الفاتورة" noPadding>
            <div className="overflow-x-auto">
              <table className="w-full table-fixed border-collapse text-sm">
                <colgroup>
                  <col className="w-[26%]" />
                  <col className="w-[12%]" />
                  <col className="w-[10%]" />
                  <col className="w-[12%]" />
                  <col className="w-[12%]" />
                  <col className="w-[14%]" />
                  <col className="w-[14%]" />
                </colgroup>
                <thead>
                  <tr className="border-b bg-muted/40 text-muted-foreground text-xs">
                    <th className="text-start py-2.5 px-4 font-medium">المنتج</th>
                    <th className="text-start py-2.5 px-3 font-medium">SKU</th>
                    <th className="text-end py-2.5 px-3 font-medium">الكمية</th>
                    <th className="text-end py-2.5 px-3 font-medium">التكلفة</th>
                    <th className="text-end py-2.5 px-3 font-medium">الضريبة</th>
                    <th className="text-end py-2.5 px-3 font-medium">الإجمالي</th>
                    <th className="text-end py-2.5 px-4 font-medium">قابل للإرجاع</th>
                  </tr>
                </thead>
                <tbody>
                  {inv.lines.map((l) => (
                    <tr key={l.id} className="border-b last:border-0 hover:bg-muted/20">
                      <td className="py-2.5 px-4 text-start align-middle">
                        <p className="font-medium truncate">{l.productName}</p>
                      </td>
                      <td className="py-2.5 px-3 text-start align-middle font-mono text-xs truncate" dir="ltr">
                        {l.sku ?? "—"}
                      </td>
                      <td className="py-2.5 px-3 text-end align-middle tabular-nums whitespace-nowrap">
                        {l.quantity.toLocaleString()}
                      </td>
                      <td className="py-2.5 px-3 text-end align-middle tabular-nums whitespace-nowrap">
                        {formatCurrency(l.unitCost)}
                      </td>
                      <td className="py-2.5 px-3 text-end align-middle tabular-nums whitespace-nowrap">
                        {formatCurrency(l.taxAmount ?? l.lineTotal - l.quantity * l.unitCost)}
                      </td>
                      <td className="py-2.5 px-3 text-end align-middle tabular-nums whitespace-nowrap font-medium">
                        {formatCurrency(l.lineTotal)}
                      </td>
                      <td className="py-2.5 px-4 text-end align-middle tabular-nums whitespace-nowrap">
                        {(l.returnableQuantity ?? l.quantity).toLocaleString()}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </ContentCard>

        </TabsContent>



        <TabsContent value="payments" className="mt-4">

          <ContentCard title="المدفوعات">

            {inv.payments.length === 0 ? (

              <p className="text-sm text-muted-foreground p-4">لا توجد مدفوعات مسجّلة</p>

            ) : (

              <div className="divide-y">

                {inv.payments.map((p) => (

                  <div key={p.id} className="p-3 flex justify-between text-sm">

                    <span>

                      {p.paymentNumber} — {p.methodName} · {p.paymentDate}

                      {p.referenceNumber && <span className="text-muted-foreground ms-2" dir="ltr">({p.referenceNumber})</span>}

                    </span>

                    <span className="font-medium">{formatCurrency(p.amount)}</span>

                  </div>

                ))}

              </div>

            )}

          </ContentCard>

        </TabsContent>



        <TabsContent value="inventory" className="mt-4">
          <PurchaseInvoiceInventoryTab invoice={inv} />
        </TabsContent>



        <TabsContent value="journal" className="mt-4">
          <PurchaseInvoiceJournalTab invoice={inv} />
        </TabsContent>



        {(inv.returns?.length ?? 0) > 0 && (

          <TabsContent value="returns" className="mt-4">

            <ContentCard title="مرتجعات المشتريات">

              <div className="divide-y">

                {inv.returns!.map((r) => (

                  <div key={r.id} className="p-3 flex justify-between text-sm">

                    <span>

                      {r.returnNumber} · {r.returnDate}

                      {r.reason && <span className="text-muted-foreground ms-2">({r.reason})</span>}

                    </span>

                    <span className="font-medium text-red-600 dark:text-red-400">-{formatCurrency(r.grandTotal)}</span>

                  </div>

                ))}

              </div>

            </ContentCard>

          </TabsContent>

        )}

      </Tabs>



      {inv.notes && (

        <ContentCard title="ملاحظات" className="p-4 text-sm">

          {inv.notes}

        </ContentCard>

      )}



      <RecordPurchasePaymentDialog

        open={showPay}

        onOpenChange={setShowPay}

        supplierId={inv.supplierId}

        balanceDue={inv.balanceDue}

        onConfirm={(body) => payMutation.mutate(body)}

        loading={payMutation.isPending}

      />

      <RecordSupplierRefundDialog
        open={showRefund}
        onOpenChange={setShowRefund}
        maxAmount={refundMaxAmount}
        onConfirm={(body) => refundMutation.mutate(body)}
        loading={refundMutation.isPending}
      />



      {showEditDraft && (

        <PurchaseInvoiceFormDialog

          open

          onOpenChange={setShowEditDraft}

          invoice={inv}

          supplierId={inv.supplierId}

          supplierName={inv.supplierName}

          onSuccess={() => {

            qc.invalidateQueries({ queryKey: queryKeys.purchases.detail(id) });

            setShowEditDraft(false);

          }}

        />

      )}



      {showReturn && (

        <PurchaseReturnDialog

          invoice={inv}

          open={showReturn}

          onOpenChange={setShowReturn}

          onSuccess={() => qc.invalidateQueries({ queryKey: queryKeys.purchases.all })}

        />

      )}



      <ConfirmDialog

        open={showVoid}

        onOpenChange={setShowVoid}

        title="إلغاء فاتورة الشراء"

        description="هل أنت متأكد من إلغاء هذه الفاتورة؟ لا يمكن التراجع عن هذا الإجراء."

        destructive

        confirmText="إلغاء الفاتورة"

        onConfirm={() => voidMutation.mutate()}

        loading={voidMutation.isPending}

      />

    </div>

  );

}


