"use client";

import { useState } from "react";
import { FileSpreadsheet, FileText } from "lucide-react";
import { Button } from "@/components/ui/button";
import { toast } from "sonner";
import { salesApi } from "@/lib/api/sales";
import { downloadWithAuth } from "@/lib/download-with-auth";

type Props = {
  params: Record<string, string | number | boolean | undefined>;
  disabled?: boolean;
  totalItems?: number;
};

export function SalesPaymentExport({ params, disabled, totalItems }: Props) {
  const [loading, setLoading] = useState<"csv" | "pdf" | null>(null);

  const exportFile = async (format: "csv" | "pdf") => {
    if (disabled || totalItems === 0) {
      toast.error("لا توجد مدفوعات للتصدير");
      return;
    }
    setLoading(format);
    try {
      const url = salesApi.exportPaymentsUrl({ ...params, format });
      const ext = format === "pdf" ? "html" : "csv";
      await downloadWithAuth(url, `sales-payments.${ext}`);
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
        onClick={() => exportFile("csv")}
      >
        <FileSpreadsheet className="h-4 w-4 ml-1" />
        {loading === "csv" ? "جارٍ..." : "Excel"}
      </Button>
      <Button
        type="button"
        size="sm"
        variant="outline"
        disabled={disabled || loading != null}
        onClick={() => exportFile("pdf")}
      >
        <FileText className="h-4 w-4 ml-1" />
        {loading === "pdf" ? "جارٍ..." : "PDF"}
      </Button>
    </div>
  );
}
