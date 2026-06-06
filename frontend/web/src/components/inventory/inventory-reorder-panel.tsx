"use client";

import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { ChevronDown, ShoppingCart } from "lucide-react";
import { ContentCard, LoadingState } from "@/components/shared";
import { Button } from "@/components/ui/button";
import { purchasesApi, type ReorderSuggestion } from "@/lib/api/purchases";
import { queryKeys } from "@/lib/query/keys";
import { formatCurrency } from "@/lib/utils";
import { cn } from "@/lib/utils";
import { PurchaseOrderFormDialog } from "@/components/purchases/purchase-order-form-dialog";
import { PurchaseInvoiceFormDialog } from "@/components/purchases/purchase-invoice-form-dialog";

type PoPrefill = {
  supplierId: number;
  supplierName: string;
  lines: { productId: number; productName: string; quantity: number; unitCost: number; taxRate: number }[];
};

type Props = {
  canCreatePurchase?: boolean;
};

export function InventoryReorderPanel({ canCreatePurchase = false }: Props) {
  const [open, setOpen] = useState(true);
  const [poPrefill, setPoPrefill] = useState<PoPrefill | null>(null);
  const [invoiceSupplier, setInvoiceSupplier] = useState<{ id: number; name: string } | null>(null);

  const { data: suggestions, isLoading } = useQuery({
    queryKey: queryKeys.purchases.reorderSuggestions,
    queryFn: () => purchasesApi.intelligence.reorderSuggestions(),
  });

  if (isLoading) {
    return <LoadingState label="جارٍ تحميل اقتراحات إعادة الطلب..." className="py-4" />;
  }

  if (!suggestions?.length) return null;

  const handleCreatePo = (items: ReorderSuggestion[]) => {
    const withSupplier = items.filter((s) => s.lastSupplierId);
    if (withSupplier.length === 0) return;
    const supplierId = withSupplier[0]!.lastSupplierId!;
    const supplierName = withSupplier[0]!.lastSupplierName ?? "";
    setPoPrefill({
      supplierId,
      supplierName,
      lines: withSupplier.map((s) => ({
        productId: s.productId,
        productName: s.productName,
        quantity: s.suggestedQty,
        unitCost: s.lastUnitCost ?? 0,
        taxRate: 15,
      })),
    });
  };

  return (
    <>
      <ContentCard
        title="يحتاج إعادة طلب"
        toolbar={
          <Button type="button" variant="ghost" size="sm" onClick={() => setOpen((v) => !v)}>
            {open ? "إخفاء" : "عرض"}
            <ChevronDown className={cn("h-4 w-4 mr-1 transition-transform", open && "rotate-180")} />
          </Button>
        }
        contentClassName={open ? undefined : "hidden"}
      >
        <p className="text-sm text-muted-foreground mb-3">
          {suggestions.length} صنف تحت الحد الأدنى — أنشئ أمر شراء أو فاتورة لتعبئة المخزون
        </p>
        <ul className="divide-y text-sm">
          {suggestions.slice(0, 8).map((s) => (
            <li key={s.productId} className="flex flex-wrap items-center justify-between gap-2 py-2">
              <div className="min-w-0">
                <span className="font-medium">{s.productName}</span>
                <span className="text-muted-foreground mr-2 font-mono text-xs" dir="ltr">
                  ({s.sku})
                </span>
                <p className="text-xs text-muted-foreground">
                  متاح {s.quantityOnHand.toLocaleString()} / حد {s.minStockLevel.toLocaleString()} — اقتراح{" "}
                  {s.suggestedQty.toLocaleString()}
                  {s.lastSupplierName && ` · آخر مورد: ${s.lastSupplierName}`}
                  {s.lastUnitCost != null && s.lastUnitCost > 0 && ` · ${formatCurrency(s.lastUnitCost)}`}
                </p>
              </div>
              {canCreatePurchase && s.lastSupplierId && (
                <Button
                  type="button"
                  size="sm"
                  variant="outline"
                  onClick={() =>
                    setInvoiceSupplier({ id: s.lastSupplierId!, name: s.lastSupplierName ?? "" })
                  }
                >
                  فاتورة شراء
                </Button>
              )}
            </li>
          ))}
        </ul>
        {canCreatePurchase && suggestions.some((s) => s.lastSupplierId) && (
          <div className="mt-3">
            <Button type="button" size="sm" variant="secondary" onClick={() => handleCreatePo(suggestions)}>
              <ShoppingCart className="h-4 w-4 ml-1" />
              أمر شراء للمقترحات
            </Button>
          </div>
        )}
        {suggestions.length > 8 && (
          <p className="text-xs text-muted-foreground mt-2">+{suggestions.length - 8} أصناف إضافية</p>
        )}
      </ContentCard>

      {poPrefill && (
        <PurchaseOrderFormDialog
          open
          onOpenChange={(o) => !o && setPoPrefill(null)}
          onSuccess={() => setPoPrefill(null)}
          initialSupplierId={poPrefill.supplierId}
          initialSupplierName={poPrefill.supplierName}
          initialLines={poPrefill.lines}
        />
      )}

      {invoiceSupplier && (
        <PurchaseInvoiceFormDialog
          open
          onOpenChange={(o) => !o && setInvoiceSupplier(null)}
          supplierId={invoiceSupplier.id}
          supplierName={invoiceSupplier.name}
          onSuccess={() => setInvoiceSupplier(null)}
        />
      )}
    </>
  );
}
