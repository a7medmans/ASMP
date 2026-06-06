"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Settings2 } from "lucide-react";
import { ContentCard, DataTable, EmptyState, toast, type ColumnDef } from "@/components/shared";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { accountingApi, type PostingRuleListItem } from "@/lib/api/accounting";
import { accountingQueryKeys } from "@/lib/query/accounting-keys";
import { formatJournalReference, journalReferenceLabels, postingLineTypeLabels } from "@/lib/accounting/labels";

type Props = {
  canWrite: boolean;
};

export function AccountingPostingRulesTab({ canWrite }: Props) {
  const qc = useQueryClient();

  const { data: rules = [], isLoading } = useQuery({
    queryKey: accountingQueryKeys.postingRules,
    queryFn: () => accountingApi.postingRules.list(),
  });

  const toggleActive = useMutation({
    mutationFn: ({ id, isActive }: { id: number; isActive: boolean }) =>
      accountingApi.postingRules.update(id, { isActive }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: accountingQueryKeys.postingRules });
      toast.success("تم تحديث قاعدة الترحيل");
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const cols: ColumnDef<PostingRuleListItem>[] = [
    {
      id: "doc",
      header: "نوع المستند",
      cell: (r) =>
        journalReferenceLabels[r.documentType] ??
        formatJournalReference(r.documentType, null),
    },
    {
      id: "line",
      header: "نوع السطر",
      cell: (r) => (r.lineType ? postingLineTypeLabels[r.lineType] ?? r.lineType : "—"),
    },
    {
      id: "debit",
      header: "مدين",
      cell: (r) =>
        r.debitAccountCode ? (
          <span className="text-sm">
            <span className="text-muted-foreground">{r.debitAccountCode}</span> {r.debitAccountName}
          </span>
        ) : (
          "—"
        ),
    },
    {
      id: "credit",
      header: "دائن",
      cell: (r) =>
        r.creditAccountCode ? (
          <span className="text-sm">
            <span className="text-muted-foreground">{r.creditAccountCode}</span> {r.creditAccountName}
          </span>
        ) : (
          "—"
        ),
    },
    { id: "desc", header: "الوصف", cell: (r) => r.description },
    {
      id: "active",
      header: "الحالة",
      cell: (r) =>
        canWrite ? (
          <Button
            size="sm"
            variant={r.isActive ? "default" : "outline"}
            disabled={toggleActive.isPending}
            onClick={() => toggleActive.mutate({ id: r.id, isActive: !r.isActive })}
          >
            {r.isActive ? "نشط" : "معطّل"}
          </Button>
        ) : (
          <Badge variant={r.isActive ? "default" : "secondary"}>{r.isActive ? "نشط" : "معطّل"}</Badge>
        ),
    },
  ];

  return (
    <ContentCard title="قواعد الترحيل التلقائي">
      <p className="text-xs text-muted-foreground mb-4 px-1">
        تربط أنواع المستندات (مبيعات، مشتريات، تحصيل…) بحسابات الدفتر عند ترحيل القيود. تعطيل قاعدة يمنع
        إنشاء قيود جديدة من هذا النوع.
      </p>
      <DataTable
        columns={cols}
        data={rules}
        getRowId={(r) => r.id}
        isLoading={isLoading}
        emptyState={<EmptyState title="لا توجد قواعد ترحيل" icon={Settings2} />}
      />
    </ContentCard>
  );
}
