"use client";

import Link from "next/link";
import { ExternalLink, Package, Warehouse } from "lucide-react";
import { ContentCard } from "@/components/shared";
import type { PurchaseInvoiceDetail } from "@/lib/api/purchases";
import { formatCurrency, formatDate } from "@/lib/utils";
import {
  countPostedMovements,
  inventoryReferenceLabel,
  inventoryTransactionLabel,
  totalReceivedQuantity,
} from "@/lib/purchases/purchase-inventory-display";

type Props = {
  invoice: PurchaseInvoiceDetail;
};

export function PurchaseInvoiceInventoryTab({ invoice }: Props) {
  const isDraft = invoice.status === 1;
  const movementCount = countPostedMovements(invoice.lines);
  const totalQty = totalReceivedQuantity(invoice.lines);
  const viaGrn = Boolean(invoice.goodsReceiptId);
  const allPosted = !isDraft && movementCount === invoice.lines.length && invoice.lines.length > 0;
  const partialPosted = !isDraft && movementCount > 0 && movementCount < invoice.lines.length;

  if (isDraft) {
    return (
      <ContentCard title="حركات المخزون">
        <div className="p-6 text-center space-y-2">
          <Package className="size-10 mx-auto text-muted-foreground/40" />
          <p className="text-sm font-medium">لم يُرحَّل المخزون بعد</p>
          <p className="text-xs text-muted-foreground max-w-md mx-auto">
            الفاتورة مسودة — لن تُسجَّل حركات مخزون حتى ترحيل الفاتورة.
            {invoice.goodsReceiptId && invoice.grnNumber && (
              <> قد يكون المخزون مُحدَّثاً مسبقاً عبر إشعار الاستلام {invoice.grnNumber}.</>
            )}
          </p>
        </div>
      </ContentCard>
    );
  }

  return (
    <div className="space-y-4">
      <div className="grid grid-cols-2 sm:grid-cols-4 gap-3">
        <div className="rounded-lg border bg-muted/30 px-3 py-2.5 text-center">
          <p className="text-xs text-muted-foreground">حركات مسجّلة</p>
          <p className="text-lg font-semibold tabular-nums">
            {movementCount}/{invoice.lines.length}
          </p>
        </div>
        <div className="rounded-lg border bg-muted/30 px-3 py-2.5 text-center">
          <p className="text-xs text-muted-foreground">إجمالي الكمية المستلمة</p>
          <p className="text-lg font-semibold tabular-nums text-emerald-700 dark:text-emerald-400">
            +{totalQty.toLocaleString()}
          </p>
        </div>
        <div className="rounded-lg border bg-muted/30 px-3 py-2.5 text-center sm:col-span-2">
          <p className="text-xs text-muted-foreground">مصدر الترحيل</p>
          <p className="text-sm font-medium mt-1">
            {viaGrn && invoice.grnNumber ? (
              <Link href="/purchases?tab=receipts" className="text-primary hover:underline inline-flex items-center gap-1">
                إشعار استلام {invoice.grnNumber}
                <ExternalLink className="size-3" />
              </Link>
            ) : (
              "ترحيل مباشر من فاتورة الشراء"
            )}
          </p>
        </div>
      </div>

      {partialPosted && (
        <div className="rounded-lg border border-amber-200 bg-amber-50 dark:bg-amber-950/20 dark:border-amber-900 px-4 py-3 text-sm text-amber-900 dark:text-amber-200">
          بعض البنود بدون حركة مخزون — راجع الترحيل أو إشعار الاستلام المرتبط.
        </div>
      )}

      {movementCount === 0 ? (
        <ContentCard title="حركات المخزون">
          <div className="p-6 text-center space-y-2">
            <Warehouse className="size-10 mx-auto text-muted-foreground/40" />
            <p className="text-sm font-medium">لا توجد حركات مخزون مرتبطة</p>
            <p className="text-xs text-muted-foreground">
              الفاتورة مُرحّلة محاسبياً لكن لم تُربط حركات مخزون ببنودها.
            </p>
          </div>
        </ContentCard>
      ) : (
        <ContentCard title="حركات المخزون" noPadding>
          <div className="overflow-x-auto">
            <table className="w-full table-fixed border-collapse text-sm min-w-[720px]">
              <colgroup>
                <col className="w-[22%]" />
                <col className="w-[11%]" />
                <col className="w-[14%]" />
                <col className="w-[11%]" />
                <col className="w-[9%]" />
                <col className="w-[11%]" />
                <col className="w-[11%]" />
                <col className="w-[11%]" />
              </colgroup>
              <thead>
                <tr className="border-b bg-muted/40 text-muted-foreground text-xs">
                  <th className="text-start py-2.5 px-4 font-medium">المنتج</th>
                  <th className="text-start py-2.5 px-3 font-medium">نوع الحركة</th>
                  <th className="text-start py-2.5 px-3 font-medium">المرجع</th>
                  <th className="text-start py-2.5 px-3 font-medium">التاريخ</th>
                  <th className="text-center py-2.5 px-3 font-medium">الكمية</th>
                  <th className="text-end py-2.5 px-3 font-medium">تكلفة الوحدة</th>
                  <th className="text-end py-2.5 px-3 font-medium">الرصيد بعد</th>
                  <th className="text-end py-2.5 px-4 font-medium">متوسط التكلفة</th>
                </tr>
              </thead>
              <tbody>
                {invoice.lines.map((line) => {
                  const m = line.inventoryMovement;
                  return (
                    <tr key={line.id} className="border-b last:border-0 hover:bg-muted/20">
                      <td className="py-2.5 px-4 text-start align-middle">
                        <p className="font-medium truncate">{line.productName}</p>
                        {line.sku && (
                          <p className="text-xs text-muted-foreground font-mono truncate" dir="ltr">
                            {line.sku}
                          </p>
                        )}
                      </td>
                      <td className="py-2.5 px-3 text-start align-middle">
                        {m ? (
                          <span className="text-xs">{inventoryTransactionLabel(m.transactionType as import("@/lib/api/inventory").InventoryTransactionType)}</span>
                        ) : (
                          <span className="text-xs text-muted-foreground">—</span>
                        )}
                      </td>
                      <td className="py-2.5 px-3 text-start align-middle">
                        {m ? (
                          <span className="text-xs text-muted-foreground truncate block">
                            {inventoryReferenceLabel(m.referenceType, m.referenceId)}
                          </span>
                        ) : (
                          <span className="text-muted-foreground">—</span>
                        )}
                      </td>
                      <td className="py-2.5 px-3 text-start align-middle text-xs text-muted-foreground whitespace-nowrap">
                        {m ? formatDate(m.occurredAt) : "—"}
                      </td>
                      <td className="py-2.5 px-3 text-center align-middle whitespace-nowrap">
                        {m ? (
                          <span className="font-mono font-medium tabular-nums text-emerald-700 dark:text-emerald-400">
                            {m.quantityDelta > 0 ? "+" : ""}
                            {m.quantityDelta.toLocaleString()}
                          </span>
                        ) : (
                          <span className="text-muted-foreground">—</span>
                        )}
                      </td>
                      <td className="py-2.5 px-3 text-end align-middle tabular-nums whitespace-nowrap">
                        {m ? formatCurrency(m.unitCost) : "—"}
                      </td>
                      <td className="py-2.5 px-3 text-end align-middle tabular-nums whitespace-nowrap text-muted-foreground">
                        {m ? m.quantityAfter.toLocaleString() : "—"}
                      </td>
                      <td className="py-2.5 px-4 text-end align-middle tabular-nums whitespace-nowrap text-muted-foreground">
                        {m ? formatCurrency(m.wacAfter) : "—"}
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>

          {allPosted && (
            <div className="px-4 py-3 border-t bg-muted/20 flex flex-wrap items-center justify-between gap-2 text-xs text-muted-foreground">
              <span>جميع بنود الفاتورة مرتبطة بحركات مخزون.</span>
              <Link href="/inventory?tab=ledger" className="text-primary hover:underline inline-flex items-center gap-1">
                سجل المخزون الكامل
                <ExternalLink className="size-3" />
              </Link>
            </div>
          )}
        </ContentCard>
      )}
    </div>
  );
}
