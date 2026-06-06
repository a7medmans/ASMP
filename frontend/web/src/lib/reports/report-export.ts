import type { ReportFilters } from "@/lib/api/reports";
import { reportsApi } from "@/lib/api/reports";
import { useAuthStore } from "@/store/auth-store";

export type CsvColumn<T> = {
  header: string;
  cell: (row: T) => string | number;
};

function filenameFromContentDisposition(header: string | null): string | null {
  if (!header) return null;
  const utf8 = /filename\*=UTF-8''([^;]+)/i.exec(header);
  if (utf8?.[1]) return decodeURIComponent(utf8[1].trim());
  const plain = /filename="?([^";]+)"?/i.exec(header);
  return plain?.[1]?.trim() ?? null;
}

function normalizeDownloadFilename(
  fallback: string,
  contentType: string,
  disposition: string | null,
): string {
  const fromHeader = filenameFromContentDisposition(disposition);
  if (fromHeader) return fromHeader;

  const ct = contentType.toLowerCase();
  if (ct.includes("spreadsheetml") || ct.includes("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"))
    return fallback.replace(/\.csv$/i, ".xlsx");
  if (ct.includes("text/html"))
    return fallback.replace(/\.(csv|xlsx|pdf)$/i, ".html");
  if (ct.includes("application/pdf"))
    return fallback.replace(/\.(html|xlsx)$/i, ".pdf");
  if (ct.includes("text/csv"))
    return fallback.endsWith(".csv") ? fallback : `${fallback.replace(/\.xlsx$/i, "")}.csv`;
  return fallback;
}

async function readApiErrorMessage(res: Response): Promise<string> {
  const ct = res.headers.get("content-type") ?? "";
  if (!ct.includes("application/json")) return "فشل التحميل";
  const err = (await res.json().catch(() => null)) as { message?: string; title?: string } | null;
  return err?.message ?? err?.title ?? "فشل التحميل";
}

export async function downloadReportWithAuth(url: string, filename: string) {
  const token = useAuthStore.getState().accessToken;
  const res = await fetch(url, { headers: token ? { Authorization: `Bearer ${token}` } : {} });
  const contentType = res.headers.get("content-type") ?? "";
  if (!res.ok) {
    if (res.status === 404) {
      throw new Error("مسار التصدير غير موجود — حدّث الصفحة أو أعد تشغيل خادم API");
    }
    if (res.status === 401) {
      throw new Error("انتهت الجلسة — سجّل الدخول مجدداً");
    }
    throw new Error(await readApiErrorMessage(res));
  }

  if (contentType.includes("application/json")) {
    const err = (await res.json().catch(() => null)) as { message?: string } | null;
    throw new Error(err?.message ?? "فشل التحميل");
  }

  const wantsXlsx = filename.toLowerCase().endsWith(".xlsx");
  if (wantsXlsx && (contentType.includes("text/csv") || contentType.includes("text/plain"))) {
    throw new Error("الخادم أرسل CSV بدلاً من Excel — أعد تشغيل خادم API ثم حاول مجدداً");
  }

  const buffer = await res.arrayBuffer();
  const bytes = new Uint8Array(buffer);

  // xlsx = ZIP (PK..)
  if (wantsXlsx && bytes.length >= 2 && bytes[0] === 0xef && bytes[1] === 0xbb) {
    throw new Error("الخادم أرسل CSV بدلاً من Excel — أعد تشغيل خادم API ثم حاول مجدداً");
  }
  if (wantsXlsx && bytes.length >= 2 && bytes[0] !== 0x50 && bytes[1] !== 0x4b) {
    const preview = new TextDecoder().decode(bytes.slice(0, 120));
    if (preview.includes("تقرير المبيعات") && preview.includes(","))
      throw new Error("الخادم أرسل ملفاً قديماً بصيغة جدول نصي — أعد تشغيل الخادم ثم صدّر مرة أخرى");
    if (preview.trimStart().startsWith("{"))
      throw new Error("استجابة غير صالحة من الخادم — تحقق من تسجيل الدخول أو اتصال الخادم");
  }

  const wantsHtml = filename.toLowerCase().endsWith(".html");
  if (wantsHtml && bytes.length >= 2 && bytes[0] === 0x50 && bytes[1] === 0x4b) {
    throw new Error(
      "الخادم أرسل Excel بدلاً من ملف الطباعة. أعد تشغيل خادم API ثم حاول مجدداً.",
    );
  }
  if (
    wantsHtml &&
    (contentType.includes("spreadsheetml") ||
      contentType.includes("openxmlformats-officedocument.spreadsheetml.sheet"))
  ) {
    throw new Error(
      "الخادم أرسل Excel بدلاً من ملف الطباعة. أعد تشغيل خادم API ثم حاول مجدداً.",
    );
  }

  const downloadName = normalizeDownloadFilename(
    filename,
    contentType,
    res.headers.get("content-disposition"),
  );
  const blob = new Blob([buffer], { type: contentType || undefined });
  const a = document.createElement("a");
  a.href = URL.createObjectURL(blob);
  a.download = downloadName;
  a.click();
  URL.revokeObjectURL(a.href);
}

export function buildSalesExportUrl(params: ReportFilters, format: "csv" | "pdf" | "xlsx") {
  return reportsApi.exportSalesUrl({ ...params, format: format === "xlsx" ? "xlsx" : format });
}

export function buildPurchasesExportUrl(params: ReportFilters, format: "csv" | "pdf" | "xlsx") {
  return reportsApi.exportPurchasesUrl({ ...params, format: format === "xlsx" ? "xlsx" : format });
}

export function buildInventoryExportUrl(params: ReportFilters, format: "csv" | "pdf" | "xlsx") {
  return reportsApi.exportInventoryUrl({ ...params, format: format === "xlsx" ? "xlsx" : format });
}

export function buildFinancialExportUrl(params: ReportFilters, format: "pdf" | "xlsx") {
  return reportsApi.exportFinancialUrl({ ...params, format });
}

export function buildProductExportUrl(
  productId: number,
  params: ReportFilters,
  format: "pdf" | "xlsx" = "xlsx",
) {
  return reportsApi.exportProductUrl(productId, { ...params, format });
}

/** تصدير جدول من المتصفح (للتفاصيل التي لا تُصدَّر من الـ API بعد) */
export function downloadTableCsv<T>(filename: string, columns: CsvColumn<T>[], rows: T[]) {
  const escape = (v: string | number) => {
    const s = String(v);
    return s.includes(",") || s.includes('"') ? `"${s.replace(/"/g, '""')}"` : s;
  };
  const lines = [
    "\uFEFF" + columns.map((c) => escape(c.header)).join(","),
    ...rows.map((row) => columns.map((c) => escape(c.cell(row))).join(",")),
  ];
  const blob = new Blob([lines.join("\n")], { type: "text/csv;charset=utf-8" });
  const a = document.createElement("a");
  a.href = URL.createObjectURL(blob);
  a.download = filename.endsWith(".csv") ? filename : `${filename}.csv`;
  a.click();
  URL.revokeObjectURL(a.href);
}
