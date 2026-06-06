"use client";

import {
  TrendingUp,
  TrendingDown,
  Scale,
  FileText,
  Receipt,
  Landmark,
} from "lucide-react";
import { KpiCard, StatsGrid } from "@/components/shared";
import { formatCurrency } from "@/lib/utils";

type Props = {
  loading?: boolean;
  netProfit?: number;
  totalRevenue?: number;
  totalExpenses?: number;
  trialBalanced?: boolean;
  trialDifference?: number;
  journalCount?: number;
  draftExpenseCount?: number;
  totalAssets?: number;
  accountsReceivable?: number;
  accountsPayable?: number;
  cashBalance?: number;
};

export function AccountingKpiRow({
  loading,
  netProfit = 0,
  totalRevenue = 0,
  totalExpenses = 0,
  trialBalanced,
  trialDifference = 0,
  journalCount = 0,
  draftExpenseCount = 0,
  totalAssets = 0,
  accountsReceivable,
  accountsPayable,
  cashBalance,
}: Props) {
  const balanceSubtitle =
    trialBalanced === undefined
      ? "يُحسب من ميزان المراجعة"
      : trialBalanced
        ? "ميزان المراجعة متوازن"
        : `فرق الميزان ${formatCurrency(Math.abs(trialDifference))}`;

  return (
    <StatsGrid columns={4}>
      <KpiCard
        title="صافي الربح (الفترة)"
        value={formatCurrency(netProfit)}
        icon={TrendingUp}
        accent={netProfit >= 0 ? "emerald" : "rose"}
        loading={loading}
        subtitle="من قائمة الدخل"
      />
      <KpiCard
        title="الإيرادات"
        value={formatCurrency(totalRevenue)}
        icon={TrendingUp}
        accent="emerald"
        loading={loading}
        subtitle="إيرادات مرحّلة"
      />
      <KpiCard
        title="المصروفات والتكلفة"
        value={formatCurrency(totalExpenses)}
        icon={TrendingDown}
        accent="rose"
        loading={loading}
        subtitle="مصروفات + تكلفة بضاعة"
      />
      <KpiCard
        title="إجمالي الأصول"
        value={formatCurrency(totalAssets)}
        icon={Landmark}
        accent="violet"
        loading={loading}
        subtitle="من ميزان المراجعة"
      />
      <KpiCard
        title="توازن ميزان المراجعة"
        value={trialBalanced ? "متوازن" : trialBalanced === false ? "غير متوازن" : "—"}
        icon={Scale}
        accent={trialBalanced ? "emerald" : trialBalanced === false ? "rose" : "slate"}
        loading={loading}
        subtitle={balanceSubtitle}
      />
      <KpiCard
        title="قيود اليومية (الفترة)"
        value={journalCount}
        icon={FileText}
        accent="blue"
        loading={loading}
        subtitle="قيود مرحّلة ومسودة"
      />
      <KpiCard
        title="مصروفات مسودة"
        value={draftExpenseCount}
        icon={Receipt}
        accent={draftExpenseCount > 0 ? "amber" : "slate"}
        loading={loading}
        subtitle="بانتظار الترحيل"
      />
      {accountsReceivable !== undefined && (
        <KpiCard
          title="ذمم العملاء"
          value={formatCurrency(accountsReceivable)}
          icon={Landmark}
          accent="emerald"
          loading={loading}
          subtitle="حساب 1200"
        />
      )}
      {accountsPayable !== undefined && (
        <KpiCard
          title="ذمم الموردين"
          value={formatCurrency(accountsPayable)}
          icon={Landmark}
          accent="rose"
          loading={loading}
          subtitle="حساب 2100"
        />
      )}
      {cashBalance !== undefined && (
        <KpiCard
          title="النقد والبنوك"
          value={formatCurrency(cashBalance)}
          icon={Landmark}
          accent="blue"
          loading={loading}
          subtitle="صندوق + بنك"
        />
      )}
    </StatsGrid>
  );
}
