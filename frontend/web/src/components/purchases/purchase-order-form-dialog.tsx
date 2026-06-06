"use client";

import { useEffect, useState } from "react";
import { useMutation } from "@tanstack/react-query";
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
import { purchasesApi, type PurchaseLineInput } from "@/lib/api/purchases";
import { resolvePurchaseUnitCost } from "@/lib/purchases/resolve-unit-cost";
import { supplierDisplayName } from "@/lib/purchases/supplier-display-name";
import { todayIso } from "@/lib/sales/date-presets";
import { SupplierLookup } from "@/components/purchases/supplier-lookup";
import { QuickSupplierAdd } from "@/components/purchases/quick-supplier-add";
import { ProductLookup } from "@/components/purchases/product-lookup";
import { productDisplayName } from "@/lib/inventory/product-display";
import { QuickProductAdd } from "@/components/purchases/quick-product-add";
import { guessSupplierSearchFields } from "@/lib/purchases/guess-supplier-search-fields";
import { formatCurrency } from "@/lib/utils";

type LineRow = PurchaseLineInput & { productName?: string };

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onSuccess: () => void;
  initialSupplierId?: number;
  initialSupplierName?: string;
  initialLines?: LineRow[];
};

export function PurchaseOrderFormDialog({
  open,
  onOpenChange,
  onSuccess,
  initialSupplierId,
  initialSupplierName,
  initialLines,
}: Props) {
  const [supplierId, setSupplierId] = useState<number | null>(initialSupplierId ?? null);
  const [supplierName, setSupplierName] = useState(initialSupplierName ?? "");
  const [supplierSearch, setSupplierSearch] = useState("");
  const [orderDate, setOrderDate] = useState(todayIso());
  const [expectedDate, setExpectedDate] = useState("");
  const [notes, setNotes] = useState("");
  const [productQ, setProductQ] = useState("");
  const [lines, setLines] = useState<LineRow[]>(initialLines ?? []);
  const [quickAddOpen, setQuickAddOpen] = useState(false);
  const [quickAddSeed, setQuickAddSeed] = useState({ nameAr: "", phone: "" });
  const [quickProductAddOpen, setQuickProductAddOpen] = useState(false);
  const [quickProductAddSeed, setQuickProductAddSeed] = useState("");

  useEffect(() => {
    if (!open) return;
    if (initialSupplierId) {
      setSupplierId(initialSupplierId);
      setSupplierName(initialSupplierName ?? "");
      setLines(initialLines ?? []);
    }
    setQuickProductAddOpen(false);
    setQuickProductAddSeed("");
  }, [open, initialSupplierId, initialSupplierName, initialLines]);

  const save = useMutation({
    mutationFn: () =>
      purchasesApi.orders.saveDraft({
        supplierId: supplierId!,
        orderDate,
        expectedDeliveryDate: expectedDate || null,
        notes: notes || null,
        lines: lines.map((l) => ({
          productId: l.productId,
          quantity: l.quantity,
          unitCost: l.unitCost,
          taxRate: l.taxRate ?? 15,
        })),
      }),
    onSuccess: () => {
      toast.success("تم حفظ أمر الشراء");
      onOpenChange(false);
      onSuccess();
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const addProduct = async (p: { id: number; name: string; nameAr?: string | null; sku?: string | null; taxRate?: number }) => {
    if (lines.some((l) => l.productId === p.id)) return;
    const cost = await resolvePurchaseUnitCost(p.id);
    setLines((prev) => [
      ...prev,
      {
        productId: p.id,
        productName: productDisplayName(p),
        quantity: 1,
        unitCost: cost.unitCost,
        taxRate: cost.taxRate ?? p.taxRate ?? 15,
      },
    ]);
    setProductQ("");
  };

  const total = lines.reduce((s, l) => s + l.quantity * l.unitCost * (1 + (l.taxRate ?? 15) / 100), 0);

  return (
    <AppDialog open={open} onOpenChange={onOpenChange} title="أمر شراء جديد" size="lg">
      <FormSection>
        <div className="space-y-3">
          <SupplierLookup
            value={supplierSearch}
            onChange={setSupplierSearch}
            onSelect={(s) => {
              setSupplierId(s.id);
              const label = supplierDisplayName(s);
              setSupplierName(label);
              setSupplierSearch("");
            }}
            onRequestAdd={(query) => {
              setQuickAddSeed(guessSupplierSearchFields(query));
              setQuickAddOpen(true);
            }}
          />
          <QuickSupplierAdd
            hideTrigger
            open={quickAddOpen}
            onOpenChange={setQuickAddOpen}
            initialNameAr={quickAddSeed.nameAr}
            initialPhone={quickAddSeed.phone}
            onCreated={(s) => {
              setSupplierId(s.id);
              setSupplierName(s.nameAr ?? s.name);
              setSupplierSearch("");
              setQuickAddOpen(false);
            }}
          />
        </div>
        {supplierId && <p className="text-sm text-muted-foreground">المورد: {supplierName}</p>}
        <div className="grid gap-3 sm:grid-cols-2">
          <FormField label="تاريخ الأمر" htmlFor="poOrderDate">
            <Input id="poOrderDate" type="date" value={orderDate} onChange={(e) => setOrderDate(e.target.value)} />
          </FormField>
          <FormField label="التسليم المتوقع" htmlFor="poExpectedDate">
            <Input id="poExpectedDate" type="date" value={expectedDate} onChange={(e) => setExpectedDate(e.target.value)} />
          </FormField>
        </div>
        <FormField label="ملاحظات" htmlFor="poNotes">
          <Input id="poNotes" value={notes} onChange={(e) => setNotes(e.target.value)} />
        </FormField>
      </FormSection>

      <FormSection title="البنود">
        <div className="space-y-3">
          <ProductLookup
            value={productQ}
            onChange={setProductQ}
            onSelect={(p) => void addProduct(p)}
            onRequestAdd={(query) => {
              setQuickProductAddSeed(query);
              setQuickProductAddOpen(true);
            }}
          />
          <QuickProductAdd
            hideTrigger
            open={quickProductAddOpen}
            onOpenChange={setQuickProductAddOpen}
            initialNameAr={quickProductAddSeed}
            onCreated={(p) => {
              setQuickProductAddOpen(false);
              void addProduct(p);
            }}
          />
        </div>
        {lines.map((l, i) => (
          <div key={l.productId} className="flex flex-wrap gap-2 items-end border rounded-md p-2 text-sm">
            <span className="flex-1 min-w-[120px] font-medium">{l.productName}</span>
            <Input type="number" className="w-20 h-8" value={l.quantity} min={0.01} step="0.01"
              onChange={(e) => setLines((prev) => prev.map((x, j) => j === i ? { ...x, quantity: parseFloat(e.target.value) || 0 } : x))} />
            <Input type="number" className="w-24 h-8" value={l.unitCost} min={0} step="0.01"
              onChange={(e) => setLines((prev) => prev.map((x, j) => j === i ? { ...x, unitCost: parseFloat(e.target.value) || 0 } : x))} />
            <Button type="button" variant="ghost" size="sm" onClick={() => setLines((prev) => prev.filter((_, j) => j !== i))}>حذف</Button>
          </div>
        ))}
        <p className="text-sm font-medium">الإجمالي التقديري: {formatCurrency(total)}</p>
      </FormSection>

      <FormActions>
        <Button variant="outline" onClick={() => onOpenChange(false)}>إلغاء</Button>
        <Button disabled={!supplierId || lines.length === 0 || save.isPending} onClick={() => save.mutate()}>
          {save.isPending && <Loader2 className="h-4 w-4 animate-spin ml-1" />}
          حفظ مسودة
        </Button>
      </FormActions>
    </AppDialog>
  );
}
