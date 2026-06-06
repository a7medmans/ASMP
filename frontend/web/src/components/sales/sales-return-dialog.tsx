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
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { salesApi, type SalesInvoiceDetail } from "@/lib/api/sales";
import { buildReturnReason, salesReturnReasonCodes } from "@/lib/sales/return-reasons";
import { toast } from "sonner";

type Props = {
  invoice: SalesInvoiceDetail;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onSuccess: () => void;
};

export function SalesReturnDialog({ invoice, open, onOpenChange, onSuccess }: Props) {
  const [reasonCode, setReasonCode] = useState("");
  const [customReason, setCustomReason] = useState("");
  const [qtys, setQtys] = useState<Record<number, string>>({});

  const mutation = useMutation({
    mutationFn: () => {
      const lines = invoice.lines
        .filter((l) => l.returnableQuantity > 0)
        .map((l) => ({
          originalLineId: l.id,
          quantity: parseFloat(qtys[l.id] ?? "0"),
        }))
        .filter((l) => l.quantity > 0);
      const reason = reasonCode ? buildReturnReason(reasonCode, customReason) : undefined;
      return salesApi.createReturn({ invoiceId: invoice.id, reason, lines });
    },
    onSuccess: (r) => {
      toast.success(`تم إنشاء المرتجع ${r.returnNumber}`);
      onOpenChange(false);
      onSuccess();
    },
    onError: (e: Error) => toast.error(e.message),
  });

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-lg" dir="rtl">
        <DialogHeader>
          <DialogTitle>مرتجع — {invoice.invoiceNumber}</DialogTitle>
        </DialogHeader>
        <div className="space-y-3 max-h-[50vh] overflow-y-auto">
          {invoice.lines
            .filter((l) => l.returnableQuantity > 0)
            .map((l) => (
              <div key={l.id} className="flex items-center gap-2 text-sm border rounded-md p-2">
                <div className="flex-1 min-w-0">
                  <div className="font-medium truncate">{l.description}</div>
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
                  placeholder="كمية"
                  value={qtys[l.id] ?? ""}
                  onChange={(e) => setQtys((s) => ({ ...s, [l.id]: e.target.value }))}
                />
              </div>
            ))}
          <div className="space-y-2">
            <Label>سبب الإرجاع</Label>
            <Select value={reasonCode} onValueChange={setReasonCode}>
              <SelectTrigger>
                <SelectValue placeholder="اختر السبب (اختياري)" />
              </SelectTrigger>
              <SelectContent>
                {salesReturnReasonCodes.map((r) => (
                  <SelectItem key={r.code} value={r.code}>
                    {r.label}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
            {reasonCode === "OTHER" && (
              <Input
                value={customReason}
                onChange={(e) => setCustomReason(e.target.value)}
                placeholder="تفاصيل السبب"
              />
            )}
          </div>
        </div>
        <DialogFooter>
          <Button variant="outline" onClick={() => onOpenChange(false)}>
            إلغاء
          </Button>
          <Button onClick={() => mutation.mutate()} disabled={mutation.isPending}>
            تأكيد المرتجع
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
