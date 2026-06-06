"use client";

import { useEffect, useMemo, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogFooter } from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { LoadingState } from "@/components/shared";
import { posApi } from "@/lib/api/pos";
import { formatCurrency } from "@/lib/utils";
import { queryKeys } from "@/lib/query/keys";
import { filterPurchaseCashMethods } from "@/lib/purchases/purchase-payment";
import type { PurchaseInvoiceListItem } from "@/lib/api/purchases";

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  supplierId: number;
  supplierName: string;
  invoices: PurchaseInvoiceListItem[];
  onConfirm: (body: {
    supplierId: number;
    paymentMethodId: number;
    amount: number;
    referenceNumber?: string;
    allocations: { invoiceId: number; amount: number }[];
  }) => void;
  loading?: boolean;
};

export function BulkPurchasePaymentDialog({
  open,
  onOpenChange,
  supplierId,
  supplierName,
  invoices,
  onConfirm,
  loading,
}: Props) {
  const payable = useMemo(
    () => invoices.filter((i) => i.balanceDue > 0.01 && i.status !== 5 && i.status !== 1 && i.status !== 6),
    [invoices],
  );

  const [selected, setSelected] = useState<Record<number, boolean>>({});
  const [methodId, setMethodId] = useState(1);
  const [ref, setRef] = useState("");

  const { data: methods, isLoading: methodsLoading } = useQuery({
    queryKey: queryKeys.pos.paymentMethods,
    queryFn: () => posApi.paymentMethods(),
    enabled: open,
  });

  const cashMethods = useMemo(() => filterPurchaseCashMethods(methods ?? []), [methods]);

  useEffect(() => {
    if (open) {
      const init: Record<number, boolean> = {};
      payable.forEach((i) => {
        init[i.id] = true;
      });
      setSelected(init);
      setRef("");
    }
  }, [open, payable]);

  useEffect(() => {
    if (cashMethods.length && !cashMethods.some((m) => m.id === methodId)) {
      setMethodId(cashMethods[0]!.id);
    }
  }, [cashMethods, methodId]);

  const allocations = payable
    .filter((i) => selected[i.id])
    .map((i) => ({ invoiceId: i.id, amount: i.balanceDue }));

  const total = allocations.reduce((s, a) => s + a.amount, 0);
  const selectedMethod = cashMethods.find((m) => m.id === methodId);
  const needsRef = selectedMethod?.requiresReference ?? false;

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent dir="rtl" className="max-w-lg">
        <DialogHeader>
          <DialogTitle>دفع جماعي — {supplierName}</DialogTitle>
        </DialogHeader>

        {methodsLoading ? (
          <LoadingState label="جارٍ تحميل طرق الدفع..." className="py-6" />
        ) : payable.length === 0 ? (
          <p className="text-sm text-muted-foreground py-4">لا توجد فواتير قابلة للدفع</p>
        ) : (
          <>
            <div className="max-h-48 overflow-y-auto border rounded-md divide-y text-sm">
              {payable.map((inv) => (
                <label key={inv.id} className="flex items-center gap-3 p-2 hover:bg-muted/30 cursor-pointer">
                  <input
                    type="checkbox"
                    checked={!!selected[inv.id]}
                    onChange={(e) => setSelected((prev) => ({ ...prev, [inv.id]: e.target.checked }))}
                  />
                  <span className="flex-1">{inv.invoiceNumber}</span>
                  <span className="tabular-nums font-medium">{formatCurrency(inv.balanceDue)}</span>
                </label>
              ))}
            </div>

            <p className="text-sm font-medium">الإجمالي: {formatCurrency(total)}</p>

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
              <Label>{needsRef ? "المرجع (مطلوب)" : "المرجع"}</Label>
              <Input value={ref} onChange={(e) => setRef(e.target.value)} />
            </div>
          </>
        )}

        <DialogFooter>
          <Button variant="outline" onClick={() => onOpenChange(false)}>
            إلغاء
          </Button>
          <Button
            onClick={() =>
              onConfirm({
                supplierId,
                paymentMethodId: methodId,
                amount: total,
                referenceNumber: ref.trim() || undefined,
                allocations,
              })
            }
            disabled={loading || methodsLoading || allocations.length === 0 || total <= 0}
          >
            {loading ? "جارٍ الحفظ..." : `دفع ${formatCurrency(total)}`}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
