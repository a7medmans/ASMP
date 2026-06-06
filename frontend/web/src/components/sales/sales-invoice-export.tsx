"use client";

import { useState } from "react";
import { FileSpreadsheet, FileText } from "lucide-react";
import { Button } from "@/components/ui/button";
import { toast } from "sonner";
import { salesApi } from "@/lib/api/sales";
import { downloadWithAuth } from "@/lib/download-with-auth";

type ExportParams = Record<string, string | number | boolean | undefined>;

type Props = {
  params: ExportParams;
  disabled?: boolean;
  totalItems?: number;
};

export function SalesInvoiceExport({ params, disabled, totalItems }: Props) {
  const [loading, setLoading] = useState<"xlsx" | "pdf" | null>(null);

  const exportFile = async (format: "xlsx" | "pdf") => {
    if (disabled || totalItems === 0) {
      toast.error("لا توجد فواتير للتصدير");
      return;
    }
    setLoading(format);
    try {
      const url = salesApi.exportInvoicesUrl({ ...params, format });
      const ext = format === "pdf" ? "html" : "xlsx";
      await downloadWithAuth(url, `sales-invoices.${ext}`);
      toast.success(format === "pdf" ? "تم تحميل ملف الطباعة" : "تم تصدير Excel");
    } catch (e) {
      toast.error(e instanceof Error ? e.message : "فشل التصدير");
    } finally {
      setLoading(null);
    }
  };

  return (
    <div className="flex flex-wrap gap-2">
      <Button
        type="button"
        size="sm"
        variant="outline"
        disabled={disabled || loading != null}
        onClick={() => exportFile("xlsx")}
      >
        <FileSpreadsheet className="h-4 w-4 ml-1" />
        {loading === "xlsx" ? "جارٍ التصدير..." : "Excel"}
      </Button>
      <Button
        type="button"
        size="sm"
        variant="outline"
        disabled={disabled || loading != null}
        onClick={() => exportFile("pdf")}
      >
        <FileText className="h-4 w-4 ml-1" />
        {loading === "pdf" ? "جارٍ التصدير..." : "PDF"}
      </Button>
    </div>
  );
}
