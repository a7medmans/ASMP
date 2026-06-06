"use client";

import Link from "next/link";
import {
  MoreVertical,
  Eye,
  ExternalLink,
  Printer,
  CreditCard,
  RotateCcw,
  User,
  Car,
} from "lucide-react";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import type { SalesInvoiceListItem } from "@/lib/api/sales";

type Props = {
  invoice: SalesInvoiceListItem;
  onPreview: () => void;
  onPrint: () => void;
  onPay?: () => void;
  onReturn?: () => void;
};

export function SalesInvoiceRowActions({
  invoice,
  onPreview,
  onPrint,
  onPay,
  onReturn,
}: Props) {
  const canPay = invoice.balanceDue > 0.01 && invoice.status !== 5;
  const canReturn = invoice.status !== 5 && invoice.status !== 6;

  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button
          type="button"
          variant="ghost"
          size="icon"
          className="h-8 w-8"
          aria-label="إجراءات"
          onClick={(e) => e.stopPropagation()}
        >
          <MoreVertical className="h-4 w-4" />
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="start" className="w-48">
        <DropdownMenuItem
          onClick={(e) => {
            e.stopPropagation();
            onPreview();
          }}
        >
          <Eye className="h-4 w-4 ml-2" />
          معاينة سريعة
        </DropdownMenuItem>
        <DropdownMenuItem asChild>
          <Link href={`/sales/${invoice.id}`} onClick={(e) => e.stopPropagation()}>
            <ExternalLink className="h-4 w-4 ml-2" />
            فتح التفاصيل
          </Link>
        </DropdownMenuItem>
        <DropdownMenuSeparator />
        <DropdownMenuItem
          onClick={(e) => {
            e.stopPropagation();
            onPrint();
          }}
        >
          <Printer className="h-4 w-4 ml-2" />
          طباعة
        </DropdownMenuItem>
        {canPay && onPay && (
          <DropdownMenuItem
            onClick={(e) => {
              e.stopPropagation();
              onPay();
            }}
          >
            <CreditCard className="h-4 w-4 ml-2" />
            تسجيل دفع
          </DropdownMenuItem>
        )}
        {canReturn && onReturn && (
          <DropdownMenuItem
            onClick={(e) => {
              e.stopPropagation();
              onReturn();
            }}
          >
            <RotateCcw className="h-4 w-4 ml-2" />
            مرتجع
          </DropdownMenuItem>
        )}
        {(invoice.customerId || invoice.vehicleId) && <DropdownMenuSeparator />}
        {invoice.customerId && (
          <DropdownMenuItem asChild>
            <Link href={`/customers/${invoice.customerId}`} onClick={(e) => e.stopPropagation()}>
              <User className="h-4 w-4 ml-2" />
              العميل
            </Link>
          </DropdownMenuItem>
        )}
        {invoice.vehicleId && (
          <DropdownMenuItem asChild>
            <Link href={`/vehicles/${invoice.vehicleId}`} onClick={(e) => e.stopPropagation()}>
              <Car className="h-4 w-4 ml-2" />
              المركبة
            </Link>
          </DropdownMenuItem>
        )}
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
