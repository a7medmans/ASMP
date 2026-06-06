"use client";

import { DataTable, EmptyState, type ColumnDef } from "@/components/shared";
import { ReportPanel } from "@/components/reports/report-panel";
import { downloadTableCsv, type CsvColumn } from "@/lib/reports/report-export";
import type { LucideIcon } from "lucide-react";
import { BarChart3 } from "lucide-react";

type Props<T> = {
  title: string;
  description?: string;
  columns: ColumnDef<T>[];
  rows: T[];
  getRowId: (row: T, index?: number) => string | number;
  csvColumns: CsvColumn<T>[];
  csvFilename: string;
  /** يستبدل التصدير الافتراضي من المتصفح (مثلاً تصدير API كامل) */
  onExportCsv?: () => void;
  emptyTitle?: string;
  emptyIcon?: LucideIcon;
};

/** جدول تفصيلي مع تصدير CSV من المتصفح */
export function ReportDataTable<T>({
  title,
  description,
  columns,
  rows,
  getRowId,
  csvColumns,
  csvFilename,
  onExportCsv,
  emptyTitle = "لا بيانات",
  emptyIcon: EmptyIcon = BarChart3,
}: Props<T>) {
  const handleExport =
    rows.length > 0
      ? onExportCsv ?? (() => downloadTableCsv(csvFilename, csvColumns, rows))
      : undefined;

  return (
    <ReportPanel title={title} description={description} onExportCsv={handleExport}>
      <DataTable
        columns={columns}
        data={rows}
        getRowId={getRowId}
        emptyState={<EmptyState title={emptyTitle} icon={EmptyIcon} />}
      />
    </ReportPanel>
  );
}
