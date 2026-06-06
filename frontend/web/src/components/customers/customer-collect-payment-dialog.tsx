"use client";

import { useEffect, useState } from "react";
import { useMutation, useQuery } from "@tanstack/react-query";
import {
  Dialog,
  DialogContent,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { posApi } from "@/lib/api/pos";
import { salesApi } from "@/lib/api/sales";
import { queryKeys } from "@/lib/query/keys";
import { formatCurrency } from "@/lib/utils";
import { toast } from "sonner";
import { LoadingState } from "@/components/shared";

type Props = {
  customerId: number;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onSuccess: () => void;
};

export function CustomerCollectPaymentDialog({
  customerId,
  open,
  onOpenChange,
  onSuccess,
}: Props) {
  const { data: openInvoices, isLoading } = useQuery({
    queryKey: queryKeys.sales.invoices({
      customerId,
      outstandingOnly: true,
      scope: "collect",
    }),
    queryFn: () =>
      salesApi.listInvoices({
        customerId,
        outstandingOnly: true,
        pageSize: 30,
      }),
    enabled: open,
  });

  const { data: methods = [] } = useQuery({
    queryKey: queryKeys.pos.paymentMethods,
    queryFn: () => posApi.paymentMethods(),
    enabled: open,
  });

  const invoices = openInvoices?.items ?? [];
  const [invoiceId, setInvoiceId] = useState<number | null>(null);
  const [methodId, setMethodId] = useState(1);
  const [amount, setAmount] = useState("");
  const [ref, setRef] = useState("");

  const selected = invoices.find((i) => i.id === invoiceId);

  useEffect(() => {
    if (!open) return;
    if (invoices.length === 0) {
      setInvoiceId(null);
      return;
    }
    const pick = invoices[0];
    setInvoiceId(pick.id);
    setAmount(pick.balanceDue.toFixed(2));
  }, [open, invoices]);

  useEffect(() => {
    if (selected) setAmount(selected.balanceDue.toFixed(2));
  }, [selected?.id, selected?.balanceDue]);

  const mutation = useMutation({
    mutationFn: () =>
      salesApi.recordPayment(invoiceId!, {
        paymentMethodId: methodId,
        amount: parseFloat(amount),
        referenceNumber: ref || undefined,
      }),
    onSuccess: () => {
      toast.success("تم تسجيل الدفع");
      onOpenChange(false);
      onSuccess();
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const method = methods.find((m) => m.id === methodId);
  const canSubmit =
    invoiceId != null && parseFloat(amount) > 0 && (!method?.requiresReference || ref.trim());

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-md" dir="rtl">
        <DialogHeader>
          <DialogTitle>تسجيل دفعة — عميل</DialogTitle>
        </DialogHeader>

        {isLoading ? (
          <LoadingState label="جارٍ تحميل الفواتير..." />
        ) : invoices.length === 0 ? (
          <p className="text-sm text-muted-foreground py-4 text-center">
            لا توجد فواتير مفتوحة لهذا العميل
          </p>
        ) : (
          <div className="space-y-4">
            <div>
              <Label htmlFor="collect-invoice">الفاتورة</Label>
              <select
                id="collect-invoice"
                className="mt-1 flex h-10 w-full rounded-md border border-input bg-background px-3 py-2 text-sm"
                value={invoiceId ?? ""}
                onChange={(e) => setInvoiceId(Number(e.target.value))}
              >
                {invoices.map((inv) => (
                  <option key={inv.id} value={inv.id}>
                    {inv.invoiceNumber} — متبقي {formatCurrency(inv.balanceDue)}
                  </option>
                ))}
              </select>
            </div>

            <div>
              <Label>طريقة الدفع</Label>
              <div className="flex flex-wrap gap-2 mt-1">
                {methods.map((m) => (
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
            </div>

            <div>
              <Label htmlFor="collect-amount">المبلغ</Label>
              <Input
                id="collect-amount"
                type="number"
                min={0.01}
                step="0.01"
                value={amount}
                onChange={(e) => setAmount(e.target.value)}
                className="mt-1"
              />
            </div>

            {method?.requiresReference && (
              <div>
                <Label htmlFor="collect-ref">المرجع</Label>
                <Input
                  id="collect-ref"
                  value={ref}
                  onChange={(e) => setRef(e.target.value)}
                  className="mt-1"
                />
              </div>
            )}
          </div>
        )}

        <DialogFooter className="gap-2 sm:gap-0">
          <Button variant="outline" onClick={() => onOpenChange(false)}>
            إلغاء
          </Button>
          <Button
            onClick={() => mutation.mutate()}
            disabled={!canSubmit || mutation.isPending || invoices.length === 0}
          >
            {mutation.isPending ? "جارٍ الحفظ..." : "تسجيل الدفع"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
