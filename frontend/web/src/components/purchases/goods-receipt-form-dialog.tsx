"use client";

import { useEffect, useState } from "react";
import { useMutation, useQuery } from "@tanstack/react-query";
import { Loader2 } from "lucide-react";
import {
  AppDialog,
  FormField,
  FormSection,
  FormActions,
  toast,
} from "@/components/shared";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { purchasesApi } from "@/lib/api/purchases";
import { queryKeys } from "@/lib/query/keys";

type Props = {
  orderId: number | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onSuccess: () => void;
};

export function GoodsReceiptFormDialog({ orderId, open, onOpenChange, onSuccess }: Props) {
  const [qtys, setQtys] = useState<Record<number, string>>({});
  const [notes, setNotes] = useState("");

  const { data: order, isLoading } = useQuery({
    queryKey: queryKeys.purchases.orderDetail(orderId ?? 0),
    queryFn: () => purchasesApi.orders.get(orderId!),
    enabled: open && orderId != null,
  });

  useEffect(() => {
    if (order) {
      const init: Record<number, string> = {};
      order.lines.forEach((l) => {
        if (l.remainingQuantity > 0) init[l.id] = String(l.remainingQuantity);
      });
      setQtys(init);
    }
  }, [order]);

  const create = useMutation({
    mutationFn: () => {
      const lines = (order?.lines ?? [])
        .map((l) => ({ poLineId: l.id, quantity: parseFloat(qtys[l.id] ?? "0") }))
        .filter((l) => l.quantity > 0);
      return purchasesApi.receipts.create({
        purchaseOrderId: orderId!,
        notes: notes || undefined,
        lines,
      });
    },
    onSuccess: async (grn) => {
      await purchasesApi.receipts.post(grn.id);
      toast.success(`تم استلام ${grn.grnNumber} وتحديث المخزون`);
      onOpenChange(false);
      onSuccess();
    },
    onError: (e: Error) => toast.error(e.message),
  });

  return (
    <AppDialog open={open} onOpenChange={onOpenChange} title={`استلام — ${order?.orderNumber ?? "..."}`} size="lg">
      {isLoading && <p className="text-sm text-muted-foreground py-4">جارٍ التحميل...</p>}
      {order && (
        <>
          <FormSection>
            <p className="text-sm text-muted-foreground">{order.supplierName}</p>
            <FormField label="ملاحظات" htmlFor="grnNotes">
              <Input id="grnNotes" value={notes} onChange={(e) => setNotes(e.target.value)} />
            </FormField>
          </FormSection>
          <FormSection title="الكميات المستلمة">
            {order.lines
              .filter((l) => l.remainingQuantity > 0)
              .map((l) => (
                <div key={l.id} className="flex items-center gap-2 text-sm border rounded-md p-2">
                  <div className="flex-1">
                    <div className="font-medium">{l.productName}</div>
                    <div className="text-xs text-muted-foreground">
                      متبقي: {l.remainingQuantity} · تكلفة {l.unitCost}
                    </div>
                  </div>
                  <Input
                    type="number"
                    min={0}
                    max={l.remainingQuantity}
                    step="0.01"
                    className="w-24 h-8"
                    value={qtys[l.id] ?? ""}
                    onChange={(e) => setQtys((p) => ({ ...p, [l.id]: e.target.value }))}
                  />
                </div>
              ))}
          </FormSection>
          <FormActions>
            <Button variant="outline" onClick={() => onOpenChange(false)}>إلغاء</Button>
            <Button disabled={create.isPending} onClick={() => create.mutate()}>
              {create.isPending && <Loader2 className="h-4 w-4 animate-spin ml-1" />}
              ترحيل الاستلام
            </Button>
          </FormActions>
        </>
      )}
    </AppDialog>
  );
}
