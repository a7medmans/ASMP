"use client";

import { useState } from "react";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { FileText, Download } from "lucide-react";
import {
  ContentCard,
  DataTable,
  DataTablePagination,
  EmptyState,
  FilterBar,
  SearchInput,
  SelectFilter,
  type ColumnDef,
} from "@/components/shared";
import { Button } from "@/components/ui/button";
import { accountingApi, type JournalListItem } from "@/lib/api/accounting";
import { queryKeys } from "@/lib/query/keys";
import { formatCurrency } from "@/lib/utils";
import { useDebounce } from "@/hooks/use-debounce";
import { JournalStatusChip } from "./journal-status-chip";
import { JournalReferenceLink } from "./journal-reference-link";
import { journalStatusLabels } from "@/lib/accounting/labels";
import { toast } from "@/components/shared";

const journalStatusFilterOptions = [
  { value: "1", label: "مسودة" },
  { value: "2", label: "مرحّل" },
  { value: "3", label: "ملغى" },
];

type Props = {
  dateFrom: string;
  dateTo: string;
  statusFilter: string;
  onStatusFilterChange: (v: string) => void;
};

export function AccountingJournalTab({
  dateFrom,
  dateTo,
  statusFilter,
  onStatusFilterChange,
}: Props) {
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const debouncedSearch = useDebounce(search);
  const statusParam = statusFilter !== "all" ? Number(statusFilter) : undefined;

  const { data, isLoading } = useQuery({
    queryKey: queryKeys.accounting.journal({
      page,
      from: dateFrom,
      to: dateTo,
      status: statusParam,
      search: debouncedSearch || undefined,
    }),
    queryFn: () =>
      accountingApi.journal.list({
        page,
        from: dateFrom,
        to: dateTo,
        status: statusParam,
        search: debouncedSearch || undefined,
      }),
    enabled: !!dateFrom && !!dateTo,
  });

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
    { id: "desc", header: "البيان", cell: (r) => r.description },
    {
      id: "ref",
      header: "مصدر القيد",
      cell: (r) => <JournalReferenceLink referenceType={r.referenceType} referenceId={r.referenceId} />,
    },
    {
      id: "st",
      header: "الحالة",
      cell: (r) => <JournalStatusChip status={r.status} />,
    },
    { id: "dr", header: "مدين", cell: (r) => formatCurrency(r.totalDebit) },
    { id: "cr", header: "دائن", cell: (r) => formatCurrency(r.totalCredit) },
  ];

  const [exporting, setExporting] = useState(false);

  const handleExportJournal = async () => {
    if (!dateFrom || !dateTo) return;
    setExporting(true);
    try {
      const { downloadJournalAuditExcel } = await import("@/lib/accounting/accounting-export");
      await downloadJournalAuditExcel({
        from: dateFrom,
        to: dateTo,
        status: statusParam,
        search: debouncedSearch || undefined,
      });
      toast.success("تم تصدير تقرير المراجعة (Excel)");
    } catch (e) {
      toast.error(e instanceof Error ? e.message : "فشل التصدير");
    } finally {
      setExporting(false);
    }
  };

  return (
    <div className="space-y-4">
      <FilterBar>
        <SearchInput
          value={search}
          onChange={(v) => {
            setSearch(v);
            setPage(1);
          }}
          placeholder="بحث برقم القيد أو البيان..."
          className="max-w-sm"
        />
        <SelectFilter
          label="حالة القيد"
          value={statusFilter}
          onChange={(v) => {
            onStatusFilterChange(v);
            setPage(1);
          }}
          options={journalStatusFilterOptions}
        />
        <Button size="sm" variant="outline" onClick={() => void handleExportJournal()} disabled={exporting}>
          <Download className="size-4 ml-1" />
          {exporting ? "جاري التصدير…" : "تصدير تقرير المراجعة (Excel)"}
        </Button>
      </FilterBar>

      <ContentCard>
        <DataTable
          columns={cols}
          data={data?.items ?? []}
          getRowId={(r) => r.id}
          isLoading={isLoading}
          emptyState={<EmptyState title="لا توجد قيود في هذه الفترة" icon={FileText} />}
        />
        {data && (
          <DataTablePagination
            pagination={{
              page: data.page,
              pageSize: 20,
              totalItems: data.totalItems,
              totalPages: data.totalPages,
              hasNext: data.page < data.totalPages,
              hasPrevious: data.page > 1,
            }}
            onPageChange={setPage}
            itemLabel="قيد"
          />
        )}
      </ContentCard>
    </div>
  );
}
