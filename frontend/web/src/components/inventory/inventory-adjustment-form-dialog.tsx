"use client";

import { useMemo, useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { Loader2, Plus, Trash2 } from "lucide-react";
import {
  inventoryApi,
  adjustmentReasonLabels,
  type AdjustmentReason,
  type ProductListItem,
} from "@/lib/api/inventory";
import { queryKeys } from "@/lib/query/keys";
import { productDisplayName } from "@/lib/inventory/product-display";
import { ProductLookup } from "@/components/purchases/product-lookup";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { AppDialog, FormField, FormActions, toast } from "@/components/shared";
import {
  adjustmentDeltaTone,
  adjustmentFormDescription,
  adjustmentLinePreview,
  adjustmentQuantityFieldLabel,
  adjustmentQuantityMode,
  computeAdjustmentCountedQuantity,
} from "@/lib/inventory/adjustment-display";

type LineDraft = {
  productId: number;
  productName: string;
  systemQuantity: number;
  inputValue: string;
};

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onSuccess?: (adjustmentId: number) => void;
};

export function InventoryAdjustmentFormDialog({ open, onOpenChange, onSuccess }: Props) {
  const queryClient = useQueryClient();
  const [reason, setReason] = useState<AdjustmentReason>(1);
  const [notes, setNotes] = useState("");
  const [productSearch, setProductSearch] = useState("");
  const [lines, setLines] = useState<LineDraft[]>([]);
  const [addingProductId, setAddingProductId] = useState<number | null>(null);

  const quantityMode = adjustmentQuantityMode(reason);

  const resolveSystemQuantity = async (item: ProductListItem): Promise<number> => {
    if (item.quantityOnHand != null) return item.quantityOnHand;
    const stock = await inventoryApi.stock({ productId: item.id, pageSize: 1 });
    return stock.items[0]?.quantityOnHand ?? 0;
  };

  const reset = () => {
    setReason(1);
    setNotes("");
    setProductSearch("");
    setLines([]);
  };

  const addLine = async (item: ProductListItem) => {
    if (lines.some((l) => l.productId === item.id)) {
      toast.error("المنتج مضاف مسبقاً");
      return;
    }
    setAddingProductId(item.id);
    try {
      const systemQuantity = await resolveSystemQuantity(item);
      const mode = adjustmentQuantityMode(reason);
      setLines((prev) => [
        ...prev,
        {
          productId: item.id,
          productName: productDisplayName(item),
          systemQuantity,
          inputValue: mode === "count" ? String(systemQuantity) : "",
        },
      ]);
      setProductSearch("");
    } catch (e) {
      toast.error(e instanceof Error ? e.message : "تعذّر جلب رصيد المنتج");
    } finally {
      setAddingProductId(null);
    }
  };

  const validateLines = useMemo(() => {
    for (const line of lines) {
      const input = Number(line.inputValue);
      if (!Number.isFinite(input) || input < 0) return "أدخل كميات صحيحة";
      if (quantityMode === "deduct" && input > line.systemQuantity) {
        return `كمية الخصم (${input}) أكبر من رصيد النظام (${line.systemQuantity}) لـ «${line.productName}»`;
      }
    }
    return null;
  }, [lines, quantityMode]);

  const mutation = useMutation({
    mutationFn: () => {
      const err = validateLines;
      if (err) throw new Error(err);
      return inventoryApi.createAdjustment({
        reason,
        notes: notes.trim() || undefined,
        lines: lines.map((l) => ({
          productId: l.productId,
          countedQuantity: computeAdjustmentCountedQuantity(
            l.systemQuantity,
            Number(l.inputValue),
            reason,
          ),
        })),
      });
    },
    onSuccess: (adj) => {
      toast.success("تم إنشاء مسودة التسوية");
      queryClient.invalidateQueries({ queryKey: queryKeys.inventory.all });
      onOpenChange(false);
      reset();
      onSuccess?.(adj.id);
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const canSubmit = lines.length > 0 && !validateLines && addingProductId == null;

  return (
    <AppDialog
      open={open}
      onOpenChange={(o) => {
        if (!o) reset();
        onOpenChange(o);
      }}
      title="تسوية مخزون جديدة"
      description={adjustmentFormDescription(reason)}
      size="lg"
    >
      <div className="space-y-4">
        <div className="grid gap-4 sm:grid-cols-2">
          <FormField label="سبب التسوية" htmlFor="adj-reason" required>
            <Select
              value={String(reason)}
              onValueChange={(v) => {
                const next = Number(v) as AdjustmentReason;
                setReason(next);
                const nextMode = adjustmentQuantityMode(next);
                setLines((prev) =>
                  prev.map((l) => ({
                    ...l,
                    inputValue:
                      nextMode === "count"
                        ? String(l.systemQuantity)
                        : l.inputValue && Number(l.inputValue) <= l.systemQuantity
                          ? l.inputValue
                          : "",
                  })),
                );
              }}
            >
              <SelectTrigger id="adj-reason">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                {Object.entries(adjustmentReasonLabels).map(([value, label]) => (
                  <SelectItem key={value} value={value}>
                    {label}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </FormField>
          <FormField label="ملاحظات (اختياري)" htmlFor="adj-notes" className="sm:col-span-2">
            <Textarea
              id="adj-notes"
              rows={2}
              value={notes}
              placeholder="مثال: قطعة تالفة أثناء النقل"
              onChange={(e) => setNotes(e.target.value)}
            />
          </FormField>
        </div>

        {quantityMode === "deduct" && (
          <p className="text-xs text-amber-800 dark:text-amber-200 rounded-lg border border-amber-200 bg-amber-50 dark:bg-amber-950/30 px-3 py-2">
            عند اختيار «تلف» أو «انتهاء صلاحية»: أدخل <strong>كمية الخصم</strong> فقط (مثال: 1 تالف من 120 ←
            يبقى 119).
          </p>
        )}

        <FormField label="إضافة أصناف" htmlFor="adj-product">
          <ProductLookup
            value={productSearch}
            onChange={setProductSearch}
            onSelect={addLine}
            placeholder="ابحث عن صنف لإضافته..."
            enabled={addingProductId == null}
          />
          {addingProductId != null && (
            <p className="text-xs text-muted-foreground mt-1 flex items-center gap-1">
              <Loader2 className="size-3 animate-spin" />
              جارٍ جلب رصيد النظام...
            </p>
          )}
        </FormField>

        {lines.length > 0 && (
          <ul className="divide-y rounded-lg border">
            {lines.map((line) => {
              const input = Number(line.inputValue);
              const preview =
                Number.isFinite(input) && line.inputValue !== ""
                  ? adjustmentLinePreview(line.systemQuantity, input, reason)
                  : null;

              return (
                <li key={line.productId} className="flex flex-wrap items-start gap-3 p-3 text-sm">
                  <div className="flex-1 min-w-[160px]">
                    <p className="font-medium">{line.productName}</p>
                    <p className="text-xs text-muted-foreground mt-0.5">
                      رصيد النظام: <span className="tabular-nums font-medium">{line.systemQuantity.toLocaleString()}</span>
                    </p>
                    {preview && (
                      <p className="text-xs mt-1">
                        بعد التسوية:{" "}
                        <span className="tabular-nums font-medium">{preview.counted.toLocaleString()}</span>
                        {" · "}
                        <span className={`tabular-nums font-medium ${adjustmentDeltaTone(preview.delta)}`}>
                          {preview.delta > 0 ? "+" : ""}
                          {preview.delta.toLocaleString()}
                        </span>
                      </p>
                    )}
                  </div>
                  <FormField
                    label={adjustmentQuantityFieldLabel(reason)}
                    htmlFor={`qty-${line.productId}`}
                    className="w-36"
                  >
                    <Input
                      id={`qty-${line.productId}`}
                      type="number"
                      min={0}
                      max={quantityMode === "deduct" ? line.systemQuantity : undefined}
                      step="1"
                      dir="ltr"
                      placeholder={quantityMode === "deduct" ? "1" : undefined}
                      value={line.inputValue}
                      onChange={(e) =>
                        setLines((prev) =>
                          prev.map((l) =>
                            l.productId === line.productId ? { ...l, inputValue: e.target.value } : l,
                          ),
                        )
                      }
                    />
                  </FormField>
                  <Button
                    type="button"
                    size="icon"
                    variant="ghost"
                    className="text-destructive shrink-0 mt-6"
                    onClick={() => setLines((prev) => prev.filter((l) => l.productId !== line.productId))}
                  >
                    <Trash2 className="size-4" />
                  </Button>
                </li>
              );
            })}
          </ul>
        )}

        {lines.length === 0 && (
          <p className="text-sm text-muted-foreground text-center py-4 border rounded-lg border-dashed">
            أضف صنفاً واحداً على الأقل
          </p>
        )}

        <FormActions>
          <Button type="button" variant="outline" onClick={() => onOpenChange(false)}>
            إلغاء
          </Button>
          <Button
            type="button"
            disabled={!canSubmit || mutation.isPending}
            onClick={() => mutation.mutate()}
          >
            <Plus className="size-4" />
            حفظ مسودة
          </Button>
        </FormActions>
      </div>
    </AppDialog>
  );
}
