"use client";

import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { BookMarked, FileSpreadsheet, FileText } from "lucide-react";
import {
  ContentCard,
  DataTable,
  EmptyState,
  FilterBar,
  toast,
  type ColumnDef,
} from "@/components/shared";
import { Button } from "@/components/ui/button";
import { accountingApi, type GlAccountMovement } from "@/lib/api/accounting";
import { queryKeys } from "@/lib/query/keys";
import { formatCurrency } from "@/lib/utils";
import { accountTypeLabels } from "@/lib/accounting/labels";
import { AccountLookup } from "./account-lookup";
import type { AccountListItem } from "@/lib/api/accounting";
import { downloadGeneralLedgerExcel, downloadGeneralLedgerPrintHtml } from "@/lib/accounting/accounting-export";

type Props = {
  dateFrom: string;
  dateTo: string;
  initialAccountId?: number;
};

export function AccountingLedgerTab({ dateFrom, dateTo, initialAccountId }: Props) {
  const [accountId, setAccountId] = useState<number | undefined>(initialAccountId);
  const [accountLabel, setAccountLabel] = useState("");
  const [lookup, setLookup] = useState("");
  const [exporting, setExporting] = useState<"xlsx" | "pdf" | null>(null);

  const { data, isLoading, isError, error, refetch } = useQuery({
    queryKey: queryKeys.accounting.generalLedger({ from: dateFrom, to: dateTo, accountId }),
    queryFn: () => accountingApi.reports.generalLedger({ from: dateFrom, to: dateTo, accountId }),
    enabled: !!dateFrom && !!dateTo,
  });

  const cols: ColumnDef<GlAccountMovement>[] = [
    { id: "code", header: "الرمز", cell: (r) => r.accountCode },
    { id: "name", header: "الحساب", cell: (r) => r.accountName },
    {
      id: "type",
      header: "النوع",
      cell: (r) => accountTypeLabels[r.accountTypeId] ?? "—",
    },
    { id: "pd", header: "حركة مدين", cell: (r) => formatCurrency(r.periodDebit) },
    { id: "pc", header: "حركة دائن", cell: (r) => formatCurrency(r.periodCredit) },
    { id: "bal", header: "صافي الرصيد", cell: (r) => formatCurrency(r.balance) },
  ];

  const exportLedger = async (format: "xlsx" | "pdf") => {
    if (!dateFrom || !dateTo) {
      toast.error("حدّد فترة التقرير");
      return;
    }
    setExporting(format);
    try {
      const params = { from: dateFrom, to: dateTo, accountId };
      if (format === "pdf") {
        await downloadGeneralLedgerPrintHtml(params);
        toast.success("تم تحميل ملف الطباعة");
      } else {
        await downloadGeneralLedgerExcel(params);
        toast.success("تم تصدير دفتر الأستاذ (Excel)");
      }
    } catch (e) {
      toast.error(e instanceof Error ? e.message : "فشل التصدير");
    } finally {
      setExporting(null);
    }
  };

  return (
    <div className="space-y-4">
      <FilterBar>
        <div className="flex-1 max-w-md space-y-1">
          <p className="text-xs text-muted-foreground">تصفية بحساب (اختياري)</p>
          {accountId ? (
            <div className="flex items-center gap-2">
              <span className="text-sm font-medium truncate">{accountLabel || `حساب #${accountId}`}</span>
              <Button
                size="sm"
                variant="outline"
                onClick={() => {
                  setAccountId(undefined);
                  setAccountLabel("");
                }}
              >
                عرض الكل
              </Button>
            </div>
          ) : (
            <AccountLookup
              value={lookup}
              onChange={setLookup}
              onSelect={(a: AccountListItem) => {
                setAccountId(a.id);
                setAccountLabel(`${a.accountCode} — ${a.nameAr ?? a.name}`);
                setLookup("");
              }}
            />
          )}
        </div>
        <Button
          size="sm"
          variant="outline"
          onClick={() => void exportLedger("xlsx")}
          disabled={exporting != null || !dateFrom || !dateTo}
        >
          <FileSpreadsheet className="size-4 ml-1" />
          {exporting === "xlsx" ? "جاري التصدير…" : "تصدير دفتر الأستاذ EXCEL"}
        </Button>
        <Button
          size="sm"
          variant="outline"
          onClick={() => void exportLedger("pdf")}
          disabled={exporting != null || !dateFrom || !dateTo}
        >
          <FileText className="size-4 ml-1" />
          {exporting === "pdf" ? "جاري التصدير…" : "تصدير للطباعة — دفتر الأستاذ"}
        </Button>
      </FilterBar>

      <p className="text-xs text-muted-foreground">
        ملخص حركة الحسابات المرحّلة من {data?.from ?? dateFrom} إلى {data?.to ?? dateTo}
        {accountId ? " — حساب محدّد" : ""}
      </p>

      <ContentCard>
        {isError ? (
          <EmptyState
            title="تعذّر تحميل دفتر الأستاذ"
            description={error instanceof Error ? error.message : "خطأ من الخادم"}
            icon={BookMarked}
            action={{ label: "إعادة المحاولة", onClick: () => void refetch() }}
          />
        ) : (
          <DataTable
            columns={cols}
            data={data?.accounts ?? []}
            getRowId={(r) => r.accountId}
            isLoading={isLoading}
            emptyState={
              <EmptyState
                title="لا حركات في الفترة"
                description="جرّب توسيع الفترة الزمنية أو إزالة تصفية الحساب"
                icon={BookMarked}
              />
            }
          />
        )}
      </ContentCard>
    </div>
  );
}
