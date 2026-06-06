"use client";

import { useEffect, useMemo, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogFooter } from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { posApi } from "@/lib/api/pos";
import { filterPurchaseCashMethods } from "@/lib/purchases/purchase-payment";
import { formatCurrency } from "@/lib/utils";
import { queryKeys } from "@/lib/query/keys";
import { LoadingState } from "@/components/shared";

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  maxAmount: number;
  onConfirm: (body: { paymentMethodId: number; amount: number; referenceNumber?: string }) => void;
  loading?: boolean;
};

export function RecordSupplierRefundDialog({ open, onOpenChange, maxAmount, onConfirm, loading }: Props) {
  const { data: methods, isLoading: methodsLoading } = useQuery({
    queryKey: queryKeys.pos.paymentMethods,
    queryFn: () => posApi.paymentMethods(),
    enabled: open,
  });

  const cashMethods = useMemo(() => filterPurchaseCashMethods(methods ?? []), [methods]);

  const [methodId, setMethodId] = useState(1);
  const [amount, setAmount] = useState("");
  const [ref, setRef] = useState("");

  useEffect(() => {
    if (open) {
      setAmount(maxAmount.toFixed(2));
      setRef("");
    }
  }, [open, maxAmount]);

  useEffect(() => {
    if (cashMethods.length && !cashMethods.some((m) => m.id === methodId)) {
      setMethodId(cashMethods[0]!.id);
    }
  }, [cashMethods, methodId]);

  const selectedMethod = cashMethods.find((m) => m.id === methodId);
  const needsRef = selectedMethod?.requiresReference ?? false;

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent dir="rtl">
        <DialogHeader>
          <DialogTitle>استرداد نقدي من المورد — {formatCurrency(maxAmount)}</DialogTitle>
        </DialogHeader>
        <p className="text-sm text-muted-foreground">
          استلام مبلغ نقدي أو بنكي من المورد مقابل الرصيد المسترد المسجّل في ذمته.
        </p>
        {methodsLoading ? (
          <LoadingState label="جارٍ تحميل طرق الدفع..." className="py-6" />
        ) : !cashMethods.length ? (
          <p className="text-sm text-muted-foreground py-4">لا توجد طرق دفع متاحة</p>
        ) : (
          <>
            <div className="flex flex-wrap gap-2">
              {cashMethods.map((m) => (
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
            <div>
              <Label>المبلغ</Label>
              <Input
                type="number"
                min={0}
                max={maxAmount}
                step="0.01"
                value={amount}
                onChange={(e) => setAmount(e.target.value)}
              />
            </div>
            <div>
              <Label>{needsRef ? "المرجع (مطلوب)" : "المرجع"}</Label>
              <Input value={ref} onChange={(e) => setRef(e.target.value)} />
            </div>
          </>
        )}
        <DialogFooter>
          <Button variant="outline" onClick={() => onOpenChange(false)}>إلغاء</Button>
          <Button
            onClick={() =>
              onConfirm({
                paymentMethodId: methodId,
                amount: parseFloat(amount),
                referenceNumber: ref.trim() || undefined,
              })
            }
            disabled={loading || methodsLoading || !cashMethods.length || !amount || parseFloat(amount) <= 0}
          >
            تسجيل الاسترداد
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
