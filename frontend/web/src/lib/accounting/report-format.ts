/**
 * تنسيق مخرجات التقارير المحاسبية — معايير العرض والمراجعة.
 */

import type { JournalListItem } from "@/lib/api/accounting";
import { accountTypeLabels } from "@/lib/accounting/labels";

export const AMOUNT_TOLERANCE = 0.01;

export function roundAmount(n: number): number {
  return Math.round(n * 100) / 100;
}

export function isAmountBalanced(debit: number, credit: number): boolean {
  return Math.abs(debit - credit) <= AMOUNT_TOLERANCE;
}

export function toIsoDate(value: string | null | undefined): string {
  if (!value) return "";
  return value.length >= 10 ? value.slice(0, 10) : value;
}

export function toDateTimeDisplay(value: string | null | undefined): string {
  if (!value) return "";
  try {
    const d = new Date(value);
    if (Number.isNaN(d.getTime())) return toIsoDate(value);
    return d.toLocaleString("ar-SA", { dateStyle: "short", timeStyle: "short" });
  } catch {
    return value;
  }
}

export function compareAccountCode(a: string, b: string): number {
  return a.localeCompare(b, undefined, { numeric: true, sensitivity: "base" });
}

export function sortJournalHeaders(items: JournalListItem[]): JournalListItem[] {
  return [...items].sort((a, b) => {
    const byDate = a.entryDate.localeCompare(b.entryDate);
    if (byDate !== 0) return byDate;
    return compareAccountCode(a.entryNumber, b.entryNumber);
  });
}

/** ترتيب أنواع الحسابات في التقارير المجمّعة */
export const ACCOUNT_TYPE_REPORT_ORDER = [1, 2, 3, 4, 6, 5] as const;

export function financialStatementGroup(accountTypeId: number): string {
  if (accountTypeId <= 3) return "قائمة المركز المالي";
  return "قائمة الدخل";
}

export function accountTypeSectionLabel(accountTypeId: number): string {
  return accountTypeLabels[accountTypeId] ?? `نوع ${accountTypeId}`;
}

export function exportTimestamp(): string {
  return new Date().toLocaleString("ar-SA", { dateStyle: "medium", timeStyle: "short" });
}

/** طبيعة الرصيد الطبيعية للحساب */
export function normalBalanceLabel(accountTypeId: number): string {
  if (accountTypeId === 1 || accountTypeId === 5 || accountTypeId === 6) return "مدين";
  return "دائن";
}

/** جهة الرصيد الحالي */
export function balanceSideLabel(accountTypeId: number, balance: number): string {
  if (Math.abs(balance) < AMOUNT_TOLERANCE) return "متزن";
  const debitNatural = accountTypeId === 1 || accountTypeId === 5 || accountTypeId === 6;
  const isDebit = debitNatural ? balance > 0 : balance < 0;
  return isDebit ? "مدين" : "دائن";
}

/** تقسيم الرصيد إلى عمودي مدين ودائن */
export function splitBalanceColumns(
  accountTypeId: number,
  balance: number,
): { debit: number; credit: number } {
  const b = roundAmount(Math.abs(balance));
  if (b === 0) return { debit: 0, credit: 0 };
  const debitNatural = accountTypeId === 1 || accountTypeId === 5 || accountTypeId === 6;
  if (debitNatural) {
    return balance >= 0 ? { debit: b, credit: 0 } : { debit: 0, credit: b };
  }
  return balance >= 0 ? { debit: 0, credit: b } : { debit: b, credit: 0 };
}

export function reportDisclaimerRows(): (string | number)[][] {
  return [
    ["تنبيه"],
    [
      "هذا التقرير مُستخرج من نظام ASMP لأغراض المراجعة والتحليل الداخلي. " +
        "يُنصح بمطابقة الأرقام مع دفاتر النظام قبل الاعتماد الرسمي أو الإفصاح.",
    ],
    ["أساس الاحتساب", "أساس الاستحقاق — القيود المرحّلة فقط تُدرج في التقارير المالية الرسمية"],
    ["دقة المبالغ", "جميع المبالغ بالريال السعودي (SAR) بدقة منزلتين عشريتين"],
  ];
}

export type ReportMeta = {
  reportTitle: string;
  reportCode: string;
  periodFrom?: string;
  periodTo?: string;
  asOf?: string;
  filters?: string;
  notes?: string;
};

export function buildMetaRows(meta: ReportMeta, companyName: string, currency = "SAR"): (string | number)[][] {
  const rows: (string | number)[][] = [
    ["اسم التقرير", meta.reportTitle],
    ["رمز التقرير", meta.reportCode],
    ["المنشأة", companyName],
    ["العملة", currency],
    ["تاريخ ووقت التصدير", exportTimestamp()],
  ];
  if (meta.periodFrom) rows.push(["الفترة المحاسبية — من", meta.periodFrom]);
  if (meta.periodTo) rows.push(["الفترة المحاسبية — إلى", meta.periodTo]);
  if (meta.asOf) rows.push(["التاريخ المرجعي (كما في)", meta.asOf]);
  if (meta.filters) rows.push(["نطاق البيانات / التصفية", meta.filters]);
  if (meta.notes) rows.push(["ملاحظات", meta.notes]);
  return rows;
}

export type ReportSection = {
  title: string;
  subtitle?: string;
  headers: string[];
  rows: (string | number)[][];
};

export function buildReportDocument(
  meta: ReportMeta,
  companyName: string,
  sections: ReportSection[],
  options?: { includeDisclaimer?: boolean },
): (string | number)[][] {
  const doc: (string | number)[][] = [...buildMetaRows(meta, companyName), [""]];
  for (const sec of sections) {
    doc.push([sec.title]);
    if (sec.subtitle) doc.push([sec.subtitle]);
    doc.push(sec.headers);
    doc.push(...sec.rows);
    doc.push([""]);
  }
  if (options?.includeDisclaimer !== false) {
    doc.push(["———"]);
    doc.push(...reportDisclaimerRows());
  }
  return doc;
}
