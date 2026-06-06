/** تصدير CSV بترميز UTF-8 مع BOM لدعم Excel العربي */

function escapeCell(value: string | number): string {
  const s = String(value ?? "");
  if (/[",\n\r]/.test(s)) return `"${s.replace(/"/g, '""')}"`;
  return s;
}

export function downloadCsv(filename: string, headers: string[], rows: (string | number)[][]) {
  const bom = "\uFEFF";
  const lines = [
    headers.map(escapeCell).join(","),
    ...rows.map((r) => r.map(escapeCell).join(",")),
  ];
  const blob = new Blob([bom + lines.join("\r\n")], { type: "text/csv;charset=utf-8" });
  triggerDownload(filename, blob);
}

/** صفوف كاملة بدون سطر عناوين منفصل (للتقارير متعددة الأقسام) */
export function downloadCsvRows(filename: string, rows: (string | number)[][]) {
  const bom = "\uFEFF";
  const lines = rows.map((r) => r.map(escapeCell).join(","));
  const blob = new Blob([bom + lines.join("\r\n")], { type: "text/csv;charset=utf-8" });
  triggerDownload(filename, blob);
}

function triggerDownload(filename: string, blob: Blob) {
  const url = URL.createObjectURL(blob);
  const a = document.createElement("a");
  a.href = url;
  a.download = filename;
  a.click();
  URL.revokeObjectURL(url);
}
