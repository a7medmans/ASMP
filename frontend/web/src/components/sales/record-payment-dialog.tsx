"use client";

import { useEffect, useState } from "react";
import { useMutation, useQuery } from "@tanstack/react-query";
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
import { posApi } from "@/lib/api/pos";
import { salesApi } from "@/lib/api/sales";
import { formatCurrency } from "@/lib/utils";
import { queryKeys } from "@/lib/query/keys";
import { toast } from "sonner";

type Props = {
  invoiceId: number;
  balanceDue: number;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onSuccess: () => void;
};

export function RecordPaymentDialog({ invoiceId, balanceDue, open, onOpenChange, onSuccess }: Props) {
  const { data: methods = [] } = useQuery({
    queryKey: queryKeys.pos.paymentMethods,
    queryFn: () => posApi.paymentMethods(),
    enabled: open,
  });

  const [methodId, setMethodId] = useState(1);
  const [amount, setAmount] = useState("");
  const [ref, setRef] = useState("");

  useEffect(() => {
    if (open) setAmount(balanceDue.toFixed(2));
  }, [open, balanceDue]);

  const mutation = useMutation({
    mutationFn: () =>
      salesApi.recordPayment(invoiceId, {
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

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent dir="rtl">
        <DialogHeader>
          <DialogTitle>تسجيل دفع — متبقي {formatCurrency(balanceDue)}</DialogTitle>
        </DialogHeader>
        <div className="space-y-3">
          <div className="flex flex-wrap gap-2">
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
          <div>
            <Label>المبلغ</Label>
            <Input type="number" value={amount} onChange={(e) => setAmount(e.target.value)} />
          </div>
          {method?.requiresReference && (
            <div>
              <Label>المرجع</Label>
              <Input value={ref} onChange={(e) => setRef(e.target.value)} />
            </div>
          )}
        </div>
        <DialogFooter>
          <Button variant="outline" onClick={() => onOpenChange(false)}>
            إلغاء
          </Button>
          <Button onClick={() => mutation.mutate()} disabled={mutation.isPending}>
            حفظ
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
