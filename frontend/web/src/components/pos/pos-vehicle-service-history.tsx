"use client";

import { useQuery } from "@tanstack/react-query";
import Link from "next/link";
import { ChevronLeft, History, Loader2, ShoppingBag, Wrench } from "lucide-react";
import {
  orderStatusLabels,
  workshopApi,
} from "@/lib/api/workshop";
import { invoiceTypeLabels, salesApi } from "@/lib/api/sales";
import { formatCurrency, formatDate } from "@/lib/utils";

type PosVehicleServiceHistoryProps = {
  vehicleId: number;
};

const posVehicleHistoryKeys = {
  workshop: (vehicleId: number) => ["workshop", "vehicle-history", vehicleId] as const,
  sales: (vehicleId: number) => ["sales", "invoices", { vehicleId, pageSize: 5 }] as const,
};

export function PosVehicleServiceHistory({ vehicleId }: PosVehicleServiceHistoryProps) {
  const { data: workshopHistory, isLoading: loadingWorkshop } = useQuery({
    queryKey: posVehicleHistoryKeys.workshop(vehicleId),
    queryFn: () => workshopApi.vehicleHistory(vehicleId),
  });

  const { data: salesHistory, isLoading: loadingSales } = useQuery({
    queryKey: posVehicleHistoryKeys.sales(vehicleId),
    queryFn: () => salesApi.listInvoices({ vehicleId, pageSize: 5 }),
  });

  const visits = workshopHistory?.visits ?? [];
  const recentOrders = visits.flatMap((v) =>
    v.orders.map((o) => ({ ...o, visitNumber: v.visitNumber, checkInAt: v.checkInAt })),
  );
  const invoices = salesHistory?.items ?? [];
  const isLoading = loadingWorkshop || loadingSales;
  const isEmpty = !isLoading && recentOrders.length === 0 && invoices.length === 0;

  return (
    <details className="group rounded-lg border bg-muted/20 text-sm">
      <summary className="cursor-pointer list-none flex items-center gap-2 px-3 py-2 hover:bg-muted/40 rounded-lg">
        <History className="h-3.5 w-3.5 text-muted-foreground shrink-0" />
        <span className="font-medium text-xs">سجل المركبة</span>
        {isLoading && <Loader2 className="h-3 w-3 animate-spin text-muted-foreground mr-auto" />}
        {!isLoading && !isEmpty && (
          <span className="text-xs text-muted-foreground mr-auto">
            {invoices.length > 0 && `${invoices.length} فاتورة`}
            {invoices.length > 0 && recentOrders.length > 0 && " · "}
            {recentOrders.length > 0 && `${recentOrders.length} أمر خدمة`}
          </span>
        )}
      </summary>

      <div className="px-3 pb-3 space-y-3 border-t">
        {isLoading && (
          <p className="text-xs text-muted-foreground pt-2">جارٍ تحميل السجل...</p>
        )}

        {isEmpty && (
          <p className="text-xs text-muted-foreground pt-2">لا توجد زيارات أو مبيعات سابقة لهذه المركبة</p>
        )}

        {invoices.length > 0 && (
          <section>
            <p className="text-xs font-medium text-muted-foreground flex items-center gap-1 pt-2 mb-1.5">
              <ShoppingBag className="h-3 w-3" />
              آخر المبيعات
            </p>
            <ul className="space-y-1">
              {invoices.map((inv) => (
                <li key={inv.id}>
                  <Link
                    href={`/sales/${inv.id}`}
                    className="flex items-center justify-between gap-2 rounded-md px-2 py-1.5 hover:bg-muted/60 transition-colors"
                  >
                    <div className="min-w-0">
                      <p className="text-xs font-medium truncate">{inv.invoiceNumber}</p>
                      <p className="text-[11px] text-muted-foreground">
                        {formatDate(inv.invoiceDate)} · {invoiceTypeLabels[inv.invoiceType] ?? "—"}
                        {inv.paymentMethodsSummary ? ` · ${inv.paymentMethodsSummary}` : ""}
                      </p>
                    </div>
                    <span className="text-xs font-semibold tabular-nums shrink-0">
                      {formatCurrency(inv.grandTotal)}
                    </span>
                    <ChevronLeft className="h-3 w-3 text-muted-foreground shrink-0" />
                  </Link>
                </li>
              ))}
            </ul>
          </section>
        )}

        {visits.length > 0 && (
          <section>
            <p className="text-xs font-medium text-muted-foreground flex items-center gap-1 mb-1.5">
              <Wrench className="h-3 w-3" />
              زيارات مركز الخدمة
            </p>
            <ul className="space-y-2">
              {visits.slice(0, 5).map((visit) => (
                <li key={visit.visitId} className="rounded-md border bg-background/60 px-2 py-1.5">
                  <div className="flex items-center justify-between gap-2 mb-1">
                    <span className="text-xs font-medium">{visit.visitNumber}</span>
                    <time className="text-[11px] text-muted-foreground">{formatDate(visit.checkInAt)}</time>
                  </div>
                  {visit.mileageIn != null && (
                    <p className="text-[11px] text-muted-foreground mb-1">
                      العداد: {visit.mileageIn.toLocaleString("ar-SA")} كم
                    </p>
                  )}
                  {visit.orders.length === 0 ? (
                    <p className="text-[11px] text-muted-foreground">لا توجد أوامر خدمة</p>
                  ) : (
                    <ul className="space-y-0.5">
                      {visit.orders.map((order) => (
                        <li
                          key={order.orderId}
                          className="flex items-center justify-between gap-2 text-[11px]"
                        >
                          <span className="truncate">
                            {order.orderNumber} · {orderStatusLabels[order.status] ?? "—"}
                          </span>
                          <span className="tabular-nums shrink-0">{formatCurrency(order.grandTotal)}</span>
                        </li>
                      ))}
                    </ul>
                  )}
                </li>
              ))}
            </ul>
          </section>
        )}
      </div>
    </details>
  );
}
