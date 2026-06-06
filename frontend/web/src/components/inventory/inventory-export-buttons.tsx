"use client";

import { useState } from "react";
import { FileSpreadsheet } from "lucide-react";
import { Button } from "@/components/ui/button";
import { toast } from "@/components/shared";
import { inventoryApi } from "@/lib/api/inventory";
import { downloadWithAuth } from "@/lib/download-with-auth";

type ExportParams = Record<string, string | number | boolean | undefined>;

type Props = {
  kind: "stock" | "ledger";
  params: ExportParams;
  disabled?: boolean;
  totalItems?: number;
};

export function InventoryExportButtons({ kind, params, disabled, totalItems }: Props) {
  const [loading, setLoading] = useState(false);

  const exportFile = async () => {
    if (disabled || totalItems === 0) {
      toast.error(kind === "stock" ? "لا أرصدة للتصدير" : "لا حركات للتصدير");
      return;
    }
    setLoading(true);
    try {
      const url =
        kind === "stock"
          ? inventoryApi.exportStockUrl(params)
          : inventoryApi.exportLedgerUrl(params);
      const stamp = new Date().toISOString().slice(0, 10);
      await downloadWithAuth(url, `inventory-${kind}-${stamp}.csv`);
      toast.success("تم تصدير Excel (CSV)");
    } catch (e) {
      toast.error(e instanceof Error ? e.message : "فشل التصدير");
    } finally {
      setLoading(false);
    }
  };

  return (
    <Button type="button" size="sm" variant="outline" disabled={disabled || loading} onClick={exportFile}>
      <FileSpreadsheet className="h-4 w-4 ml-1" />
      {loading ? "جارٍ التصدير..." : "Excel"}
    </Button>
  );
}
