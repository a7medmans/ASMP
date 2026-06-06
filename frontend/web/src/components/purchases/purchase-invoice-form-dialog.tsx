"use client";

import { useCallback, useEffect, useMemo, useState } from "react";
import { useMutation, useQuery } from "@tanstack/react-query";
import { Loader2, Package, RefreshCw, Save, Send } from "lucide-react";
import {
  purchasesApi,
  type PurchaseLineInput,
  type PurchaseInvoiceDetail,
} from "@/lib/api/purchases";
import { posApi } from "@/lib/api/pos";
import { queryKeys } from "@/lib/query/keys";
import { resolvePurchaseUnitCost } from "@/lib/purchases/resolve-unit-cost";
import { PurchasePriceVarianceBanner } from "@/components/purchases/purchase-price-variance-banner";
import { useDebounce } from "@/hooks/use-debounce";
import { todayIso } from "@/lib/sales/date-presets";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { Button } from "@/components/ui/button";
import {
  AppDialog,
  FormField,
  FormSection,
  FormActions,
  toast,
} from "@/components/shared";
import { SupplierLookup } from "@/components/purchases/supplier-lookup";
import { QuickSupplierAdd } from "@/components/purchases/quick-supplier-add";
import { ProductLookup } from "@/components/purchases/product-lookup";
import { productDisplayName } from "@/lib/inventory/product-display";
import { QuickProductAdd } from "@/components/purchases/quick-product-add";
import { guessSupplierSearchFields } from "@/lib/purchases/guess-supplier-search-fields";
import { suggestSupplierInvoiceRefLocal } from "@/lib/purchases/suggest-supplier-invoice-ref";
import {
  formatPurchaseBalanceDue,
  formatPurchasePaidAmount,
  purchaseBalanceDueTone,
} from "@/lib/purchases/purchase-invoice-display";
import { formatCurrency } from "@/lib/utils";
import {
  type RemainderHandling,
  computeSupplierCreditBreakdown,
  filterPurchaseCashMethods,
  settlementToPayments,
} from "@/lib/purchases/purchase-payment";
import { PurchaseSettlementSummary } from "@/components/purchases/purchase-settlement-summary";

type LineRow = PurchaseLineInput & {
  productName?: string;
  sku?: string;
  lineSubtotal?: number;
  lineTax?: number;
  lineTotal?: number;
};

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  supplierId?: number | null;
  supplierName?: string;
  invoice?: PurchaseInvoiceDetail | null;
  onSuccess: (invoiceId: number) => void;
};

function calcLine(l: PurchaseLineInput) {
  const sub = l.quantity * l.unitCost;
  const tax = sub * (l.taxRate ?? 15) * 0.01;
  return { sub, tax, total: sub + tax };
}

function buildLineRows(invoice?: PurchaseInvoiceDetail | null): LineRow[] {
  return (
    invoice?.lines.map((l) => {
      const calc = calcLine(l);
      return {
        productId: l.productId,
        productName: l.productName,
        sku: l.sku ?? undefined,
        quantity: l.quantity,
        unitCost: l.unitCost,
        taxRate: l.taxRate,
        lineSubtotal: calc.sub,
        lineTax: calc.tax,
        lineTotal: calc.total,
      };
    }) ?? []
  );
}

function buildInvoicePayload(
  supplierId: number,
  supplierInvoiceNumber: string,
  invoiceDate: string,
  attachmentUrl: string,
  notes: string,
  lines: LineRow[],
) {
  return {
    supplierId,
    supplierInvoiceNumber: supplierInvoiceNumber.trim() || null,
    invoiceDate,
    dueDate: null as string | null,
    attachmentUrl: attachmentUrl.trim() || null,
    notes: notes.trim() || null,
    lines: lines.map((l) => ({
      productId: l.productId,
      quantity: l.quantity,
      unitCost: l.unitCost,
      taxRate: l.taxRate ?? 15,
    })),
  };
}

export function PurchaseInvoiceFormDialog({
  open,
  onOpenChange,
  supplierId: initialSupplierId,
  supplierName: initialSupplierName,
  invoice,
  onSuccess,
}: Props) {
  const isEditDraft = invoice?.status === 1;

  const [supplierId, setSupplierId] = useState<number | null>(
    () => initialSupplierId ?? invoice?.supplierId ?? null,
  );
  const [supplierName, setSupplierName] = useState(
    () => initialSupplierName ?? invoice?.supplierName ?? "",
  );
  const [supplierSearch, setSupplierSearch] = useState("");
  const [supplierInvoiceNumber, setSupplierInvoiceNumber] = useState(
    () => invoice?.supplierInvoiceNumber ?? "",
  );
  const [suggestingRef, setSuggestingRef] = useState(false);
  const [invoiceDate, setInvoiceDate] = useState(() => invoice?.invoiceDate ?? todayIso());
  const [attachmentUrl, setAttachmentUrl] = useState(() => invoice?.attachmentUrl ?? "");
  const [notes, setNotes] = useState(() => invoice?.notes ?? "");
  const [productQ, setProductQ] = useState("");
  const [lines, setLines] = useState<LineRow[]>(() => buildLineRows(invoice));
  const [payAmount, setPayAmount] = useState("");
  const [paymentMode, setPaymentMode] = useState<"on_credit" | "pay_now" | "supplier_credit">("on_credit");
  const [remainderHandling, setRemainderHandling] = useState<RemainderHandling>("defer");
  const [methodId, setMethodId] = useState<number | null>(null);
  const [addingProductId, setAddingProductId] = useState<number | null>(null);
  const [quickAddOpen, setQuickAddOpen] = useState(false);
  const [quickAddSeed, setQuickAddSeed] = useState({ nameAr: "", phone: "" });
  const [quickProductAddOpen, setQuickProductAddOpen] = useState(false);
  const [quickProductAddSeed, setQuickProductAddSeed] = useState("");

  const suggestSupplierRef = useCallback(
    async (excludeInvoiceId?: number) => {
      setSuggestingRef(true);
      try {
        const ref = await purchasesApi.invoices.suggestSupplierNumber({
          excludeInvoiceId,
        });
        setSupplierInvoiceNumber(ref);
      } catch {
        setSupplierInvoiceNumber(suggestSupplierInvoiceRefLocal());
      } finally {
        setSuggestingRef(false);
      }
    },
    [],
  );

  useEffect(() => {
    if (!open) return;

    setSupplierId(initialSupplierId ?? invoice?.supplierId ?? null);
    setSupplierName(initialSupplierName ?? invoice?.supplierName ?? "");
    setSupplierSearch("");
    setSupplierInvoiceNumber(invoice?.supplierInvoiceNumber ?? "");
    setInvoiceDate(invoice?.invoiceDate ?? todayIso());
    setAttachmentUrl(invoice?.attachmentUrl ?? "");
    setNotes(invoice?.notes ?? "");
    setProductQ("");
    setLines(buildLineRows(invoice));
    setPayAmount("");
    setPaymentMode("on_credit");
    setRemainderHandling("defer");
    setMethodId(null);
    setQuickAddOpen(false);
    setQuickAddSeed({ nameAr: "", phone: "" });
    setQuickProductAddOpen(false);
    setQuickProductAddSeed("");

    if (!invoice?.supplierInvoiceNumber) {
      void suggestSupplierRef(isEditDraft ? invoice?.id : undefined);
    }
  }, [open, invoice, initialSupplierId, initialSupplierName, isEditDraft, suggestSupplierRef]);

  const { data: paymentMethods } = useQuery({
    queryKey: queryKeys.pos.paymentMethods,
    queryFn: () => posApi.paymentMethods(),
    enabled: open,
  });

  const { data: supplierCreditInfo } = useQuery({
    queryKey: queryKeys.purchases.supplierCredit(supplierId ?? 0),
    queryFn: () => purchasesApi.suppliers.credit(supplierId!),
    enabled: open && supplierId != null,
  });

  const cashPaymentMethods = useMemo(
    () => filterPurchaseCashMethods(paymentMethods ?? []),
    [paymentMethods],
  );

  const availableSupplierCredit = supplierCreditInfo?.availableCredit ?? 0;
  const canUseSupplierCredit = availableSupplierCredit > 0.01;

  const defaultCashMethodId = useMemo(
    () => cashPaymentMethods.find((m) => m.code === "Cash")?.id ?? cashPaymentMethods[0]?.id ?? null,
    [cashPaymentMethods],
  );

  const varianceCheckLines = useMemo(
    () => lines.map((l) => ({ productId: l.productId, unitCost: l.unitCost })),
    [lines],
  );
  const debouncedVarianceLines = useDebounce(varianceCheckLines, 400);

  const { data: priceVariances = [] } = useQuery({
    queryKey: ["purchases", "price-variance", supplierId, debouncedVarianceLines],
    queryFn: () =>
      purchasesApi.intelligence.checkPriceVariance({
        supplierId: supplierId!,
        lines: debouncedVarianceLines,
      }),
    enabled: open && supplierId != null && debouncedVarianceLines.length > 0,
  });

  const totals = lines.reduce(
    (acc, l) => {
      const { sub, tax, total } = calcLine(l);
      return {
        subtotal: acc.subtotal + sub,
        tax: acc.tax + tax,
        grand: acc.grand + total,
      };
    },
    { subtotal: 0, tax: 0, grand: 0 },
  );

  const creditBreakdown = useMemo(
    () => computeSupplierCreditBreakdown(totals.grand, availableSupplierCredit, remainderHandling),
    [totals.grand, availableSupplierCredit, remainderHandling],
  );

  const switchToSupplierCredit = () => {
    setPaymentMode("supplier_credit");
    setRemainderHandling("defer");
    setMethodId(defaultCashMethodId);
  };

  const switchToPayNow = () => {
    setPaymentMode("pay_now");
    setMethodId((prev) => prev ?? defaultCashMethodId);
    setPayAmount((prev) => {
      if (prev.trim()) return prev;
      return totals.grand > 0 ? totals.grand.toFixed(2) : "";
    });
  };

  const switchToOnCredit = () => {
    setPaymentMode("on_credit");
    setPayAmount("");
    setMethodId(null);
  };

  const saveDraft = useMutation({
    mutationFn: () => {
      if (!supplierId) throw new Error("اختر المورد أولاً");
      return purchasesApi.invoices.saveDraft(
        buildInvoicePayload(supplierId, supplierInvoiceNumber, invoiceDate, attachmentUrl, notes, lines),
        undefined,
        isEditDraft ? invoice?.id : undefined,
      );
    },
    onSuccess: (inv) => {
      toast.success("تم حفظ المسودة");
      onOpenChange(false);
      onSuccess(inv.id);
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const post = useMutation({
    mutationFn: () => {
      if (!supplierId) throw new Error("اختر المورد أولاً");
      const payload = buildInvoicePayload(supplierId, supplierInvoiceNumber, invoiceDate, attachmentUrl, notes, lines);

      let payments: { paymentMethodId: number; amount: number; referenceNumber?: string }[] = [];

      if (paymentMode === "supplier_credit") {
        payments = settlementToPayments({
          creditAmount: creditBreakdown.creditAmount,
          cashAmount: creditBreakdown.cashAmount,
          cashPaymentMethodId: creditBreakdown.cashAmount > 0.01 ? methodId ?? undefined : undefined,
        });
      } else if (paymentMode === "pay_now") {
        const amount = parseFloat(payAmount);
        if (Number.isFinite(amount) && amount > 0 && methodId) {
          payments = [{ paymentMethodId: methodId, amount }];
        }
      }

      return purchasesApi.invoices.post({
        invoiceId: isEditDraft ? invoice?.id : undefined,
        invoice: payload,
        payments,
      });
    },
    onSuccess: (inv) => {
      toast.success("تم ترحيل فاتورة الشراء وتحديث المخزون");
      onOpenChange(false);
      onSuccess(inv.id);
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const addProduct = async (p: { id: number; name: string; nameAr?: string | null; sku: string }) => {
    if (lines.some((l) => l.productId === p.id)) {
      toast.error("المنتج مضاف مسبقاً");
      return;
    }
    setAddingProductId(p.id);
    try {
      const { unitCost, taxRate } = await resolvePurchaseUnitCost(p.id);
      const line: LineRow = {
        productId: p.id,
        productName: productDisplayName(p),
        sku: p.sku,
        quantity: 1,
        unitCost,
        taxRate,
      };
      const calc = calcLine(line);
      setLines((prev) => [...prev, { ...line, ...calc, lineSubtotal: calc.sub, lineTax: calc.tax, lineTotal: calc.total }]);
      setProductQ("");
    } catch (e) {
      toast.error(e instanceof Error ? e.message : "تعذّر جلب تكلفة المنتج");
    } finally {
      setAddingProductId(null);
    }
  };

  const updateLine = (index: number, patch: Partial<LineRow>) => {
    setLines((prev) =>
      prev.map((row, j) => {
        if (j !== index) return row;
        const next = { ...row, ...patch };
        const calc = calcLine(next);
        return { ...next, lineSubtotal: calc.sub, lineTax: calc.tax, lineTotal: calc.total };
      }),
    );
  };

  const canSubmit = supplierId !== null && lines.length > 0;
  const showPaymentSection = totals.grand > 0;

  const handlePost = () => {
    if (paymentMode === "pay_now") {
      const amount = parseFloat(payAmount);
      if (!Number.isFinite(amount) || amount <= 0) {
        toast.error("أدخل مبلغ الدفع");
        return;
      }
      if (amount > totals.grand + 0.001) {
        toast.error("مبلغ الدفع أكبر من إجمالي الفاتورة");
        return;
      }
      if (!methodId) {
        toast.error("اختر طريقة الدفع");
        return;
      }
    }
    if (paymentMode === "supplier_credit") {
      if (creditBreakdown.creditAmount <= 0.01) {
        toast.error("لا يوجد رصيد مسترد كافٍ");
        return;
      }
      if (
        remainderHandling === "cash" &&
        creditBreakdown.cashAmount > 0.01 &&
        !methodId
      ) {
        toast.error("اختر طريقة الدفع للمبلغ المتبقي");
        return;
      }
    }
    post.mutate();
  };

  return (
    <AppDialog
      open={open}
      onOpenChange={onOpenChange}
      title={isEditDraft ? "تعديل مسودة شراء" : "فاتورة شراء جديدة"}
      description="سجّل فاتورة المورد، أضف البنود، ثم احفظها كمسودة أو رحّلها لتحديث المخزون والمحاسبة."
      size="xl"
    >
      <div className="space-y-6">
        <PurchasePriceVarianceBanner variances={priceVariances} />

        <FormSection title="بيانات الفاتورة" description="المورد والمرجع والتاريخ">
          {!initialSupplierId && !invoice && (
            <FormField label="المورد" htmlFor="supplierLookup" required className="sm:col-span-2">
              {supplierId ? (
                <div className="flex items-center gap-2">
                  <Input value={supplierName} readOnly className="bg-muted flex-1" />
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    onClick={() => {
                      setSupplierId(null);
                      setSupplierName("");
                    }}
                  >
                    تغيير
                  </Button>
                </div>
              ) : (
                <div className="space-y-3">
                  <SupplierLookup
                    value={supplierSearch}
                    onChange={setSupplierSearch}
                    onSelect={(s) => {
                      setSupplierId(s.id);
                      setSupplierName(s.nameAr ?? s.name);
                      setSupplierSearch("");
                    }}
                    onRequestAdd={(query) => {
                      setQuickAddSeed(guessSupplierSearchFields(query));
                      setQuickAddOpen(true);
                    }}
                  />
                  <QuickSupplierAdd
                    hideTrigger
                    open={quickAddOpen}
                    onOpenChange={setQuickAddOpen}
                    initialNameAr={quickAddSeed.nameAr}
                    initialPhone={quickAddSeed.phone}
                    onCreated={(s) => {
                      setSupplierId(s.id);
                      setSupplierName(s.nameAr ?? s.name);
                      setSupplierSearch("");
                      setQuickAddOpen(false);
                    }}
                  />
                </div>
              )}
            </FormField>
          )}

          {(initialSupplierId || invoice) && supplierName && (
            <div className="sm:col-span-2 rounded-lg border bg-muted/40 px-4 py-3 text-sm">
              <span className="text-muted-foreground">المورد: </span>
              <span className="font-medium">{supplierName}</span>
            </div>
          )}

          <FormField
            label="رقم فاتورة المورد"
            htmlFor="supplierInvoiceNumber"
            hint="يُقترح تلقائياً كمرجع فريد — يمكنك استبداله برقم الفاتورة الورقية من المورد"
          >
            <div className="flex gap-2">
              <Input
                id="supplierInvoiceNumber"
                dir="ltr"
                className="flex-1 font-mono text-sm"
                value={supplierInvoiceNumber}
                onChange={(e) => {
                  setSupplierInvoiceNumber(e.target.value.toUpperCase());
                }}
                placeholder="SREF-A1B2C3D4"
              />
              <Button
                type="button"
                variant="outline"
                size="sm"
                className="shrink-0 gap-1.5"
                disabled={suggestingRef}
                onClick={() => void suggestSupplierRef(isEditDraft ? invoice?.id : undefined)}
              >
                {suggestingRef ? (
                  <Loader2 className="size-4 animate-spin" />
                ) : (
                  <RefreshCw className="size-4" />
                )}
                اقتراح
              </Button>
            </div>
          </FormField>

          <FormField label="تاريخ الفاتورة" htmlFor="invoiceDate" required>
            <Input
              id="invoiceDate"
              type="date"
              dir="ltr"
              value={invoiceDate}
              onChange={(e) => setInvoiceDate(e.target.value)}
            />
          </FormField>

          <FormField
            label="رابط المرفق"
            htmlFor="attachmentUrl"
            className="sm:col-span-2"
            hint="اختياري — الصق رابط PDF أو صورة الفاتورة من Google Drive أو OneDrive"
          >
            <Input
              id="attachmentUrl"
              dir="ltr"
              value={attachmentUrl}
              onChange={(e) => setAttachmentUrl(e.target.value)}
              placeholder="https://..."
            />
          </FormField>

          <FormField label="ملاحظات" htmlFor="purchaseNotes" className="sm:col-span-2">
            <Textarea
              id="purchaseNotes"
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              rows={2}
              placeholder="ملاحظات داخلية (اختياري)"
              className="resize-none"
            />
          </FormField>
        </FormSection>

        <FormSection title="بنود الفاتورة" description="ابحث عن المنتجات وأضف الكميات والتكلفة">
          <FormField label="إضافة منتج" htmlFor="productSearch" className="sm:col-span-2">
            <div className="space-y-3">
              <ProductLookup
                value={productQ}
                onChange={setProductQ}
                onSelect={(p) => {
                  if (addingProductId === p.id) return;
                  void addProduct(p);
                }}
                onRequestAdd={(query) => {
                  setQuickProductAddSeed(query);
                  setQuickProductAddOpen(true);
                }}
              />
              {addingProductId !== null && (
                <p className="text-xs text-muted-foreground flex items-center gap-1.5">
                  <Loader2 className="size-3.5 animate-spin" />
                  جارٍ إضافة المنتج...
                </p>
              )}
              <QuickProductAdd
                hideTrigger
                open={quickProductAddOpen}
                onOpenChange={setQuickProductAddOpen}
                initialNameAr={quickProductAddSeed}
                onCreated={(p) => {
                  setQuickProductAddOpen(false);
                  void addProduct(p);
                }}
              />
            </div>
          </FormField>
        </FormSection>

        {lines.length === 0 ? (
          <div className="rounded-xl border border-dashed py-10 text-center text-sm text-muted-foreground">
            <Package className="size-8 mx-auto mb-2 opacity-40" />
            <p>لم تُضف منتجات بعد</p>
            <p className="text-xs mt-1">ابحث عن منتج أعلاه لإضافته للفاتورة</p>
          </div>
        ) : (
          <div className="border rounded-xl overflow-hidden text-sm shadow-sm">
            <div className="grid grid-cols-[1fr_72px_88px_72px_88px_40px] gap-2 bg-muted/50 px-3 py-2.5 text-xs text-muted-foreground font-medium">
              <span>المنتج</span>
              <span className="text-center">الكمية</span>
              <span className="text-center">التكلفة</span>
              <span className="text-center">ض%</span>
              <span className="text-end">الإجمالي</span>
              <span />
            </div>
            {lines.map((l, i) => (
              <div
                key={`${l.productId}-${i}`}
                className="grid grid-cols-[1fr_72px_88px_72px_88px_40px] gap-2 px-3 py-2 border-t items-center hover:bg-muted/20"
              >
                <div className="min-w-0">
                  <p className="font-medium truncate">{l.productName}</p>
                  {l.sku && (
                    <p className="text-xs text-muted-foreground" dir="ltr">
                      {l.sku}
                    </p>
                  )}
                </div>
                <Input
                  type="number"
                  min={0.001}
                  step="any"
                  className="h-8 text-center"
                  dir="ltr"
                  value={l.quantity}
                  onChange={(e) => updateLine(i, { quantity: parseFloat(e.target.value) || 0 })}
                />
                <Input
                  type="number"
                  min={0}
                  step="any"
                  className="h-8 text-center"
                  dir="ltr"
                  value={l.unitCost}
                  onChange={(e) => updateLine(i, { unitCost: parseFloat(e.target.value) || 0 })}
                />
                <Input
                  type="number"
                  min={0}
                  className="h-8 text-center"
                  dir="ltr"
                  value={l.taxRate ?? 15}
                  onChange={(e) => updateLine(i, { taxRate: parseFloat(e.target.value) || 0 })}
                />
                <span className="text-end font-medium">{formatCurrency(l.lineTotal ?? 0)}</span>
                <Button
                  type="button"
                  variant="ghost"
                  size="icon"
                  className="size-8 text-muted-foreground hover:text-destructive"
                  onClick={() => setLines((prev) => prev.filter((_, j) => j !== i))}
                >
                  ×
                </Button>
              </div>
            ))}
            <div className="border-t bg-muted/30 px-4 py-3 space-y-1.5 text-sm">
              <div className="flex justify-between">
                <span className="text-muted-foreground">المجموع قبل الضريبة</span>
                <span>{formatCurrency(totals.subtotal)}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-muted-foreground">ضريبة القيمة المضافة</span>
                <span>{formatCurrency(totals.tax)}</span>
              </div>
              <div className="flex justify-between font-semibold text-base pt-1 border-t border-border/60">
                <span>الإجمالي</span>
                <span>{formatCurrency(totals.grand)}</span>
              </div>
            </div>
          </div>
        )}

        {showPaymentSection && (
          <FormSection
            title="التسوية عند الترحيل"
            description="آجل، أو رصيد مسترد (إن وُجد)، أو دفع نقدي"
            className="rounded-xl border bg-muted/20 p-4"
            columns={2}
          >
            <div className="sm:col-span-2 flex flex-wrap gap-2">
              <Button
                type="button"
                size="sm"
                variant={paymentMode === "on_credit" ? "default" : "outline"}
                onClick={switchToOnCredit}
              >
                آجل — على ذمة المورد
              </Button>
              {canUseSupplierCredit && (
                <Button
                  type="button"
                  size="sm"
                  variant={paymentMode === "supplier_credit" ? "default" : "outline"}
                  onClick={switchToSupplierCredit}
                >
                  رصيد مسترد ({formatCurrency(availableSupplierCredit)})
                </Button>
              )}
              <Button
                type="button"
                size="sm"
                variant={paymentMode === "pay_now" ? "default" : "outline"}
                onClick={switchToPayNow}
              >
                دفع نقدي
              </Button>
            </div>

            {paymentMode === "on_credit" ? (
              <p className="sm:col-span-2 text-sm text-muted-foreground rounded-lg border bg-background/60 px-3 py-2">
                تُرحّل الفاتورة كذمة كاملة على المورد ({formatCurrency(totals.grand)}).
              </p>
            ) : paymentMode === "supplier_credit" ? (
              <div className="sm:col-span-2 space-y-4">
                <PurchaseSettlementSummary
                  totalDue={totals.grand}
                  availableCredit={availableSupplierCredit}
                  breakdown={creditBreakdown}
                />
                {creditBreakdown.remainder > 0.01 && (
                  <>
                    <div className="space-y-2">
                      <p className="text-sm font-medium">
                        المتبقي ({formatCurrency(creditBreakdown.remainder)})
                      </p>
                      <div className="flex flex-wrap gap-2">
                        <Button
                          type="button"
                          size="sm"
                          variant={remainderHandling === "defer" ? "default" : "outline"}
                          onClick={() => setRemainderHandling("defer")}
                        >
                          آجل — على ذمة المورد
                        </Button>
                        <Button
                          type="button"
                          size="sm"
                          variant={remainderHandling === "cash" ? "default" : "outline"}
                          onClick={() => setRemainderHandling("cash")}
                        >
                          دفع نقدي الآن
                        </Button>
                      </div>
                    </div>
                    {remainderHandling === "cash" && (
                      <div className="flex flex-wrap gap-1.5">
                        {cashPaymentMethods.map((m) => (
                          <Button
                            key={m.id}
                            type="button"
                            size="sm"
                            variant={methodId === m.id ? "default" : "outline"}
                            onClick={() => setMethodId(m.id)}
                          >
                            {m.nameAr ?? m.name}
                          </Button>
                        ))}
                      </div>
                    )}
                    {remainderHandling === "defer" && (
                      <p className="text-xs text-muted-foreground">
                        يُطبَّق {formatCurrency(creditBreakdown.creditAmount)} من الرصيد، ويبقى{" "}
                        {formatCurrency(creditBreakdown.remainder)} ذمة على المورد.
                      </p>
                    )}
                  </>
                )}
              </div>
            ) : (
              <>
                <FormField label="المبلغ" htmlFor="payAmount">
                  <Input
                    id="payAmount"
                    type="number"
                    min={0}
                    max={totals.grand}
                    step="0.01"
                    dir="ltr"
                    value={payAmount}
                    onChange={(e) => setPayAmount(e.target.value)}
                    placeholder={totals.grand.toFixed(2)}
                  />
                </FormField>
                <FormField label="طريقة الدفع" htmlFor="payMethod">
                  <div className="flex flex-wrap gap-1.5">
                    {cashPaymentMethods.map((m) => (
                      <Button
                        key={m.id}
                        type="button"
                        size="sm"
                        variant={methodId === m.id ? "default" : "outline"}
                        onClick={() => setMethodId(m.id)}
                      >
                        {m.nameAr ?? m.name}
                      </Button>
                    ))}
                  </div>
                </FormField>
              </>
            )}
          </FormSection>
        )}

        <FormActions onCancel={() => onOpenChange(false)} isSubmitting={saveDraft.isPending || post.isPending}>
          <Button
            type="button"
            variant="outline"
            disabled={!canSubmit || saveDraft.isPending || post.isPending}
            onClick={() => saveDraft.mutate()}
          >
            <Save className="size-4" />
            {saveDraft.isPending ? "جارٍ الحفظ..." : "حفظ مسودة"}
          </Button>
          <Button
            type="button"
            disabled={!canSubmit || saveDraft.isPending || post.isPending}
            onClick={handlePost}
          >
            <Send className="size-4" />
            {post.isPending ? "جارٍ الترحيل..." : "ترحيل + زيادة المخزون"}
          </Button>
        </FormActions>
      </div>
    </AppDialog>
  );
}
