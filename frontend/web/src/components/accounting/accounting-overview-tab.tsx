"use client";

import Link from "next/link";
import { ArrowLeft, BookMarked, FileText, Receipt, Scale, TrendingUp } from "lucide-react";
import { Button } from "@/components/ui/button";
import { ContentCard, DataTable, EmptyState, type ColumnDef } from "@/components/shared";
import type { FinancialSummary, JournalListItem } from "@/lib/api/accounting";
import { AccountingFinancialSummaryBar } from "./accounting-financial-summary-bar";
import { formatCurrency } from "@/lib/utils";
import { JournalStatusChip } from "./journal-status-chip";
import { JournalReferenceLink } from "./journal-reference-link";

type Props = {
  recentJournal: JournalListItem[];
  draftExpenseCount: number;
  trialBalanced?: boolean;
  financialSummary?: FinancialSummary;
  financialSummaryLoading?: boolean;
  onGoTab: (tab: string) => void;
  onNewExpense?: () => void;
};

export function AccountingOverviewTab({
  recentJournal,
  draftExpenseCount,
  trialBalanced,
  financialSummary,
  financialSummaryLoading,
  onGoTab,
  onNewExpense,
}: Props) {
  const cols: ColumnDef<JournalListItem>[] = [
    {
      id: "num",
      header: "رقم القيد",
      cell: (r) => (
        <Link href={`/accounting/journal/${r.id}`} className="text-primary font-medium hover:underline">
          {r.entryNumber}
        </Link>
      ),
    },
    { id: "date", header: "التاريخ", cell: (r) => r.entryDate },
    {
      id: "ref",
      header: "المصدر",
      cell: (r) => <JournalReferenceLink referenceType={r.referenceType} referenceId={r.referenceId} />,
    },
    {
      id: "st",
      header: "الحالة",
      cell: (r) => <JournalStatusChip status={r.status} />,
    },
    { id: "amt", header: "المبلغ", cell: (r) => formatCurrency(r.totalDebit) },
  ];

  return (
    <div className="space-y-4">
      <AccountingFinancialSummaryBar summary={financialSummary} loading={financialSummaryLoading} />

      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-5">
        <ContentCard className="p-4 flex flex-col gap-2">
          <div className="flex items-center gap-2 text-sm font-medium">
            <FileText className="size-4 text-blue-600" />
            قيود اليومية
          </div>
          <p className="text-xs text-muted-foreground">استعراض وترشيح القيود حسب الفترة والحالة</p>
          <Button size="sm" variant="outline" className="w-fit" onClick={() => onGoTab("journal")}>
            فتح القيود
            <ArrowLeft className="size-4 mr-1" />
          </Button>
        </ContentCard>
        <ContentCard className="p-4 flex flex-col gap-2">
          <div className="flex items-center gap-2 text-sm font-medium">
            <Receipt className="size-4 text-amber-600" />
            مصروفات مسودة
          </div>
          <p className="text-2xl font-bold tabular-nums">{draftExpenseCount}</p>
          <div className="flex flex-wrap gap-2">
            {onNewExpense && (
              <Button size="sm" className="w-fit" onClick={onNewExpense}>
                مصروف جديد
              </Button>
            )}
            <Button size="sm" variant="outline" className="w-fit" onClick={() => onGoTab("expenses")}>
              مراجعة المصروفات
              <ArrowLeft className="size-4 mr-1" />
            </Button>
          </div>
        </ContentCard>
        <ContentCard className="p-4 flex flex-col gap-2">
          <div className="flex items-center gap-2 text-sm font-medium">
            <Scale className="size-4 text-violet-600" />
            ميزان المراجعة
          </div>
          <p className="text-sm">
            {trialBalanced === undefined
              ? "—"
              : trialBalanced
                ? "الميزان متوازن (مدين = دائن)"
                : "يوجد فرق — راجع الترحيلات"}
          </p>
          <Button size="sm" variant="outline" className="w-fit" onClick={() => onGoTab("trial")}>
            عرض الميزان
            <ArrowLeft className="size-4 mr-1" />
          </Button>
        </ContentCard>
        <ContentCard className="p-4 flex flex-col gap-2">
          <div className="flex items-center gap-2 text-sm font-medium">
            <BookMarked className="size-4 text-violet-600" />
            دفتر الأستاذ
          </div>
          <p className="text-xs text-muted-foreground">حركة الحسابات حسب الفترة</p>
          <Button size="sm" variant="outline" className="w-fit" onClick={() => onGoTab("ledger")}>
            عرض الدفتر
            <ArrowLeft className="size-4 mr-1" />
          </Button>
        </ContentCard>
        <ContentCard className="p-4 flex flex-col gap-2">
          <div className="flex items-center gap-2 text-sm font-medium">
            <TrendingUp className="size-4 text-emerald-600" />
            قائمة الدخل
          </div>
          <p className="text-xs text-muted-foreground">إيرادات ومصروفات وتكلفة البضاعة للفترة المحددة</p>
          <Button size="sm" variant="outline" className="w-fit" onClick={() => onGoTab("pl")}>
            عرض القائمة
            <ArrowLeft className="size-4 mr-1" />
          </Button>
        </ContentCard>
        <ContentCard className="p-4 flex flex-col gap-2">
          <div className="flex items-center gap-2 text-sm font-medium">
            <TrendingUp className="size-4 text-slate-600" />
            قواعد الترحيل
          </div>
          <p className="text-xs text-muted-foreground">ربط المستندات بحسابات الدفتر</p>
          <Button size="sm" variant="outline" className="w-fit" onClick={() => onGoTab("posting")}>
            عرض القواعد
            <ArrowLeft className="size-4 mr-1" />
          </Button>
        </ContentCard>
        <ContentCard className="p-4 flex flex-col gap-2">
          <div className="flex items-center gap-2 text-sm font-medium">
            <Scale className="size-4 text-indigo-600" />
            الفترات المالية
          </div>
          <p className="text-xs text-muted-foreground">فتح وإقفال الفترات قبل الترحيل</p>
          <Button size="sm" variant="outline" className="w-fit" onClick={() => onGoTab("fiscal")}>
            إدارة الفترات
            <ArrowLeft className="size-4 mr-1" />
          </Button>
        </ContentCard>
      </div>

      <ContentCard title="آخر قيود اليومية">
        <DataTable
          columns={cols}
          data={recentJournal}
          getRowId={(r) => r.id}
          emptyState={<EmptyState title="لا توجد قيود في الفترة" icon={FileText} />}
        />
        <div className="mt-3 flex justify-end">
          <Button variant="link" size="sm" onClick={() => onGoTab("journal")}>
            عرض كل القيود
          </Button>
        </div>
      </ContentCard>
    </div>
  );
}
