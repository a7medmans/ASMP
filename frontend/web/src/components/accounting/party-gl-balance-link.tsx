"use client";

import Link from "next/link";
import { Calculator } from "lucide-react";
import { Button } from "@/components/ui/button";
import { formatCurrency } from "@/lib/utils";

type Props = {
  label: string;
  balance: number;
  accountingHref?: string;
  /** للعملاء: مدين موجب = عليه. للموردين: موجب = مستحق للمورد */
  partyKind: "customer" | "supplier";
};

export function PartyGlBalanceLink({ label, balance, accountingHref = "/accounting", partyKind }: Props) {
  const hasDebt =
    partyKind === "customer" ? balance > 0.01 : balance > 0.01;
  const hasCredit = balance < -0.01;

  let balanceText = "لا رصيد في الدفتر";
  if (hasDebt) balanceText = partyKind === "customer" ? `مدين ${formatCurrency(balance)}` : `مستحق ${formatCurrency(balance)}`;
  else if (hasCredit) balanceText = `دائن ${formatCurrency(Math.abs(balance))}`;

  return (
    <div className="rounded-lg border p-3 flex flex-col gap-2 sm:flex-row sm:items-center sm:justify-between">
      <div>
        <p className="text-xs text-muted-foreground">{label}</p>
        <p className="text-lg font-semibold tabular-nums">{balanceText}</p>
        <p className="text-xs text-muted-foreground">من دفتر الأستاذ العام (حساب {partyKind === "customer" ? "1200" : "2100"})</p>
      </div>
      <Button asChild variant="outline" size="sm" className="w-fit">
        <Link href={accountingHref}>
          <Calculator className="size-4 ml-1" />
          المحاسبة
        </Link>
      </Button>
    </div>
  );
}
