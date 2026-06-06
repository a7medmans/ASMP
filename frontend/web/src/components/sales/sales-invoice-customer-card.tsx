"use client";

import Link from "next/link";
import { User, Car, Wrench } from "lucide-react";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import type { SalesInvoiceDetail } from "@/lib/api/sales";

type Props = Pick<
  SalesInvoiceDetail,
  | "customerId"
  | "customerName"
  | "vehicleId"
  | "vehiclePlate"
  | "serviceOrderId"
  | "invoiceDate"
  | "dueDate"
  | "notes"
>;

export function SalesInvoiceCustomerCard({
  customerId,
  customerName,
  vehicleId,
  vehiclePlate,
  serviceOrderId,
  invoiceDate,
  dueDate,
  notes,
}: Props) {
  const hasParty = customerName || vehiclePlate || serviceOrderId;

  return (
    <Card>
      <CardHeader className="pb-3">
        <CardTitle className="text-base">بيانات الفاتورة</CardTitle>
      </CardHeader>
      <CardContent className="space-y-4 text-sm">
        <dl className="grid grid-cols-2 gap-3">
          <div>
            <dt className="text-muted-foreground text-xs">تاريخ الفاتورة</dt>
            <dd className="font-medium mt-0.5">{invoiceDate}</dd>
          </div>
          {dueDate && (
            <div>
              <dt className="text-muted-foreground text-xs">تاريخ الاستحقاق</dt>
              <dd className="font-medium mt-0.5">{dueDate}</dd>
            </div>
          )}
        </dl>

        {hasParty && (
          <div className="rounded-lg border p-3 space-y-3">
            {customerName && (
              <div className="flex items-center gap-2 min-w-0">
                <User className="h-4 w-4 text-muted-foreground shrink-0" />
                {customerId ? (
                  <Link
                    href={`/customers/${customerId}`}
                    className="font-medium text-primary hover:underline truncate"
                  >
                    {customerName}
                  </Link>
                ) : (
                  <span className="truncate">{customerName}</span>
                )}
              </div>
            )}
            {vehiclePlate && (
              <div className="flex items-center gap-2 min-w-0">
                <Car className="h-4 w-4 text-muted-foreground shrink-0" />
                {vehicleId ? (
                  <Link
                    href={`/vehicles/${vehicleId}`}
                    className="font-medium text-primary hover:underline truncate"
                  >
                    {vehiclePlate}
                  </Link>
                ) : (
                  <span className="truncate">{vehiclePlate}</span>
                )}
              </div>
            )}
            {serviceOrderId && (
              <div className="flex items-center gap-2 min-w-0">
                <Wrench className="h-4 w-4 text-muted-foreground shrink-0" />
                <Link href="/workshop" className="font-medium text-primary hover:underline truncate">
                  أمر خدمة #{serviceOrderId}
                </Link>
              </div>
            )}
          </div>
        )}

        {!hasParty && (
          <p className="text-muted-foreground text-xs">بدون عميل أو مركبة</p>
        )}

        {notes?.trim() && (
          <div className="rounded-md bg-muted/50 p-3">
            <p className="text-xs text-muted-foreground mb-1">ملاحظات</p>
            <p className="whitespace-pre-wrap">{notes.trim()}</p>
          </div>
        )}
      </CardContent>
    </Card>
  );
}
