"use client";

import Link from "next/link";
import {
  MoreVertical,
  Eye,
  ExternalLink,
  Printer,
  CreditCard,
  RotateCcw,
} from "lucide-react";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import type { PurchaseInvoiceListItem } from "@/lib/api/purchases";

type Props = {
  invoice: PurchaseInvoiceListItem;
  onPreview: () => void;
  onPrint: () => void;
  onPay?: () => void;
  onReturn?: () => void;
};

export function PurchaseInvoiceRowActions({
  invoice,
  onPreview,
  onPrint,
  onPay,
  onReturn,
}: Props) {
  const canPay = invoice.balanceDue > 0.01 && invoice.status !== 5 && invoice.status !== 1 && invoice.status !== 6;
  const canReturn = invoice.status !== 5 && invoice.status !== 1 && invoice.status !== 6;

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
          <Link href={`/purchases/${invoice.id}`} onClick={(e) => e.stopPropagation()}>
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
            دفع للمورد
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
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
