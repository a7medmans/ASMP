"use client";

import Link from "next/link";
import { useParams } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { ArrowRight, AlertTriangle, CheckCircle2 } from "lucide-react";
import { Button } from "@/components/ui/button";
import { ContentCard, LoadingState, PageShell } from "@/components/shared";
import { accountingApi } from "@/lib/api/accounting";
import { queryKeys } from "@/lib/query/keys";
import { formatCurrency, cn } from "@/lib/utils";
import { JournalStatusChip } from "@/components/accounting/journal-status-chip";
import { JournalReferenceLink } from "@/components/accounting/journal-reference-link";
import { getJournalReferenceRoute } from "@/lib/accounting/reference-routes";

export default function JournalDetailPage() {
  const id = Number(useParams().id);

  const { data: entry, isLoading, isError } = useQuery({
    queryKey: queryKeys.accounting.journalDetail(id),
    queryFn: () => accountingApi.journal.get(id),
    enabled: !Number.isNaN(id),
  });

  if (Number.isNaN(id)) {
    return (
      <div className="text-center py-12 text-muted-foreground">معرّف القيد غير صالح</div>
    );
  }
  if (isLoading) return <LoadingState label="جارٍ تحميل القيد..." />;
  if (isError || !entry) {
    return (
      <div className="text-center py-12">
        <p className="text-muted-foreground">القيد غير موجود أو لا تملك صلاحية العرض</p>
        <Button asChild variant="outline" className="mt-4">
          <Link href="/accounting?tab=journal">العودة إلى قيود اليومية</Link>
        </Button>
      </div>
    );
  }

  const balanced = Math.abs(entry.totalDebit - entry.totalCredit) <= 0.01;
  const sourceRoute = getJournalReferenceRoute(entry.referenceType, entry.referenceId);

  return (
    <PageShell
      title={`قيد يومية ${entry.entryNumber}`}
      description={entry.description}
      actions={
        <Button variant="ghost" size="icon" asChild>
          <Link href="/accounting?tab=journal" aria-label="العودة">
            <ArrowRight className="h-5 w-5" />
          </Link>
        </Button>
      }
    >
      <div className="flex flex-wrap items-center gap-3 text-sm">
        <JournalStatusChip status={entry.status} />
        <span className="text-muted-foreground">التاريخ: {entry.entryDate}</span>
        {entry.postedAt && (
          <span className="text-muted-foreground">تاريخ الترحيل: {entry.postedAt.slice(0, 10)}</span>
        )}
        <span>
          المصدر:{" "}
          <JournalReferenceLink
            referenceType={entry.referenceType}
            referenceId={entry.referenceId}
            className="inline"
          />
        </span>
        {sourceRoute && (
          <Button asChild size="sm" variant="link" className="h-auto p-0">
            <Link href={sourceRoute.href}>{sourceRoute.label}</Link>
          </Button>
        )}
      </div>

      <div
        className={cn(
          "flex items-center gap-2 rounded-lg border px-4 py-3 text-sm",
          balanced ? "border-emerald-200 bg-emerald-50 text-emerald-800 dark:bg-emerald-950/30" : "border-rose-200 bg-rose-50 text-rose-800 dark:bg-rose-950/30",
        )}
      >
        {balanced ? (
          <>
            <CheckCircle2 className="size-4 shrink-0" />
            القيد متوازن — إجمالي المدين يساوي إجمالي الدائن
          </>
        ) : (
          <>
            <AlertTriangle className="size-4 shrink-0" />
            تحذير: القيد غير متوازن — فرق{" "}
            {formatCurrency(Math.abs(entry.totalDebit - entry.totalCredit))}
          </>
        )}
      </div>

      <div className="grid md:grid-cols-2 gap-4">
        <ContentCard className="p-4">
          <p className="text-sm text-muted-foreground">إجمالي المدين</p>
          <p className="text-lg font-semibold tabular-nums">{formatCurrency(entry.totalDebit)}</p>
        </ContentCard>
        <ContentCard className="p-4">
          <p className="text-sm text-muted-foreground">إجمالي الدائن</p>
          <p className="text-lg font-semibold tabular-nums">{formatCurrency(entry.totalCredit)}</p>
        </ContentCard>
      </div>

      <ContentCard title="بنود القيد">
        <table className="w-full text-sm">
          <thead>
            <tr className="border-b text-muted-foreground">
              <th className="text-right py-2 font-medium">#</th>
              <th className="text-right py-2 font-medium">الحساب</th>
              <th className="text-right py-2 font-medium">البيان</th>
              <th className="text-right py-2 font-medium">مدين</th>
              <th className="text-right py-2 font-medium">دائن</th>
            </tr>
          </thead>
          <tbody>
            {entry.lines.map((l) => (
              <tr key={l.id} className="border-b border-border/50">
                <td className="py-2 text-muted-foreground">{l.lineNumber}</td>
                <td className="py-2">
                  <span className="text-muted-foreground">{l.accountCode}</span>
                  {" — "}
                  {l.accountName}
                </td>
                <td className="py-2 text-muted-foreground">{l.description ?? "—"}</td>
                <td className="py-2 tabular-nums">
                  {l.debitAmount > 0 ? formatCurrency(l.debitAmount) : "—"}
                </td>
                <td className="py-2 tabular-nums">
                  {l.creditAmount > 0 ? formatCurrency(l.creditAmount) : "—"}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </ContentCard>
    </PageShell>
  );
}
