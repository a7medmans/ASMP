"use client";

import { ShoppingBag, Wrench } from "lucide-react";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";

export type PosSaleMode = 1 | 2;

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  vehiclePlate?: string | null;
  onSelect: (mode: PosSaleMode) => void;
};

export function PosSaleModeDialog({ open, onOpenChange, vehiclePlate, onSelect }: Props) {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-md" dir="rtl">
        <DialogHeader>
          <DialogTitle>نوع البيع</DialogTitle>
          <DialogDescription>
            {vehiclePlate
              ? `المركبة ${vehiclePlate} — كيف تريد تسجيل هذا البيع؟`
              : "كيف تريد تسجيل هذا البيع؟"}
          </DialogDescription>
        </DialogHeader>

        <div className="grid gap-3 py-2">
          <button
            type="button"
            className={cn(
              "flex items-start gap-3 rounded-xl border p-4 text-start transition-colors",
              "hover:border-primary hover:bg-primary/5 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring",
            )}
            onClick={() => onSelect(1)}
          >
            <span className="flex size-10 shrink-0 items-center justify-center rounded-lg bg-violet-500/10 text-violet-700 dark:text-violet-400">
              <ShoppingBag className="size-5" />
            </span>
            <span className="space-y-1">
              <span className="block font-medium">بيع سريع</span>
              <span className="block text-sm text-muted-foreground leading-relaxed">
                فاتورة فقط — تظهر في سجل المركبة كمبيعات مصنّفة (زيت، كفرات، قطع…)
              </span>
            </span>
          </button>

          <button
            type="button"
            className={cn(
              "flex items-start gap-3 rounded-xl border p-4 text-start transition-colors",
              "hover:border-primary hover:bg-primary/5 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring",
            )}
            onClick={() => onSelect(2)}
          >
            <span className="flex size-10 shrink-0 items-center justify-center rounded-lg bg-sky-500/10 text-sky-700 dark:text-sky-400">
              <Wrench className="size-5" />
            </span>
            <span className="space-y-1">
              <span className="block font-medium">عمل مركز الخدمة</span>
              <span className="block text-sm text-muted-foreground leading-relaxed">
                يُنشأ تلقائياً زيارة وأمر صيانة إن لم يوجدا، ثم تُفوتر البنود وتُربط بالفاتورة
              </span>
            </span>
          </button>
        </div>

        <DialogFooter>
          <Button variant="outline" onClick={() => onOpenChange(false)}>
            إلغاء
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
