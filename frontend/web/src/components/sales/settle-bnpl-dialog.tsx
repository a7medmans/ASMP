"use client";

import { useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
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
import { salesApi, type BnplSettlementListItem } from "@/lib/api/sales";
import { queryKeys } from "@/lib/query/keys";
import { toast } from "sonner";

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  settlement: BnplSettlementListItem | null;
};

export function SettleBnplDialog({ open, onOpenChange, settlement }: Props) {
  const qc = useQueryClient();
  const [bankRef, setBankRef] = useState("");
  const [settledDate, setSettledDate] = useState(() => new Date().toISOString().slice(0, 10));

  const mutation = useMutation({
    mutationFn: () =>
      salesApi.settleBnpl(settlement!.id, {
        settledDate,
        bankReference: bankRef.trim() || undefined,
      }),
    onSuccess: () => {
      toast.success("تم تسجيل التسوية بنجاح");
      qc.invalidateQueries({ queryKey: queryKeys.sales.bnplSettlements({}) });
      onOpenChange(false);
      setBankRef("");
    },
    onError: (e: Error) => toast.error(e.message),
  });

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent dir="rtl" className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>تسوية {settlement?.methodNameAr ?? settlement?.methodName}</DialogTitle>
        </DialogHeader>
        {settlement && (
          <div className="space-y-3 text-sm">
            <p className="text-muted-foreground">
              رقم التسوية: {settlement.settlementNumber} — مرجع المنصة: {settlement.platformReference}
            </p>
            <div>
              <Label>تاريخ التحويل للبنك</Label>
              <Input type="date" value={settledDate} onChange={(e) => setSettledDate(e.target.value)} />
            </div>
            <div>
              <Label>مرجع التحويل البنكي (اختياري)</Label>
              <Input value={bankRef} onChange={(e) => setBankRef(e.target.value)} placeholder="TRF-..." />
            </div>
          </div>
        )}
        <DialogFooter>
          <Button variant="outline" onClick={() => onOpenChange(false)}>
            إلغاء
          </Button>
          <Button onClick={() => mutation.mutate()} disabled={!settlement || mutation.isPending}>
            تأكيد التسوية
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
