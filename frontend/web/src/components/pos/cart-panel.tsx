"use client";

import { Minus, Plus, Trash2 } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { usePosCartStore } from "@/stores/pos-cart-store";
import { formatCurrency } from "@/lib/utils";

function lineTotal(qty: number, price: number, disc: number, tax: number) {
  const sub = Math.max(0, qty * price - disc);
  return sub + Math.round(sub * tax * 0.01 * 100) / 100;
}

export function CartPanel() {
  const lines = usePosCartStore((s) => s.lines);
  const updateLine = usePosCartStore((s) => s.updateLine);
  const removeLine = usePosCartStore((s) => s.removeLine);

  if (lines.length === 0) {
    return (
      <div className="flex-1 flex items-center justify-center text-muted-foreground text-sm p-8">
        امسح الباركود أو ابحث عن منتج — F2
      </div>
    );
  }

  return (
    <ul className="flex-1 overflow-y-auto divide-y">
      {lines.map((line, idx) => (
        <li key={line.key} className="p-3 hover:bg-muted/30">
          <div className="flex justify-between gap-2 mb-2">
            <div className="flex-1 min-w-0">
              <Input
                value={line.description}
                onChange={(e) => updateLine(line.key, { description: e.target.value })}
                className="h-8 text-sm font-medium border-0 bg-transparent px-0 focus-visible:ring-1"
              />
              <span className="text-xs text-muted-foreground">#{idx + 1}</span>
            </div>
            <Button
              type="button"
              variant="ghost"
              size="icon"
              className="h-8 w-8 shrink-0 text-destructive"
              onClick={() => removeLine(line.key)}
            >
              <Trash2 className="h-4 w-4" />
            </Button>
          </div>
          <div className="flex items-center gap-2 flex-wrap">
            <div className="flex items-center border rounded-md">
              <Button
                type="button"
                variant="ghost"
                size="icon"
                className="h-8 w-8"
                onClick={() => {
                  if (line.quantity <= 1) {
                    removeLine(line.key);
                  } else {
                    updateLine(line.key, { quantity: line.quantity - 1 });
                  }
                }}
              >
                <Minus className="h-3 w-3" />
              </Button>
              <Input
                type="number"
                min={0.01}
                step={1}
                value={line.quantity}
                onChange={(e) =>
                  updateLine(line.key, { quantity: parseFloat(e.target.value) || 1 })
                }
                className="h-8 w-14 border-0 text-center px-0"
              />
              <Button
                type="button"
                variant="ghost"
                size="icon"
                className="h-8 w-8"
                onClick={() => updateLine(line.key, { quantity: line.quantity + 1 })}
              >
                <Plus className="h-3 w-3" />
              </Button>
            </div>
            <Input
              type="number"
              min={0}
              step="0.01"
              value={line.unitPrice}
              onChange={(e) =>
                updateLine(line.key, { unitPrice: parseFloat(e.target.value) || 0 })
              }
              className="h-8 w-24"
              title="السعر"
            />
            <span className="text-sm font-semibold tabular-nums mr-auto">
              {formatCurrency(
                lineTotal(line.quantity, line.unitPrice, line.discountAmount, line.taxRate),
              )}
            </span>
          </div>
        </li>
      ))}
    </ul>
  );
}
