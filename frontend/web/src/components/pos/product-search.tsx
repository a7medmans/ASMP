"use client";

import { useCallback, useRef, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Search, ScanBarcode, Wrench } from "lucide-react";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { productsApi } from "@/lib/api/inventory";
import { posApi, type PosSuggestion } from "@/lib/api/pos";
import { usePosCartStore } from "@/stores/pos-cart-store";
import { formatCurrency } from "@/lib/utils";
import { queryKeys } from "@/lib/query/keys";
import { productDisplayName } from "@/lib/inventory/product-display";
import { toast } from "sonner";

type Props = {
  inputRef?: React.RefObject<HTMLInputElement | null>;
};

export function ProductSearch({ inputRef }: Props) {
  const [q, setQ] = useState("");
  const [open, setOpen] = useState(false);
  const addLine = usePosCartStore((s) => s.addLine);
  const internalRef = useRef<HTMLInputElement>(null);
  const ref = inputRef ?? internalRef;

  const { data: lookup = [] } = useQuery({
    queryKey: ["pos", "lookup", q],
    queryFn: () => productsApi.lookup(q),
    enabled: q.trim().length >= 1,
  });

  const { data: suggestions = [] } = useQuery({
    queryKey: queryKeys.pos.suggestions,
    queryFn: () => posApi.suggestions(),
  });

  const addProduct = useCallback(
    (p: { id?: number; name: string; sellPrice: number; taxRate?: number }) => {
      addLine({
        productId: p.id,
        description: p.name,
        quantity: 1,
        unitPrice: p.sellPrice,
        discountAmount: 0,
        taxRate: p.taxRate ?? 15,
      });
      setQ("");
      setOpen(false);
      ref.current?.focus();
      toast.success(`أُضيف: ${p.name}`);
    },
    [addLine, ref],
  );

  const handleBarcode = async (code: string) => {
    const trimmed = code.trim();
    if (!trimmed) return;
    try {
      const p = await productsApi.byBarcode(trimmed);
      addProduct({ id: p.id, name: productDisplayName(p), sellPrice: p.sellPrice, taxRate: p.taxRate });
    } catch {
      toast.error("باركود غير معروف");
    }
  };

  const onKeyDown = async (e: React.KeyboardEvent<HTMLInputElement>) => {
    if (e.key === "Enter") {
      e.preventDefault();
      const trimmed = q.trim();
      if (!trimmed) return;
      if (/^\d{8,}$/.test(trimmed) || trimmed.length >= 6) {
        await handleBarcode(trimmed);
        return;
      }
      if (lookup[0]) {
        addProduct({
          id: lookup[0].id,
          name: productDisplayName(lookup[0]),
          sellPrice: lookup[0].sellPrice,
          taxRate: 15,
        });
      }
    }
  };

  const addServiceLine = () => {
    addLine({
      description: "خدمة صيانة",
      quantity: 1,
      unitPrice: 0,
      discountAmount: 0,
      taxRate: 15,
    });
    toast.message("أُضيفت خدمة — عدّل السعر والوصف");
  };

  return (
    <div className="space-y-3">
      <div className="relative">
        <ScanBarcode className="absolute right-3 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground" />
        <Input
          ref={ref}
          autoFocus
          placeholder="بحث / باركود — Enter"
          value={q}
          onChange={(e) => {
            setQ(e.target.value);
            setOpen(true);
          }}
          onFocus={() => setOpen(true)}
          onKeyDown={onKeyDown}
          className="h-11 pr-10 text-base"
        />
        <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground" />
      </div>

      {open && q && lookup.length > 0 && (
        <ul className="border rounded-lg bg-card shadow-sm max-h-56 overflow-auto divide-y">
          {lookup.map((p) => (
            <li key={p.id}>
              <button
                type="button"
                className="w-full flex justify-between items-center px-3 py-2.5 text-sm hover:bg-muted/80 text-right"
                onClick={() =>
                  addProduct({
                    id: p.id,
                    name: productDisplayName(p),
                    sellPrice: p.sellPrice,
                    taxRate: 15,
                  })
                }
              >
                <span>
                  {productDisplayName(p)}
                  <span className="text-muted-foreground text-xs mr-2">{p.sku}</span>
                </span>
                <span className="font-medium tabular-nums">{formatCurrency(p.sellPrice)}</span>
              </button>
            </li>
          ))}
        </ul>
      )}

      <div className="flex gap-2 flex-wrap">
        <Button type="button" variant="outline" size="sm" onClick={addServiceLine}>
          <Wrench className="h-4 w-4 ml-1" />
          خدمة
        </Button>
      </div>

      {suggestions.length > 0 && (
        <div>
          <p className="text-xs text-muted-foreground mb-2">اقتراحات سريعة</p>
          <div className="flex flex-wrap gap-2">
            {suggestions.map((s: PosSuggestion) => (
              <Button
                key={s.productId}
                type="button"
                variant="secondary"
                size="sm"
                className="h-8"
                onClick={() =>
                  addProduct({
                    id: s.productId,
                    name: s.name,
                    sellPrice: s.sellPrice,
                    taxRate: s.taxRate,
                  })
                }
              >
                {s.name}
              </Button>
            ))}
          </div>
        </div>
      )}
    </div>
  );
}
