"use client";

import { useEffect, useMemo, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogFooter } from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { posApi } from "@/lib/api/pos";
import { purchasesApi } from "@/lib/api/purchases";
import { formatCurrency } from "@/lib/utils";
import { queryKeys } from "@/lib/query/keys";
import { LoadingState } from "@/components/shared";
import { PurchaseSettlementSummary } from "@/components/purchases/purchase-settlement-summary";
import {
  type PurchaseSettlementSubmit,
  type RemainderHandling,
  computeSupplierCreditBreakdown,
  filterPurchaseCashMethods,
} from "@/lib/purchases/purchase-payment";

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  supplierId: number;
  balanceDue: number;
  onConfirm: (plan: PurchaseSettlementSubmit) => void;
  loading?: boolean;
};

type PayTab = "supplier_credit" | "cash";

export function RecordPurchasePaymentDialog({
  open,
  onOpenChange,
  supplierId,
  balanceDue,
  onConfirm,
  loading,
}: Props) {
  const { data: methods, isLoading: methodsLoading } = useQuery({
    queryKey: queryKeys.pos.paymentMethods,
    queryFn: () => posApi.paymentMethods(),
    enabled: open,
  });

  const { data: supplierCredit, isLoading: creditLoading } = useQuery({
    queryKey: queryKeys.purchases.supplierCredit(supplierId),
    queryFn: () => purchasesApi.suppliers.credit(supplierId),
    enabled: open && supplierId > 0,
  });

  const cashMethods = useMemo(() => filterPurchaseCashMethods(methods ?? []), [methods]);
  const availableCredit = supplierCredit?.availableCredit ?? 0;
  const canUseSupplierCredit = availableCredit > 0.01;

  const [tab, setTab] = useState<PayTab>("cash");
  const [remainderHandling, setRemainderHandling] = useState<RemainderHandling>("defer");
  const [cashMethodId, setCashMethodId] = useState(1);
  const [cashAmount, setCashAmount] = useState("");
  const [ref, setRef] = useState("");

  const defaultCashId = cashMethods.find((m) => m.code === "Cash")?.id ?? cashMethods[0]?.id ?? 1;

  const creditBreakdown = useMemo(
    () => computeSupplierCreditBreakdown(balanceDue, availableCredit, remainderHandling),
    [balanceDue, availableCredit, remainderHandling],
  );

  useEffect(() => {
    if (!open) return;
    setRef("");
    setRemainderHandling("defer");
    setTab(canUseSupplierCredit ? "supplier_credit" : "cash");
    setCashMethodId(defaultCashId);
    setCashAmount(balanceDue.toFixed(2));
  }, [open, balanceDue, canUseSupplierCredit, defaultCashId]);

  useEffect(() => {
    if (tab === "cash" && open) {
      setCashAmount(balanceDue.toFixed(2));
    }
  }, [tab, open, balanceDue]);

  const selectedCashMethod = cashMethods.find((m) => m.id === cashMethodId);
  const needsRef = selectedCashMethod?.requiresReference ?? false;
  const isLoading = methodsLoading || creditLoading;

  const submitCreditPlan = (): PurchaseSettlementSubmit => ({
    creditAmount: creditBreakdown.creditAmount,
    cashAmount: creditBreakdown.cashAmount,
    cashPaymentMethodId: creditBreakdown.cashAmount > 0.01 ? cashMethodId : undefined,
    referenceNumber: creditBreakdown.cashAmount > 0.01 ? ref.trim() || undefined : undefined,
  });

  const submitCashPlan = (): PurchaseSettlementSubmit => ({
    creditAmount: 0,
    cashAmount: parseFloat(cashAmount),
    cashPaymentMethodId: cashMethodId,
    referenceNumber: ref.trim() || undefined,
  });

  const canSubmitCredit =
    creditBreakdown.creditAmount > 0.01 &&
    (creditBreakdown.coversAll ||
      remainderHandling === "defer" ||
      (remainderHandling === "cash" &&
        creditBreakdown.cashAmount > 0.01 &&
        (!needsRef || ref.trim().length > 0)));

  const parsedCash = parseFloat(cashAmount);
  const canSubmitCash =
    Number.isFinite(parsedCash) &&
    parsedCash > 0 &&
    parsedCash <= balanceDue + 0.01 &&
    cashMethods.length > 0 &&
    (!needsRef || ref.trim().length > 0);

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent dir="rtl" className="max-w-md">
        <DialogHeader>
          <DialogTitle>تسوية مع المورد — {formatCurrency(balanceDue)}</DialogTitle>
        </DialogHeader>

        {isLoading ? (
          <LoadingState label="جارٍ التحميل..." className="py-6" />
        ) : (
          <>
            <div className="flex flex-wrap gap-2">
              {canUseSupplierCredit && (
                <Button
                  type="button"
                  size="sm"
                  variant={tab === "supplier_credit" ? "default" : "outline"}
                  onClick={() => setTab("supplier_credit")}
                >
                  رصيد مسترد
                </Button>
              )}
              <Button
                type="button"
                size="sm"
                variant={tab === "cash" ? "default" : "outline"}
                onClick={() => setTab("cash")}
              >
                دفع نقدي
              </Button>
            </div>

            {tab === "supplier_credit" && canUseSupplierCredit && (
              <div className="space-y-4">
                <PurchaseSettlementSummary
                  totalDue={balanceDue}
                  availableCredit={availableCredit}
                  breakdown={creditBreakdown}
                />

                {creditBreakdown.remainder > 0.01 && (
                  <div className="space-y-2">
                    <Label>المتبقي ({formatCurrency(creditBreakdown.remainder)}) — كيف تسدّده؟</Label>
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
                )}

                {remainderHandling === "cash" && creditBreakdown.remainder > 0.01 && (
                  <div className="space-y-3 rounded-lg border p-3 bg-background/60">
                    <div>
                      <Label className="mb-2 block">طريقة الدفع للمتبقي</Label>
                      <div className="flex flex-wrap gap-1.5">
                        {cashMethods.map((m) => (
                          <Button
                            key={m.id}
                            type="button"
                            size="sm"
                            variant={cashMethodId === m.id ? "default" : "outline"}
                            onClick={() => setCashMethodId(m.id)}
                          >
                            {m.nameAr ?? m.name}
                          </Button>
                        ))}
                      </div>
                    </div>
                    <div>
                      <Label>{needsRef ? "المرجع (مطلوب)" : "المرجع"}</Label>
                      <Input value={ref} onChange={(e) => setRef(e.target.value)} />
                    </div>
                  </div>
                )}

                {remainderHandling === "defer" && creditBreakdown.remainder > 0.01 && (
                  <p className="text-xs text-muted-foreground">
                    يُطبَّق {formatCurrency(creditBreakdown.creditAmount)} من الرصيد، ويبقى{" "}
                    {formatCurrency(creditBreakdown.remainder)} ذمة على المورد.
                  </p>
                )}
              </div>
            )}

            {tab === "cash" && (
              <div className="space-y-3">
                <div className="flex flex-wrap gap-1.5">
                  {cashMethods.map((m) => (
                    <Button
                      key={m.id}
                      type="button"
                      size="sm"
                      variant={cashMethodId === m.id ? "default" : "outline"}
                      onClick={() => setCashMethodId(m.id)}
                    >
                      {m.nameAr ?? m.name}
                    </Button>
                  ))}
                </div>
                <div>
                  <Label>المبلغ</Label>
                  <Input
                    type="number"
                    min={0}
                    max={balanceDue}
                    step="0.01"
                    value={cashAmount}
                    onChange={(e) => setCashAmount(e.target.value)}
                  />
                </div>
                <div>
                  <Label>{needsRef ? "المرجع (مطلوب)" : "المرجع"}</Label>
                  <Input value={ref} onChange={(e) => setRef(e.target.value)} />
                </div>
              </div>
            )}
          </>
        )}

        <DialogFooter>
          <Button variant="outline" onClick={() => onOpenChange(false)}>
            إلغاء
          </Button>
          <Button
            onClick={() => onConfirm(tab === "supplier_credit" ? submitCreditPlan() : submitCashPlan())}
            disabled={loading || isLoading || (tab === "supplier_credit" ? !canSubmitCredit : !canSubmitCash)}
          >
            {loading
              ? "جارٍ الحفظ..."
              : tab === "supplier_credit"
                ? creditBreakdown.coversAll
                  ? "تطبيق الرصيد"
                  : "تأكيد التسوية"
                : "تسجيل الدفع"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
