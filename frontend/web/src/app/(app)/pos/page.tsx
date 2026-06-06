"use client";

import { useRef, useState, useCallback } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import Link from "next/link";
import {
  CreditCard,
  PauseCircle,
  RotateCcw,
  ShoppingCart,
  ArrowRight,
} from "lucide-react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { ProductSearch } from "@/components/pos/product-search";
import { CartPanel } from "@/components/pos/cart-panel";
import { PosCustomerVehiclePanel } from "@/components/pos/pos-customer-vehicle-panel";
import { PosSaleContextBadge } from "@/components/pos/pos-sale-context-badge";
import { PaymentDialog } from "@/components/pos/payment-dialog";
import {
  PosSaleModeDialog,
  type PosSaleMode,
} from "@/components/pos/pos-sale-mode-dialog";
import { HoldsSheet } from "@/components/pos/holds-sheet";
import { ReceiptPrint, printReceipt } from "@/components/pos/receipt-print";
import { usePosCartStore, useCartTotals } from "@/stores/pos-cart-store";
import { useHotkeys } from "@/hooks/use-hotkeys";
import { posApi, type PosReceipt } from "@/lib/api/pos";
import { formatCurrency } from "@/lib/utils";
import { customerWorkTimelineKeys } from "@/components/customers/customer-work-timeline";
import { vehicleWorkTimelineKeys } from "@/components/vehicles/vehicle-work-timeline";

export default function PosPage() {
  const queryClient = useQueryClient();
  const searchRef = useRef<HTMLInputElement>(null);
  const checkoutInFlight = useRef(false);
  const [payOpen, setPayOpen] = useState(false);
  const [saleModeOpen, setSaleModeOpen] = useState(false);
  const [saleMode, setSaleMode] = useState<PosSaleMode>(1);
  const [holdsOpen, setHoldsOpen] = useState(false);
  const [receipt, setReceipt] = useState<PosReceipt | null>(null);

  const lines = usePosCartStore((s) => s.lines);
  const headerDiscount = usePosCartStore((s) => s.headerDiscount);
  const customerId = usePosCartStore((s) => s.customerId);
  const vehicleId = usePosCartStore((s) => s.vehicleId);
  const vehiclePlate = usePosCartStore((s) => s.vehiclePlate);
  const notes = usePosCartStore((s) => s.notes);
  const holdId = usePosCartStore((s) => s.holdId);
  const setHeaderDiscount = usePosCartStore((s) => s.setHeaderDiscount);
  const setNotes = usePosCartStore((s) => s.setNotes);
  const clear = usePosCartStore((s) => s.clear);

  const totals = useCartTotals();

  const checkout = useMutation({
    mutationFn: (req: Parameters<typeof posApi.checkout>[0]) => posApi.checkout(req),
    onSuccess: async (result, variables) => {
      try {
        const r = await posApi.receipt(result.invoiceId);
        setReceipt(r);
        setTimeout(() => printReceipt(), 300);
      } catch {
        /* print optional */
      }

      if (variables.customerId != null) {
        queryClient.invalidateQueries({
          queryKey: customerWorkTimelineKeys.all(variables.customerId),
        });
      }
      if (variables.vehicleId != null) {
        queryClient.invalidateQueries({
          queryKey: vehicleWorkTimelineKeys.all(variables.vehicleId),
        });
      }

      clear();
      setPayOpen(false);
      setSaleMode(1);
      const balanceMsg =
        result.balanceDue > 0.01
          ? ` — متبقٍ ${formatCurrency(result.balanceDue)} على العميل`
          : "";
      const workshopMsg =
        variables.saleMode === 2 && result.serviceOrderId
          ? " — أمر خدمة + فاتورة"
          : "";
      toast.success(`تم البيع — ${result.invoiceNumber}${workshopMsg}${balanceMsg}`);
      searchRef.current?.focus();
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const saveHold = useMutation({
    mutationFn: () =>
      posApi.saveHold({
        customerId: customerId ?? null,
        vehicleId: vehicleId ?? null,
        headerDiscount,
        notes: notes || null,
        lines: lines.map((l) => ({
          productId: l.productId ?? null,
          description: l.description,
          quantity: l.quantity,
          unitPrice: l.unitPrice,
          discountAmount: l.discountAmount,
          taxRate: l.taxRate,
        })),
        holdId: holdId ?? null,
      }),
    onSuccess: () => {
      clear();
      toast.success("تم حفظ الفاتورة المعلّقة");
      searchRef.current?.focus();
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const openPayment = useCallback(() => {
    if (lines.length === 0) {
      toast.error("السلة فارغة");
      return;
    }
    if (customerId && vehicleId && !holdId) {
      setSaleModeOpen(true);
      return;
    }
    setSaleMode(1);
    setPayOpen(true);
  }, [lines.length, customerId, vehicleId, holdId]);

  const onSaleModeSelect = (mode: PosSaleMode) => {
    setSaleMode(mode);
    setSaleModeOpen(false);
    setPayOpen(true);
  };

  useHotkeys({
    F2: () => searchRef.current?.focus(),
    F3: () =>
      document.querySelector<HTMLInputElement>('input[aria-label="بحث سريع عن عميل"]')?.focus(),
    F8: openPayment,
    F9: () => {
      if (lines.length > 0) saveHold.mutate();
    },
    F12: openPayment,
  });

  const onPayConfirm = (payments: Parameters<typeof posApi.checkout>[0]["payments"]) => {
    if (checkoutInFlight.current || checkout.isPending) return;
    checkoutInFlight.current = true;
    setPayOpen(false);
    checkout.mutate(
      {
        customerId: customerId ?? null,
        vehicleId: vehicleId ?? null,
        headerDiscount,
        notes: notes || null,
        holdId: holdId ?? null,
        lines: lines.map((l) => ({
          productId: l.productId ?? null,
          description: l.description,
          quantity: l.quantity,
          unitPrice: l.unitPrice,
          discountAmount: l.discountAmount,
          taxRate: l.taxRate,
        })),
        payments,
        saleMode: customerId && vehicleId && !holdId ? saleMode : 1,
      },
      {
        onSettled: () => {
          checkoutInFlight.current = false;
        },
      },
    );
  };

  return (
    <div className="min-h-screen h-screen flex flex-col bg-background">
      <header className="flex items-center gap-3 px-4 py-2 border-b bg-card shrink-0">
        <Link href="/dashboard" className="text-muted-foreground hover:text-foreground">
          <ArrowRight className="h-5 w-5" />
        </Link>
        <ShoppingCart className="h-5 w-5 text-primary" />
        <h1 className="font-semibold text-lg">نقطة البيع</h1>
        <span className="text-xs text-muted-foreground hidden sm:inline">
          F2 بحث · F3 عميل · F8 دفع · F9 تعليق · F12 إتمام
        </span>
        <div className="mr-auto flex gap-2">
          <Button variant="outline" size="sm" onClick={() => setHoldsOpen(true)}>
            <PauseCircle className="h-4 w-4 ml-1" />
            معلّق
          </Button>
          <Button variant="outline" size="sm" onClick={() => clear()}>
            <RotateCcw className="h-4 w-4 ml-1" />
            جديد
          </Button>
        </div>
      </header>

      <div className="flex-1 grid grid-cols-1 lg:grid-cols-12 gap-0 min-h-0">
        <aside className="lg:col-span-4 border-b lg:border-b-0 lg:border-l p-4 flex flex-col gap-4 overflow-y-auto">
          <PosCustomerVehiclePanel />
          <ProductSearch inputRef={searchRef} />
        </aside>

        <section className="lg:col-span-5 flex flex-col min-h-0 border-b lg:border-b-0 lg:border-l">
          <div className="px-3 pt-3 shrink-0">
            <PosSaleContextBadge />
          </div>
          <CartPanel />
        </section>

        <aside className="lg:col-span-3 p-4 flex flex-col gap-4 bg-muted/20">
          <PosSaleContextBadge />
          <div className="space-y-2 text-sm">
            <div className="flex justify-between">
              <span className="text-muted-foreground">المجموع</span>
              <span>{formatCurrency(totals.subtotal)}</span>
            </div>
            <div className="flex justify-between">
              <span className="text-muted-foreground">ضريبة (15%)</span>
              <span>{formatCurrency(totals.taxAmount)}</span>
            </div>
            <div>
              <Label className="text-xs">خصم إضافي</Label>
              <Input
                type="number"
                min={0}
                step="0.01"
                value={headerDiscount || ""}
                onChange={(e) => setHeaderDiscount(parseFloat(e.target.value) || 0)}
                className="h-9 mt-1"
              />
            </div>
            <div className="flex justify-between text-lg font-bold pt-2 border-t">
              <span>الإجمالي</span>
              <span className="text-primary tabular-nums">{formatCurrency(totals.grandTotal)}</span>
            </div>
          </div>

          <div>
            <Label className="text-xs">ملاحظات</Label>
            <Input
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              className="h-9 mt-1"
              placeholder="اختياري"
            />
          </div>

          <div className="mt-auto flex flex-col gap-2">
            <Button
              size="lg"
              className="h-12 text-base"
              onClick={openPayment}
              disabled={lines.length === 0}
            >
              <CreditCard className="h-5 w-5 ml-2" />
              دفع (F8)
            </Button>
            <Button
              variant="secondary"
              onClick={() => saveHold.mutate()}
              disabled={lines.length === 0 || saveHold.isPending}
            >
              <PauseCircle className="h-4 w-4 ml-1" />
              تعليق (F9)
            </Button>
          </div>
        </aside>
      </div>

      <PosSaleModeDialog
        open={saleModeOpen}
        onOpenChange={setSaleModeOpen}
        vehiclePlate={vehiclePlate}
        onSelect={onSaleModeSelect}
      />
      <PaymentDialog
        open={payOpen}
        onOpenChange={setPayOpen}
        grandTotal={totals.grandTotal}
        customerId={customerId}
        vehicleId={vehicleId}
        saleMode={customerId && vehicleId ? saleMode : undefined}
        onConfirm={onPayConfirm}
        loading={checkout.isPending}
      />
      <HoldsSheet open={holdsOpen} onOpenChange={setHoldsOpen} />
      {receipt && <ReceiptPrint receipt={receipt} />}
    </div>
  );
}
