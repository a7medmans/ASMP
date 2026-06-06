"use client";

import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { Sheet, SheetContent, SheetHeader, SheetTitle } from "@/components/ui/sheet";
import { Button } from "@/components/ui/button";
import { posApi } from "@/lib/api/pos";
import { customersApi } from "@/lib/api/customers";
import { vehiclesApi } from "@/lib/api/vehicles";
import { usePosCartStore, type CartLine } from "@/stores/pos-cart-store";
import { formatCurrency, formatDate } from "@/lib/utils";
import { queryKeys } from "@/lib/query/keys";
import { toast } from "sonner";

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function HoldsSheet({ open, onOpenChange }: Props) {
  const qc = useQueryClient();
  const loadCart = usePosCartStore((s) => s.loadCart);

  const { data: holds = [], isLoading } = useQuery({
    queryKey: queryKeys.pos.holds,
    queryFn: () => posApi.holds(),
    enabled: open,
  });

  const resume = useMutation({
    mutationFn: async (id: number) => {
      const hold = await posApi.getHold(id);
      let customerName: string | undefined;
      let customerPhone: string | undefined;
      let vehiclePlate: string | undefined;
      let vehicleLabel: string | undefined;

      if (hold.customerId) {
        try {
          const c = await customersApi.get(hold.customerId);
          customerName = c.displayName;
          customerPhone = c.phone ?? undefined;
        } catch {
          /* optional */
        }
      }
      if (hold.vehicleId) {
        try {
          const v = await vehiclesApi.get(hold.vehicleId);
          vehiclePlate = v.plateNumber;
          const parts = [v.makeName, v.modelName, v.modelYear ? String(v.modelYear) : null].filter(
            Boolean,
          );
          vehicleLabel = parts.join(" · ") || undefined;
        } catch {
          /* optional */
        }
      }

      return { hold, customerName, customerPhone, vehiclePlate, vehicleLabel };
    },
    onSuccess: ({ hold, customerName, customerPhone, vehiclePlate, vehicleLabel }) => {
      const lines: CartLine[] = hold.lines.map((l, i) => ({
        key: `hold-${hold.id}-${i}`,
        productId: l.productId ?? undefined,
        description: l.description,
        quantity: l.quantity,
        unitPrice: l.unitPrice,
        discountAmount: l.discountAmount,
        taxRate: l.taxRate,
      }));
      loadCart({
        lines,
        customerId: hold.customerId ?? undefined,
        customerName,
        customerPhone,
        vehicleId: hold.vehicleId ?? undefined,
        vehiclePlate,
        vehicleLabel,
        headerDiscount: hold.headerDiscount,
        notes: hold.notes ?? "",
        holdId: hold.id,
      });
      onOpenChange(false);
      toast.success("تم تحميل الفاتورة المعلّقة");
    },
  });

  const remove = useMutation({
    mutationFn: (id: number) => posApi.deleteHold(id),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: queryKeys.pos.holds });
      toast.success("تم الحذف");
    },
  });

  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetContent side="left" className="w-full sm:max-w-md" dir="rtl">
        <SheetHeader>
          <SheetTitle>فواتير معلّقة</SheetTitle>
        </SheetHeader>
        <div className="mt-4 space-y-2">
          {isLoading && <p className="text-sm text-muted-foreground">جاري التحميل...</p>}
          {!isLoading && holds.length === 0 && (
            <p className="text-sm text-muted-foreground">لا توجد فواتير معلّقة</p>
          )}
          {holds.map((h) => (
            <div key={h.id} className="border rounded-lg p-3 flex flex-col gap-2">
              <div className="flex justify-between text-sm">
                <span className="font-medium">{h.label ?? h.invoiceNumber}</span>
                <span>{formatCurrency(h.grandTotal)}</span>
              </div>
              <div className="text-xs text-muted-foreground">
                {h.customerName && <span>{h.customerName} · </span>}
                {h.lineCount} أصناف · {formatDate(h.createdAt)}
              </div>
              <div className="flex gap-2">
                <Button size="sm" className="flex-1" onClick={() => resume.mutate(h.id)}>
                  استئناف
                </Button>
                <Button
                  size="sm"
                  variant="outline"
                  onClick={() => remove.mutate(h.id)}
                >
                  حذف
                </Button>
              </div>
            </div>
          ))}
        </div>
      </SheetContent>
    </Sheet>
  );
}
