"use client";

import { useEffect, useMemo, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogFooter,
} from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { posApi, type PosPaymentInput } from "@/lib/api/pos";
import { formatCurrency } from "@/lib/utils";
import { queryKeys } from "@/lib/query/keys";
import { PosSaleContextBadge } from "@/components/pos/pos-sale-context-badge";
import { isOnAccountMethod, isImmediateMethod, isBnplMethod } from "@/lib/pos/payment-settlement";
import { cn } from "@/lib/utils";

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  grandTotal: number;
  customerId?: number | null;
  vehicleId?: number | null;
  saleMode?: 1 | 2;
  onConfirm: (payments: PosPaymentInput[]) => void;
  loading?: boolean;
};

type PayRow = { methodId: number; amount: string; ref: string };

export function PaymentDialog({
  open,
  onOpenChange,
  grandTotal,
  customerId,
  vehicleId,
  saleMode,
  onConfirm,
  loading,
}: Props) {
  const { data: methods = [] } = useQuery({
    queryKey: queryKeys.pos.paymentMethods,
    queryFn: () => posApi.paymentMethods(),
    enabled: open,
  });

  const { data: creditInfo } = useQuery({
    queryKey: ["pos", "credit", customerId],
    queryFn: () => posApi.customerCredit(customerId!),
    enabled: open && customerId != null,
  });

  const creditMethod = methods.find((m) => isOnAccountMethod(m));
  const bnplMethods = methods.filter(isBnplMethod);
  const [rows, setRows] = useState<PayRow[]>([]);

  useEffect(() => {
    if (open && methods.length > 0) {
      const cash = methods.find((m) => m.code === "Cash") ?? methods.find(isImmediateMethod) ?? methods[0];
      setRows([{ methodId: cash.id, amount: grandTotal.toFixed(2), ref: "" }]);
    }
  }, [open, methods, grandTotal]);

  const methodMap = useMemo(() => new Map(methods.map((m) => [m.id, m])), [methods]);

  const immediatePaid = rows.reduce((s, r) => {
    const m = methodMap.get(r.methodId);
    if (m && isImmediateMethod(m)) return s + (parseFloat(r.amount) || 0);
    return s;
  }, 0);

  const bnplPaid = rows.reduce((s, r) => {
    const m = methodMap.get(r.methodId);
    if (m && isBnplMethod(m)) return s + (parseFloat(r.amount) || 0);
    return s;
  }, 0);

  const onAccountPaid = rows.reduce((s, r) => {
    const m = methodMap.get(r.methodId);
    if (m && isOnAccountMethod(m)) return s + (parseFloat(r.amount) || 0);
    return s;
  }, 0);

  const change = Math.max(0, immediatePaid - Math.max(0, grandTotal - bnplPaid - onAccountPaid));
  const remaining = Math.max(0, grandTotal - immediatePaid - bnplPaid - onAccountPaid);
  const creditNeeded = remaining;

  const creditOk =
    creditNeeded <= 0.01 ||
    (onAccountPaid >= creditNeeded - 0.01 &&
      customerId != null &&
      creditInfo != null &&
      creditNeeded <= creditInfo.availableCredit + 0.01);

  const canSubmit =
    rows.some((r) => parseFloat(r.amount) > 0) &&
    remaining <= 0.01 &&
    creditOk &&
    rows.every((r) => {
      const m = methodMap.get(r.methodId);
      if (!m || parseFloat(r.amount) <= 0) return true;
      if (isOnAccountMethod(m)) return customerId != null;
      if (isBnplMethod(m)) return customerId != null && r.ref.trim().length > 0;
      if (m.requiresReference) return r.ref.trim().length > 0;
      return true;
    });

  const fillCreditRemainder = () => {
    if (!creditMethod || creditNeeded <= 0.01) return;
    if (!customerId) return;
    setRows((prev) => {
      const withoutCredit = prev.filter((r) => {
        const m = methodMap.get(r.methodId);
        return !m || !isOnAccountMethod(m);
      });
      return [
        ...withoutCredit,
        { methodId: creditMethod.id, amount: creditNeeded.toFixed(2), ref: "" },
      ];
    });
  };

  const submit = () => {
    if (!canSubmit || loading) return;
    const payments: PosPaymentInput[] = rows
      .filter((r) => parseFloat(r.amount) > 0)
      .map((r) => ({
        paymentMethodId: r.methodId,
        amount: parseFloat(r.amount),
        referenceNumber: r.ref || null,
      }));
    onConfirm(payments);
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-lg" dir="rtl">
        <DialogHeader>
          <DialogTitle>الدفع — {formatCurrency(grandTotal)}</DialogTitle>
        </DialogHeader>
        {saleMode === 2 && vehicleId && (
          <p className="text-xs rounded-lg border border-sky-200 bg-sky-50 px-3 py-2 text-sky-800 dark:border-sky-900 dark:bg-sky-950/40 dark:text-sky-300">
            عمل مركز الخدمة — سيُنشأ زيارة وأمر صيانة تلقائياً إن لم يوجدا
          </p>
        )}
        {saleMode === 1 && vehicleId && (
          <p className="text-xs rounded-lg border border-violet-200 bg-violet-50 px-3 py-2 text-violet-800 dark:border-violet-900 dark:bg-violet-950/40 dark:text-violet-300">
            بيع سريع — يُسجَّل في سجل المركبة كمبيعات مصنّفة
          </p>
        )}
        <PosSaleContextBadge compact />

        {customerId && creditInfo && (
          <div className="rounded-lg border bg-muted/30 p-3 text-xs space-y-1">
            <div className="flex justify-between">
              <span className="text-muted-foreground">ذمم العميل (GL)</span>
              <span className="tabular-nums">{formatCurrency(creditInfo.glBalance)}</span>
            </div>
            <div className="flex justify-between">
              <span className="text-muted-foreground">الحد الائتماني</span>
              <span className="tabular-nums">{formatCurrency(creditInfo.creditLimit)}</span>
            </div>
            <div className="flex justify-between font-medium">
              <span>متاح للبيع على الآجل</span>
              <span
                className={cn(
                  "tabular-nums",
                  creditInfo.availableCredit <= 0 && "text-destructive",
                )}
              >
                {formatCurrency(creditInfo.availableCredit)}
              </span>
            </div>
          </div>
        )}

        <div className="space-y-3 max-h-[50vh] overflow-y-auto">
          {rows.map((row, idx) => {
            const method = methodMap.get(row.methodId);
            const isCredit = method && isOnAccountMethod(method);
            const isBnpl = method && isBnplMethod(method);
            return (
              <div key={idx} className="grid gap-2 p-3 rounded-lg border bg-muted/30">
                <div className="flex gap-2 flex-wrap">
                  {methods.filter(isImmediateMethod).map((m) => (
                    <Button
                      key={m.id}
                      type="button"
                      size="sm"
                      variant={row.methodId === m.id ? "default" : "outline"}
                      onClick={() =>
                        setRows((prev) =>
                          prev.map((r, i) => (i === idx ? { ...r, methodId: m.id } : r)),
                        )
                      }
                    >
                      {m.nameAr ?? m.name}
                    </Button>
                  ))}
                  {creditMethod && (
                    <Button
                      type="button"
                      size="sm"
                      variant={row.methodId === creditMethod.id ? "default" : "outline"}
                      disabled={!customerId}
                      onClick={() =>
                        setRows((prev) =>
                          prev.map((r, i) => (i === idx ? { ...r, methodId: creditMethod.id } : r)),
                        )
                      }
                    >
                      {creditMethod.nameAr ?? creditMethod.name}
                    </Button>
                  )}
                  {bnplMethods.map((m) => (
                    <Button
                      key={m.id}
                      type="button"
                      size="sm"
                      variant={row.methodId === m.id ? "default" : "outline"}
                      disabled={!customerId}
                      className="border-violet-300 dark:border-violet-700"
                      onClick={() =>
                        setRows((prev) =>
                          prev.map((r, i) => (i === idx ? { ...r, methodId: m.id } : r)),
                        )
                      }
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
                    step="0.01"
                    value={row.amount}
                    onChange={(e) =>
                      setRows((prev) =>
                        prev.map((r, i) => (i === idx ? { ...r, amount: e.target.value } : r)),
                      )
                    }
                  />
                </div>
                {(method?.requiresReference || isBnpl) && !isCredit && (
                  <div>
                    <Label>{isBnpl ? "رقم طلب المنصة" : "المرجع"}</Label>
                    <Input
                      value={row.ref}
                      onChange={(e) =>
                        setRows((prev) =>
                          prev.map((r, i) => (i === idx ? { ...r, ref: e.target.value } : r)),
                        )
                      }
                    />
                  </div>
                )}
                {isCredit && (
                  <p className="text-xs text-amber-600 dark:text-amber-500">
                    يُسجَّل على ذمة العميل — بدون قيد تحصيل فوري
                  </p>
                )}
                {isBnpl && (
                  <p className="text-xs text-violet-600 dark:text-violet-400">
                    يُسجَّل كذمة على المنصة — تُسوّى عند تحويل تابي/تمارا للبنك
                  </p>
                )}
              </div>
            );
          })}

          <div className="flex flex-wrap gap-2">
            <Button
              type="button"
              variant="outline"
              size="sm"
              onClick={() =>
                setRows((prev) => [
                  ...prev,
                  {
                    methodId: methods.find(isImmediateMethod)?.id ?? methods[0]?.id ?? 1,
                    amount: remaining > 0 ? remaining.toFixed(2) : "",
                    ref: "",
                  },
                ])
              }
            >
              + طريقة دفع
            </Button>
            {creditMethod && creditNeeded > 0.01 && (
              <Button
                type="button"
                variant="secondary"
                size="sm"
                disabled={!customerId}
                onClick={fillCreditRemainder}
              >
                الباقي على الآجل ({formatCurrency(creditNeeded)})
              </Button>
            )}
          </div>
        </div>

        <div className="text-sm space-y-1">
          <div className="flex justify-between">
            <span>مدفوع (نقدي/بنك)</span>
            <span className="font-medium tabular-nums">{formatCurrency(immediatePaid)}</span>
          </div>
          {bnplPaid > 0.01 && (
            <div className="flex justify-between text-violet-700 dark:text-violet-400">
              <span>تابي / تمارا</span>
              <span className="font-medium tabular-nums">{formatCurrency(bnplPaid)}</span>
            </div>
          )}
          {onAccountPaid > 0.01 && (
            <div className="flex justify-between text-amber-700 dark:text-amber-400">
              <span>على الآجل</span>
              <span className="font-medium tabular-nums">{formatCurrency(onAccountPaid)}</span>
            </div>
          )}
          {change > 0.01 && (
            <div className="flex justify-between text-emerald-600">
              <span>الباقي للعميل</span>
              <span className="tabular-nums">{formatCurrency(change)}</span>
            </div>
          )}
          {remaining > 0.01 && (
            <div className="flex justify-between text-destructive">
              <span>متبقٍ</span>
              <span className="tabular-nums">{formatCurrency(remaining)}</span>
            </div>
          )}
          {!customerId && creditNeeded > 0.01 && onAccountPaid <= 0.01 && (
            <p className="text-xs text-destructive pt-1">اختر عميلاً لاستخدام البيع على الآجل</p>
          )}
          {customerId && creditNeeded > 0.01 && onAccountPaid > 0.01 && !creditOk && (
            <p className="text-xs text-destructive pt-1">المبلغ على الآجل يتجاوز الحد المتاح</p>
          )}
        </div>

        <DialogFooter className="gap-2 sm:gap-0">
          <Button variant="outline" onClick={() => onOpenChange(false)}>
            إلغاء (Esc)
          </Button>
          <Button onClick={submit} disabled={loading || !canSubmit}>
            إتمام (Enter)
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
