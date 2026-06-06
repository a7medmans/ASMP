"use client";

import Link from "next/link";
import { ExternalLink, Package, Pencil } from "lucide-react";
import { useQuery } from "@tanstack/react-query";
import {
  Sheet,
  SheetContent,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { LoadingState } from "@/components/shared";
import {
  productsApi,
  inventoryApi,
  productTypeLabels,
  type ProductDetail,
} from "@/lib/api/inventory";
import { queryKeys } from "@/lib/query/keys";
import { formatCurrency, formatDate } from "@/lib/utils";
import { productDisplayName } from "@/lib/inventory/product-display";
import {
  ledgerQuantityTone,
  ledgerReferenceLabel,
  ledgerTransactionLabel,
} from "@/lib/inventory/ledger-display";

type Props = {
  product: ProductDetail | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onViewStock?: (productId: number) => void;
  onEdit?: (product: ProductDetail) => void;
};
export function InventoryProductQuickView({
  product,
  open,
  onOpenChange,
  onViewStock,
  onEdit,
}: Props) {
  const productId = product?.id ?? null;

  const { data: fresh, isLoading } = useQuery({
    queryKey: ["products", "detail", productId],
    queryFn: () => productsApi.get(productId!),
    enabled: open && productId != null,
    initialData: product ?? undefined,
  });

  const p = fresh ?? product;

  const { data: stockData, isLoading: stockLoading } = useQuery({
    queryKey: queryKeys.inventory.stock({ productId }),
    queryFn: () => inventoryApi.stock({ productId: productId!, pageSize: 1 }),
    enabled: open && productId != null && !!p?.isStockTracked,
  });

  const stock = stockData?.items[0] ?? null;

  const { data: ledgerData, isLoading: ledgerLoading } = useQuery({
    queryKey: queryKeys.inventory.ledger({ productId, pageSize: 5 }),
    queryFn: () => inventoryApi.ledger({ productId: productId!, pageSize: 5 }),
    enabled: open && productId != null && !!p?.isStockTracked,
  });

  const recentMovements = ledgerData?.items ?? [];

  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetContent side="left" className="w-full sm:max-w-md overflow-y-auto" dir="rtl">
        <SheetHeader>
          <SheetTitle>{p ? productDisplayName(p) : "معاينة المنتج"}</SheetTitle>
        </SheetHeader>

        {isLoading && !p ? (
          <LoadingState label="جارٍ التحميل..." />
        ) : p ? (
          <div className="mt-4 space-y-4">
            <div className="flex items-start gap-3">
              <div className="p-2.5 rounded-xl bg-muted shrink-0">
                <Package className="size-5" />
              </div>
              <div className="min-w-0 flex-1">
                <p className="font-mono text-xs text-muted-foreground" dir="ltr">
                  {p.sku}
                  {p.barcode ? ` · ${p.barcode}` : ""}
                </p>
                <div className="flex flex-wrap gap-1.5 mt-2">
                  <Badge variant="secondary">{productTypeLabels[p.productType]}</Badge>
                  {p.isStockTracked ? (
                    <Badge variant="outline">متتبع</Badge>
                  ) : (
                    <Badge variant="outline">غير متتبع</Badge>
                  )}
                  {!p.isActive && <Badge variant="destructive">غير نشط</Badge>}
                  {stock?.isBelowMin && stock.quantityOnHand > 0 && (
                    <Badge variant="destructive">منخفض</Badge>
                  )}
                  {stock && stock.quantityOnHand === 0 && (
                    <Badge variant="destructive">نفد</Badge>
                  )}
                </div>
              </div>
            </div>

            {p.isStockTracked && (
              <dl className="grid grid-cols-2 gap-3 text-sm">
                <div className="rounded-lg border p-3">
                  <dt className="text-xs text-muted-foreground">الرصيد الحالي</dt>
                  <dd className="font-semibold tabular-nums mt-1 text-lg">
                    {stockLoading ? "…" : (stock?.quantityOnHand.toLocaleString() ?? "—")}
                  </dd>
                </div>
                <div className="rounded-lg border p-3">
                  <dt className="text-xs text-muted-foreground">متوسط التكلفة</dt>
                  <dd className="font-semibold tabular-nums mt-1">
                    {stockLoading ? "…" : stock ? formatCurrency(stock.weightedAvgCost) : "—"}
                  </dd>
                </div>
                <div className="rounded-lg border p-3">
                  <dt className="text-xs text-muted-foreground">قيمة المخزون</dt>
                  <dd className="font-semibold tabular-nums mt-1">
                    {stockLoading ? "…" : stock ? formatCurrency(stock.stockValue) : "—"}
                  </dd>
                </div>
                <div className="rounded-lg border p-3">
                  <dt className="text-xs text-muted-foreground">حد أدنى / أقصى</dt>
                  <dd className="font-semibold tabular-nums mt-1 text-sm">
                    {p.minStockLevel.toLocaleString()}
                    {p.maxStockLevel != null ? ` / ${p.maxStockLevel.toLocaleString()}` : ""}
                  </dd>
                </div>
              </dl>
            )}

            <dl className="grid grid-cols-2 gap-3 text-sm">
              <div className="rounded-lg border p-3">
                <dt className="text-xs text-muted-foreground">سعر البيع</dt>
                <dd className="font-semibold tabular-nums mt-1">{formatCurrency(p.sellPrice)}</dd>
              </div>
              <div className="rounded-lg border p-3">
                <dt className="text-xs text-muted-foreground">تكلفة الشراء</dt>
                <dd className="font-semibold tabular-nums mt-1">{formatCurrency(p.costPrice)}</dd>
              </div>
            </dl>

            {p.categoryName && (
              <p className="text-sm text-muted-foreground">
                التصنيف: <span className="text-foreground">{p.categoryName}</span>
                {p.brand && <> · العلامة: <span className="text-foreground">{p.brand}</span></>}
              </p>
            )}

            {p.isStockTracked && (
              <div className="space-y-2">
                <p className="text-sm font-medium">آخر الحركات</p>
                {ledgerLoading ? (
                  <LoadingState label="جارٍ التحميل..." className="py-2" />
                ) : recentMovements.length === 0 ? (
                  <p className="text-xs text-muted-foreground border rounded-lg p-3">لا توجد حركات مسجّلة</p>
                ) : (
                  <ul className="divide-y rounded-lg border text-sm">
                    {recentMovements.map((m) => (
                      <li key={m.id} className="px-3 py-2 flex justify-between gap-2">
                        <div className="min-w-0">
                          <p className="text-xs font-medium">{ledgerTransactionLabel(m.transactionType)}</p>
                          <p className="text-xs text-muted-foreground truncate">
                            {ledgerReferenceLabel(m.referenceType, m.referenceId)} · {formatDate(m.occurredAt)}
                          </p>
                        </div>
                        <div className="text-end shrink-0">
                          <p className={`font-mono text-xs font-medium tabular-nums ${ledgerQuantityTone(m.quantityDelta)}`}>
                            {m.quantityDelta > 0 ? "+" : ""}
                            {m.quantityDelta.toLocaleString()}
                          </p>
                          <p className="text-xs text-muted-foreground tabular-nums">
                            بعد {m.quantityAfter.toLocaleString()}
                          </p>
                        </div>
                      </li>
                    ))}
                  </ul>
                )}
              </div>
            )}

            <div className="flex flex-col gap-2 pt-2">
              {onEdit && (
                <Button
                  type="button"
                  variant="secondary"
                  className="w-full"
                  onClick={() => {
                    onEdit(p);
                    onOpenChange(false);
                  }}
                >
                  <Pencil className="size-4" />
                  تعديل المنتج
                </Button>
              )}
              {onViewStock && p.isStockTracked && (
                <Button
                  type="button"
                  variant="default"
                  className="w-full"
                  onClick={() => {
                    onViewStock(p.id);
                    onOpenChange(false);
                  }}
                >
                  عرض في المخزون
                </Button>
              )}
              <Button type="button" variant="outline" className="w-full" asChild>
                <Link href={`/inventory?tab=ledger&productId=${p.id}`}>
                  <ExternalLink className="size-4" />
                  كل حركات المنتج
                </Link>
              </Button>
            </div>
          </div>
        ) : null}
      </SheetContent>
    </Sheet>
  );
}
