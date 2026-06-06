"use client";

import Link from "next/link";
import { useQueries } from "@tanstack/react-query";
import { BookOpen, ExternalLink } from "lucide-react";
import { Button } from "@/components/ui/button";
import { ContentCard, LoadingState } from "@/components/shared";
import { accountingApi } from "@/lib/api/accounting";
import type { PurchaseInvoiceDetail } from "@/lib/api/purchases";
import { formatCurrency, formatDate } from "@/lib/utils";
import {
  listPurchaseJournalActivities,
  summarizeJournalEntry,
} from "@/lib/purchases/purchase-journal-display";
import { queryKeys } from "@/lib/query/keys";

type Props = {
  invoice: PurchaseInvoiceDetail;
};

function JournalLinesTable({
  lines,
  totalDebit,
  totalCredit,
}: {
  lines: { lineKey: string; accountCode: string; accountName: string; debitAmount: number; creditAmount: number }[];
  totalDebit: number;
  totalCredit: number;
}) {
  return (
    <div className="overflow-x-auto">
      <table className="w-full table-fixed border-collapse text-sm min-w-[480px]">
        <colgroup>
          <col className="w-[50%]" />
          <col className="w-[25%]" />
          <col className="w-[25%]" />
        </colgroup>
        <thead>
          <tr className="border-b bg-muted/40 text-muted-foreground text-xs">
            <th className="text-start py-2.5 px-4 font-medium">الحساب</th>
            <th className="text-end py-2.5 px-3 font-medium">مدين</th>
            <th className="text-end py-2.5 px-4 font-medium">دائن</th>
          </tr>
        </thead>
        <tbody>
          {lines.map((line) => (
            <tr key={line.lineKey} className="border-b last:border-0 hover:bg-muted/20">
              <td className="py-2.5 px-4 text-start align-middle">
                <span className="font-mono text-xs text-muted-foreground" dir="ltr">
                  {line.accountCode}
                </span>
                <span className="mx-1.5">—</span>
                <span>{line.accountName}</span>
              </td>
              <td className="py-2.5 px-3 text-end align-middle tabular-nums whitespace-nowrap">
                {line.debitAmount > 0 ? formatCurrency(line.debitAmount) : "—"}
              </td>
              <td className="py-2.5 px-4 text-end align-middle tabular-nums whitespace-nowrap">
                {line.creditAmount > 0 ? formatCurrency(line.creditAmount) : "—"}
              </td>
            </tr>
          ))}
        </tbody>
        <tfoot>
          <tr className="border-t bg-muted/20 font-medium">
            <td className="py-2.5 px-4 text-start">الإجمالي</td>
            <td className="py-2.5 px-3 text-end tabular-nums">{formatCurrency(totalDebit)}</td>
            <td className="py-2.5 px-4 text-end tabular-nums">{formatCurrency(totalCredit)}</td>
          </tr>
        </tfoot>
      </table>
    </div>
  );
}

export function PurchaseInvoiceJournalTab({ invoice }: Props) {
  const isDraft = invoice.status === 1;
  const activities = listPurchaseJournalActivities(invoice);
  const supplierCredit = invoice.supplierCreditAmount ?? 0;

  const journalQueries = useQueries({
    queries: activities.map((a) => ({
      queryKey: queryKeys.accounting.journalDetail(a.journalEntryId),
      queryFn: () => accountingApi.journal.get(a.journalEntryId),
    })),
  });

  if (isDraft) {
    return (
      <ContentCard title="القيد المحاسبي">
        <div className="p-6 text-center space-y-2">
          <BookOpen className="size-10 mx-auto text-muted-foreground/40" />
          <p className="text-sm font-medium">لم يُنشأ القيد بعد</p>
          <p className="text-xs text-muted-foreground max-w-lg mx-auto">
            تُسجَّل القيود تلقائياً عند ترحيل الفاتورة، الدفع، والمرتجع.
          </p>
        </div>
      </ContentCard>
    );
  }

  if (activities.length === 0) {
    return (
      <ContentCard title="القيد المحاسبي">
        <p className="text-sm text-muted-foreground p-4">لا توجد قيود محاسبية مرتبطة بهذه الفاتورة.</p>
      </ContentCard>
    );
  }

  const isLoading = journalQueries.some((q) => q.isLoading);

  return (
    <div className="space-y-4">
      <div className="rounded-lg border bg-muted/30 px-4 py-3 text-sm text-muted-foreground space-y-2">
        <p>
          <span className="font-medium text-foreground">دورة محاسبية الفاتورة:</span>{" "}
          ترحيل الفاتورة (مخزون + ذمة مورد) ← الدفع (تخفيض الذمة + صندوق) ← المرتجع (عكس المخزون والذمة).
        </p>
        {supplierCredit > 0.01 && (
          <p className="text-emerald-800 dark:text-emerald-300 bg-emerald-50 dark:bg-emerald-950/30 rounded-md px-3 py-2">
            بعد المرتجع الكامل مع وجود دفعة سابقة ({formatCurrency(invoice.paidAmount)})، يتكوّن{" "}
            <strong>رصيد مسترد {formatCurrency(supplierCredit)}</strong> — مستحق من المورد (استرداد نقدي أو
            خصم من فاتورة لاحقة).
          </p>
        )}
        <p className="text-xs">
          تُعرض بنود كل قيد بصورة مجمّعة: كل حساب يظهر مرة واحدة بصافي المدين والدائن.
        </p>
      </div>

      {isLoading ? (
        <LoadingState label="جارٍ تحميل القيود..." />
      ) : (
        <div className="space-y-4">
          {activities.map((activity, index) => {
            const entry = journalQueries[index]?.data;
            if (!entry) return null;
            const summary = summarizeJournalEntry(entry);

            return (
              <ContentCard key={activity.key} title={activity.label} noPadding>
                <div className="px-4 py-3 border-b bg-muted/20 flex flex-wrap items-center justify-between gap-2 text-sm">
                  <div>
                    <p className="font-medium">{entry.entryNumber}</p>
                    <p className="text-xs text-muted-foreground">
                      {formatDate(entry.entryDate)} · {entry.description}
                      {activity.reference && <> · {activity.reference}</>}
                    </p>
                  </div>
                  <Button variant="outline" size="sm" asChild>
                    <Link href={`/accounting/journal/${entry.id}`}>
                      <ExternalLink className="size-3.5 ml-1" />
                      فتح في المحاسبة
                    </Link>
                  </Button>
                </div>
                <JournalLinesTable
                  lines={summary.lines}
                  totalDebit={summary.totalDebit}
                  totalCredit={summary.totalCredit}
                />
              </ContentCard>
            );
          })}
        </div>
      )}
    </div>
  );
}
