"use client";

import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { CalendarRange, Lock } from "lucide-react";
import { ContentCard, DataTable, EmptyState, toast, type ColumnDef } from "@/components/shared";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { ApiError } from "@/lib/api/client";
import { accountingApi, type FiscalPeriod } from "@/lib/api/accounting";
import { accountingQueryKeys } from "@/lib/query/accounting-keys";
import { fiscalPeriodStatusLabels } from "@/lib/accounting/labels";
import { todayIso } from "@/lib/accounting/date-presets";

type Props = {
  canWrite: boolean;
};

export function AccountingFiscalPeriodsTab({ canWrite }: Props) {
  const qc = useQueryClient();
  const monthStart = todayIso().slice(0, 8) + "01";
  const [name, setName] = useState(`فترة ${monthStart.slice(0, 7)}`);
  const [startDate, setStartDate] = useState(monthStart);
  const [endDate, setEndDate] = useState(todayIso());

  const { data: periods = [], isLoading } = useQuery({
    queryKey: accountingQueryKeys.fiscalPeriods(),
    queryFn: () => accountingApi.fiscalPeriods.list(),
  });

  const createPeriod = useMutation({
    mutationFn: () => accountingApi.fiscalPeriods.create({ name, startDate, endDate }),
    onSuccess: () => {
      toast.success("تم إنشاء الفترة المالية");
      qc.invalidateQueries({ queryKey: accountingQueryKeys.fiscalPeriods() });
    },
    onError: (e: Error) => toast.error(formatFiscalApiError(e)),
  });

  const closePeriod = useMutation({
    mutationFn: (id: number) => accountingApi.fiscalPeriods.close(id),
    onSuccess: () => {
      toast.success("تم إقفال الفترة — لن يُقبل ترحيل قيود بتواريخ ضمنها");
      qc.invalidateQueries({ queryKey: accountingQueryKeys.fiscalPeriods() });
    },
    onError: (e: Error) => toast.error(formatFiscalApiError(e)),
  });

  const cols: ColumnDef<FiscalPeriod>[] = [
    { id: "name", header: "الاسم", cell: (r) => r.name },
    { id: "from", header: "من", cell: (r) => r.startDate },
    { id: "to", header: "إلى", cell: (r) => r.endDate },
    {
      id: "st",
      header: "الحالة",
      cell: (r) => (
        <span className={r.status === 1 ? "text-emerald-600" : "text-muted-foreground"}>
          {fiscalPeriodStatusLabels[r.status] ?? "—"}
        </span>
      ),
    },
    {
      id: "act",
      header: "إجراء",
      cell: (r) =>
        r.status === 1 && canWrite ? (
          <Button
            size="sm"
            variant="outline"
            disabled={closePeriod.isPending}
            onClick={() => closePeriod.mutate(r.id)}
          >
            <Lock className="size-3.5 ml-1" />
            إقفال
          </Button>
        ) : r.closedAt ? (
          <span className="text-xs text-muted-foreground">أُغلقت {r.closedAt.slice(0, 10)}</span>
        ) : null,
    },
  ];

  const openCount = periods.filter((p) => p.status === 1).length;

  return (
    <div className="space-y-4">
      <ContentCard className="p-4">
        <p className="text-sm text-muted-foreground">
          الفترات المفتوحة: <strong>{openCount}</strong> — يجب أن يقع تاريخ أي قيد مرحّل ضمن فترة مفتوحة.
        </p>
      </ContentCard>

      {canWrite && (
        <ContentCard title="فترة مالية جديدة" className="p-4">
          <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4 items-end">
            <div className="space-y-1 sm:col-span-2">
              <Label className="text-xs">اسم الفترة</Label>
              <Input value={name} onChange={(e) => setName(e.target.value)} />
            </div>
            <div className="space-y-1">
              <Label className="text-xs">من تاريخ</Label>
              <Input type="date" value={startDate} onChange={(e) => setStartDate(e.target.value)} />
            </div>
            <div className="space-y-1">
              <Label className="text-xs">إلى تاريخ</Label>
              <Input type="date" value={endDate} onChange={(e) => setEndDate(e.target.value)} />
            </div>
          </div>
          <Button
            className="mt-3"
            disabled={createPeriod.isPending}
            onClick={() => createPeriod.mutate()}
          >
            إنشاء فترة
          </Button>
        </ContentCard>
      )}

      <ContentCard title="سجل الفترات">
        <DataTable
          columns={cols}
          data={periods}
          getRowId={(r) => r.id}
          isLoading={isLoading}
          emptyState={<EmptyState title="لا توجد فترات مالية" icon={CalendarRange} />}
        />
      </ContentCard>
    </div>
  );
}

function formatFiscalApiError(e: Error): string {
  if (e instanceof ApiError && e.status === 404) {
    return "مسار الفترات المالية غير متوفر — أوقف ASMP.Api ثم شغّله من جديد (dotnet run) بعد آخر تحديث للكود";
  }
  return e.message;
}
