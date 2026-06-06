"use client";

import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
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
import { Textarea } from "@/components/ui/textarea";
import { purchasesApi, type PurchaseInvoiceDetail } from "@/lib/api/purchases";
import { toast } from "sonner";

type Props = {
  invoice: PurchaseInvoiceDetail;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onSuccess: () => void;
};

export function PurchaseReturnDialog({ invoice, open, onOpenChange, onSuccess }: Props) {
  const [reason, setReason] = useState("");
  const [qtys, setQtys] = useState<Record<number, string>>({});

  const mutation = useMutation({
    mutationFn: () => {
      const lines = invoice.lines
        .filter((l) => (l.returnableQuantity ?? l.quantity) > 0)
        .map((l) => ({
          originalLineId: l.id,
          quantity: parseFloat(qtys[l.id] ?? "0"),
        }))
        .filter((l) => l.quantity > 0);
      return purchasesApi.createReturn({
        invoiceId: invoice.id,
        reason: reason.trim() || undefined,
        lines,
      });
    },
    onSuccess: (r) => {
      toast.success(`تم إنشاء المرتجع ${r.returnNumber}`);
      onOpenChange(false);
      onSuccess();
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const returnableLines = invoice.lines.filter((l) => (l.returnableQuantity ?? 0) > 0);

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-lg" dir="rtl">
        <DialogHeader>
          <DialogTitle>مرتجع مشتريات — {invoice.invoiceNumber}</DialogTitle>
        </DialogHeader>
        <div className="space-y-3 max-h-[50vh] overflow-y-auto">
          {returnableLines.length === 0 ? (
            <p className="text-sm text-muted-foreground">لا توجد بنود قابلة للإرجاع</p>
          ) : (
            returnableLines.map((l) => (
              <div key={l.id} className="flex items-center gap-2 text-sm border rounded-md p-2">
                <div className="flex-1 min-w-0">
                  <div className="font-medium truncate">{l.productName}</div>
                  <div className="text-xs text-muted-foreground">
                    قابل للإرجاع: {l.returnableQuantity}
                  </div>
                </div>
                <Input
                  type="number"
                  min={0}
                  max={l.returnableQuantity}
                  step="0.01"
                  className="w-24 h-8"
                  placeholder="0"
                  value={qtys[l.id] ?? ""}
                  onChange={(e) => setQtys((prev) => ({ ...prev, [l.id]: e.target.value }))}
                />
              </div>
            ))
          )}
        </div>
        <div>
          <Label>سبب المرتجع</Label>
          <Textarea value={reason} onChange={(e) => setReason(e.target.value)} rows={2} />
        </div>
        <DialogFooter>
          <Button variant="outline" onClick={() => onOpenChange(false)}>
            إلغاء
          </Button>
          <Button
            onClick={() => mutation.mutate()}
            disabled={mutation.isPending || returnableLines.length === 0}
          >
            {mutation.isPending ? "جارٍ الحفظ..." : "تسجيل المرتجع"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
