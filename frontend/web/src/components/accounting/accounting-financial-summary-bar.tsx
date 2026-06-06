"use client";

import { Landmark, HandCoins, Wallet, Scale } from "lucide-react";
import { ContentCard } from "@/components/shared";
import type { FinancialSummary } from "@/lib/api/accounting";
import { formatCurrency } from "@/lib/utils";

type Props = {
  summary?: FinancialSummary;
  loading?: boolean;
};

export function AccountingFinancialSummaryBar({ summary, loading }: Props) {
  if (loading) {
    return (
      <ContentCard title="الملخص المالي" className="p-4">
        <p className="text-sm text-muted-foreground">جاري التحميل…</p>
      </ContentCard>
    );
  }

  if (!summary) return null;

  const items = [
    { label: "إجمالي الأصول", value: summary.totalAssets, icon: Landmark, accent: "text-violet-600" },
    { label: "إجمالي الخصوم", value: summary.totalLiabilities, icon: Scale, accent: "text-amber-600" },
    { label: "حقوق الملكية", value: summary.totalEquity, icon: Scale, accent: "text-blue-600" },
    { label: "ذمم العملاء", value: summary.accountsReceivable, icon: HandCoins, accent: "text-emerald-600" },
    { label: "ذمم الموردين", value: summary.accountsPayable, icon: HandCoins, accent: "text-rose-600" },
    { label: "النقد والبنوك", value: summary.cashBalance, icon: Wallet, accent: "text-sky-600" },
  ];

  return (
    <ContentCard title="الملخص المالي" className="p-4">
      <p className="text-xs text-muted-foreground mb-3">كما في {summary.asOf} — من ميزان المراجعة والحسابات الرئيسية</p>
      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-6">
        {items.map((item) => (
          <div key={item.label} className="rounded-lg border p-3">
            <div className={`flex items-center gap-1.5 text-xs font-medium ${item.accent}`}>
              <item.icon className="size-3.5" />
              {item.label}
            </div>
            <p className="text-lg font-semibold tabular-nums mt-1">{formatCurrency(item.value)}</p>
          </div>
        ))}
      </div>
    </ContentCard>
  );
}
