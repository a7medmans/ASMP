"use client";

import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { ExternalLink } from "lucide-react";
import {
  Sheet,
  SheetContent,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { Button } from "@/components/ui/button";
import { LoadingState } from "@/components/shared";
import { salesApi } from "@/lib/api/sales";
import { queryKeys } from "@/lib/query/keys";
import { formatReturnReason } from "@/lib/sales/return-reasons";
import { formatCurrency } from "@/lib/utils";

type Props = {
  returnId: number | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function SalesReturnQuickView({ returnId, open, onOpenChange }: Props) {
  const { data: ret, isLoading, isError } = useQuery({
    queryKey: queryKeys.sales.returnDetail(returnId ?? 0),
    queryFn: () => salesApi.getReturn(returnId!),
    enabled: open && returnId != null,
  });

  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetContent side="left" className="w-full sm:max-w-md overflow-y-auto" dir="rtl">
        <SheetHeader>
          <SheetTitle>{ret?.returnNumber ?? "معاينة مرتجع"}</SheetTitle>
        </SheetHeader>

        {isLoading && <LoadingState label="جارٍ التحميل..." className="py-12" />}
        {isError && (
          <p className="text-sm text-muted-foreground py-8 text-center">تعذّر تحميل المرتجع</p>
        )}

        {ret && (
          <div className="mt-4 space-y-4 text-sm">
            <p className="text-muted-foreground">{ret.returnDate}</p>
            {ret.reason && (
              <div className="rounded-md bg-muted/50 p-3">
                <p className="text-xs text-muted-foreground mb-1">السبب</p>
                <p>{formatReturnReason(ret.reason)}</p>
              </div>
            )}
            <div className="rounded-md border p-3">
              <p className="text-xs text-muted-foreground">الفاتورة الأصلية</p>
              <Link
                href={`/sales/${ret.originalInvoiceId}`}
                className="font-medium text-primary hover:underline"
              >
                {ret.originalInvoiceNumber}
              </Link>
            </div>
            <div>
              <p className="font-medium mb-2">البنود</p>
              <ul className="divide-y rounded-lg border">
                {ret.lines.map((l) => (
                  <li key={l.id} className="flex justify-between gap-2 px-3 py-2">
                    <span className="truncate">{l.description}</span>
                    <span className="shrink-0 tabular-nums text-muted-foreground">
                      {l.quantity} · {formatCurrency(l.lineTotal)}
                    </span>
                  </li>
                ))}
              </ul>
            </div>
            <p className="text-lg font-bold tabular-nums">{formatCurrency(ret.grandTotal)}</p>
            <Button asChild variant="outline" className="w-full">
              <Link href={`/sales/${ret.originalInvoiceId}`}>
                <ExternalLink className="h-4 w-4 ml-2" />
                فتح الفاتورة الأصلية
              </Link>
            </Button>
          </div>
        )}
      </SheetContent>
    </Sheet>
  );
}
