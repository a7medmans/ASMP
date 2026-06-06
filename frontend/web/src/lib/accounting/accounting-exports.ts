/**
 * تصدير تقارير محاسبية احترافية — معايير مراجعة، تجميع، ومراقبة جودة.
 */

import {
  accountingApi,
  type ExpenseListItem,
  type GlAccountMovement,
  type JournalDetail,
  type JournalListItem,
  type ProfitLossLine,
  type TrialBalanceLine,
} from "@/lib/api/accounting";
import { siteConfig } from "@/config/site";
import {
  accountTypeLabels,
  expenseStatusLabels,
  formatJournalReference,
  journalStatusLabels,
} from "@/lib/accounting/labels";
import { summarizeTrialBalance } from "@/lib/accounting/trial-balance";
import { downloadCsvRows } from "@/lib/accounting/export-csv";
import {
  ACCOUNT_TYPE_REPORT_ORDER,
  accountTypeSectionLabel,
  balanceSideLabel,
  buildReportDocument,
  compareAccountCode,
  financialStatementGroup,
  isAmountBalanced,
  normalBalanceLabel,
  roundAmount,
  sortJournalHeaders,
  splitBalanceColumns,
  type ReportMeta,
  type ReportSection,
} from "@/lib/accounting/report-format";

export { normalBalanceLabel, balanceSideLabel, splitBalanceColumns } from "@/lib/accounting/report-format";

const COMPANY = siteConfig.nameAr;

function emit(meta: ReportMeta, sections: ReportSection[], filename: string) {
  downloadCsvRows(filename, buildReportDocument(meta, COMPANY, sections));
}

const AMOUNT_TOLERANCE = 0.01;

async function fetchAllJournalHeaders(filters: {
  from: string;
  to: string;
  status?: number;
  search?: string;
}): Promise<JournalListItem[]> {
  const all: JournalListItem[] = [];
  let page = 1;
  let totalPages = 1;
  do {
    const res = await accountingApi.journal.list({
      page,
      pageSize: 100,
      from: filters.from,
      to: filters.to,
      status: filters.status,
      search: filters.search,
    });
    all.push(...res.items);
    totalPages = res.totalPages;
    page++;
  } while (page <= totalPages && page <= 100);
  return sortJournalHeaders(all);
}

async function fetchJournalDetails(entries: JournalListItem[]): Promise<JournalDetail[]> {
  const out: JournalDetail[] = [];
  const chunkSize = 8;
  for (let i = 0; i < entries.length; i += chunkSize) {
    const chunk = entries.slice(i, i + chunkSize);
    const details = await Promise.all(chunk.map((h) => accountingApi.journal.get(h.id)));
    out.push(...details);
  }
  return out;
}

async function fetchAllExpenses(
  status?: number,
  from?: string,
  to?: string,
): Promise<ExpenseListItem[]> {
  const all: ExpenseListItem[] = [];
  let page = 1;
  let totalPages = 1;
  do {
    const res = await accountingApi.expenses.list({ page, pageSize: 100, status, from, to });
    all.push(...res.items);
    totalPages = res.totalPages;
    page++;
  } while (page <= totalPages && page <= 50);
  return all.sort((a, b) => {
    const d = a.expenseDate.localeCompare(b.expenseDate);
    if (d !== 0) return d;
    return compareAccountCode(a.expenseNumber, b.expenseNumber);
  });
}

function groupTrialBalanceByType(lines: TrialBalanceLine[]): TrialBalanceLine[][] {
  const groups: TrialBalanceLine[][] = [];
  for (const typeId of ACCOUNT_TYPE_REPORT_ORDER) {
    const group = lines
      .filter((l) => l.accountTypeId === typeId)
      .sort((a, b) => compareAccountCode(a.accountCode, b.accountCode));
    if (group.length) groups.push(group);
  }
  return groups;
}

function trialBalanceSectionRows(lines: TrialBalanceLine[]): (string | number)[][] {
  const rows: (string | number)[][] = [];
  let seq = 0;
  for (const group of groupTrialBalanceByType(lines)) {
    const typeId = group[0]!.accountTypeId;
    rows.push([
      "",
      `— ${accountTypeSectionLabel(typeId)} —`,
      financialStatementGroup(typeId),
      "",
      "",
      "",
      "",
      "",
    ]);
    let groupDr = 0;
    let groupCr = 0;
    for (const l of group) {
      seq++;
      groupDr += l.debit;
      groupCr += l.credit;
      rows.push([
        seq,
        l.accountCode,
        l.accountName,
        accountTypeSectionLabel(l.accountTypeId),
        normalBalanceLabel(l.accountTypeId),
        roundAmount(l.debit),
        roundAmount(l.credit),
        roundAmount(l.balance),
        balanceSideLabel(l.accountTypeId, l.balance),
      ]);
    }
    rows.push([
      "",
      "",
      `مجموع ${accountTypeSectionLabel(typeId)}`,
      "",
      roundAmount(groupDr),
      roundAmount(groupCr),
      roundAmount(groupDr - groupCr),
      "",
    ]);
  }
  return rows;
}

export { exportChartOfAccountsCsv } from "@/lib/accounting/coa-export";

// ——— قيود اليومية (مراجعة محاسبية كاملة) ———

const JOURNAL_REGISTER_HEADERS = [
  "م",
  "معرّف القيد",
  "رقم القيد",
  "تاريخ القيد",
  "تاريخ الإنشاء",
  "تاريخ الترحيل",
  "حالة القيد",
  "مصدر القيد",
  "نوع المرجع (تقني)",
  "مرجع المستند",
  "بيان القيد",
  "إجمالي مدين (رأس)",
  "إجمالي دائن (رأس)",
  "مجموع مدين (سطور)",
  "مجموع دائن (سطور)",
  "فرق الرأس",
  "فرق السطور",
  "توازن الرأس",
  "توازن السطور",
  "عدد السطور",
] as const;

const JOURNAL_DETAIL_HEADERS = [
  "م",
  "معرّف القيد",
  "رقم القيد",
  "تاريخ القيد",
  "حالة القيد",
  "مصدر القيد",
  "رقم السطر",
  "رمز الحساب",
  "معرّف الحساب",
  "اسم الحساب",
  "بيان السطر",
  "مدين",
  "دائن",
  "صافي السطر",
] as const;

export async function exportJournalCsv(filters: {
  dateFrom: string;
  dateTo: string;
  status?: number;
  search?: string;
}) {
  const headers = await fetchAllJournalHeaders({
    from: filters.dateFrom,
    to: filters.dateTo,
    status: filters.status,
    search: filters.search,
  });

  const details = await fetchJournalDetails(headers);
  const createdAtById = new Map(headers.map((h) => [h.id, h.createdAt]));

  const registerRows: (string | number)[][] = [];
  const detailRows: (string | number)[][] = [];
  const qcIssues: (string | number)[][] = [];

  let regSeq = 0;
  let lineSeq = 0;
  let sumHeaderDr = 0;
  let sumHeaderCr = 0;
  let sumLineDr = 0;
  let sumLineCr = 0;
  let postedCount = 0;
  let draftCount = 0;
  let cancelledCount = 0;
  let unbalancedHeader = 0;
  let unbalancedLines = 0;

  for (const entry of details) {
    regSeq++;
    const statusLabel = journalStatusLabels[entry.status] ?? String(entry.status);
    const refLabel = formatJournalReference(entry.referenceType, entry.referenceId);
    const lineDr = roundAmount(entry.lines.reduce((s, l) => s + l.debitAmount, 0));
    const lineCr = roundAmount(entry.lines.reduce((s, l) => s + l.creditAmount, 0));
    const headerBalanced = isAmountBalanced(entry.totalDebit, entry.totalCredit);
    const linesBalanced = isAmountBalanced(lineDr, lineCr);
    const headerLineMatch = isAmountBalanced(entry.totalDebit, lineDr) && isAmountBalanced(entry.totalCredit, lineCr);

    if (entry.status === 2) postedCount++;
    else if (entry.status === 1) draftCount++;
    else if (entry.status === 3) cancelledCount++;

    if (!headerBalanced) unbalancedHeader++;
    if (!linesBalanced || !headerLineMatch) unbalancedLines++;

    if (!headerBalanced || !linesBalanced || !headerLineMatch) {
      qcIssues.push([
        entry.entryNumber,
        entry.entryDate,
        !headerBalanced ? "رأس القيد غير متوازن" : "",
        !linesBalanced ? "مجموع السطور غير متوازن" : "",
        !headerLineMatch ? "الرأس لا يطابق مجموع السطور" : "",
        roundAmount(entry.totalDebit),
        roundAmount(entry.totalCredit),
        lineDr,
        lineCr,
      ]);
    }

    sumHeaderDr += entry.totalDebit;
    sumHeaderCr += entry.totalCredit;
    sumLineDr += lineDr;
    sumLineCr += lineCr;

    registerRows.push([
      regSeq,
      entry.id,
      entry.entryNumber,
      entry.entryDate,
      toDateTimeDisplay(createdAtById.get(entry.id)),
      entry.postedAt ? toDateTimeDisplay(entry.postedAt) : "—",
      statusLabel,
      refLabel,
      entry.referenceType ?? "manual",
      entry.referenceId ?? "",
      entry.description,
      roundAmount(entry.totalDebit),
      roundAmount(entry.totalCredit),
      lineDr,
      lineCr,
      roundAmount(entry.totalDebit - entry.totalCredit),
      roundAmount(lineDr - lineCr),
      headerBalanced ? "نعم" : "لا",
      linesBalanced && headerLineMatch ? "نعم" : "لا",
      entry.lines.length,
    ]);

    const sortedLines = [...entry.lines].sort((a, b) => a.lineNumber - b.lineNumber);
    for (const line of sortedLines) {
      lineSeq++;
      detailRows.push([
        lineSeq,
        entry.id,
        entry.entryNumber,
        entry.entryDate,
        statusLabel,
        refLabel,
        line.lineNumber,
        line.accountCode,
        line.accountId,
        line.accountName,
        line.description ?? entry.description,
        roundAmount(line.debitAmount),
        roundAmount(line.creditAmount),
        roundAmount(line.debitAmount - line.creditAmount),
      ]);
    }
  }

  const statusFilter =
    filters.status != null ? (journalStatusLabels[filters.status] ?? filters.status) : "جميع الحالات";

  const summaryRows: (string | number)[][] = [
    ["عدد القيود", details.length],
    ["قيود مرحّلة", postedCount],
    ["قيود مسودة", draftCount],
    ["قيود ملغاة", cancelledCount],
    ["عدد سطور القيود", lineSeq],
    ["إجمالي مدين (رؤوس القيود)", roundAmount(sumHeaderDr)],
    ["إجمالي دائن (رؤوس القيود)", roundAmount(sumHeaderCr)],
    ["إجمالي مدين (السطور)", roundAmount(sumLineDr)],
    ["إجمالي دائن (السطور)", roundAmount(sumLineCr)],
    ["فرق المدين−الدائن (رؤوس)", roundAmount(sumHeaderDr - sumHeaderCr)],
    ["فرق المدين−الدائن (سطور)", roundAmount(sumLineDr - sumLineCr)],
    ["قيود برأس غير متوازن", unbalancedHeader],
    ["قيود بخلل في السطور/المطابقة", unbalancedLines],
    ["حالة المراجعة", unbalancedHeader === 0 && unbalancedLines === 0 ? "مقبول للمراجعة" : "يتطلب متابعة"],
  ];

  const sections: ReportSection[] = [
    {
      title: "القسم ١ — سجل القيود (مستوى رأس القيد)",
      subtitle: "ملخص كل قيد يومية مع فحص التوازن بين الرأس والسطور — مرتب زمنياً",
      headers: [...JOURNAL_REGISTER_HEADERS],
      rows: registerRows,
    },
    {
      title: "القسم ٢ — تفاصيل سطور القيود (دفتر أستاذ مساعد)",
      subtitle: "سطر واحد لكل بند مدين/دائن — للمراجعة والربط مع دليل الحسابات",
      headers: [...JOURNAL_DETAIL_HEADERS],
      rows: detailRows,
    },
    {
      title: "القسم ٣ — ملخص الفترة والمراجعة",
      headers: ["البند", "القيمة"],
      rows: summaryRows,
    },
  ];

  if (qcIssues.length > 0) {
    sections.push({
      title: "القسم ٤ — استثناءات مراقبة الجودة",
      subtitle: "قيود تتطلب مراجعة محاسبية قبل الاعتماد",
      headers: [
        "رقم القيد",
        "التاريخ",
        "خلل الرأس",
        "خلل السطور",
        "عدم مطابقة الرأس/السطور",
        "مدين الرأس",
        "دائن الرأس",
        "مدين السطور",
        "دائن السطور",
      ],
      rows: qcIssues,
    });
  }

  emit(
    {
      reportTitle: "دفتر قيود اليومية — تقرير مراجعة",
      reportCode: "JNL-AUDIT",
      periodFrom: filters.dateFrom,
      periodTo: filters.dateTo,
      filters: `الحالة: ${statusFilter}${filters.search ? ` · بحث: ${filters.search}` : ""}`,
      notes: "يُفضّل الاعتماد على القيود المرحّلة (الحالة: مرحّل) في الإقفال والتقارير الرسمية",
    },
    sections,
    `قيود-اليومية-${filters.dateFrom}-${filters.dateTo}.csv`,
  );
}

function toDateTimeDisplay(value: string | undefined): string {
  if (!value) return "";
  try {
    const d = new Date(value);
    if (Number.isNaN(d.getTime())) return value.slice(0, 10);
    return d.toLocaleString("ar-SA", { dateStyle: "short", timeStyle: "short" });
  } catch {
    return value;
  }
}

// ——— دفتر الأستاذ ———

export function exportGeneralLedgerCsv(
  accounts: GlAccountMovement[],
  meta: { dateFrom: string; dateTo: string; accountFilter?: string },
) {
  const sorted = [...accounts].sort((a, b) => compareAccountCode(a.accountCode, b.accountCode));

  const rows = sorted.map((a, idx) => [
    idx + 1,
    a.accountCode,
    a.accountName,
    accountTypeLabels[a.accountTypeId] ?? "",
    normalBalanceLabel(a.accountTypeId),
    roundAmount(a.openingDebit),
    roundAmount(a.openingCredit),
    roundAmount(a.periodDebit),
    roundAmount(a.periodCredit),
    roundAmount(a.closingDebit),
    roundAmount(a.closingCredit),
    roundAmount(a.balance),
    balanceSideLabel(a.accountTypeId, a.balance),
  ]);

  const sumOpenDr = roundAmount(sorted.reduce((s, a) => s + a.openingDebit, 0));
  const sumOpenCr = roundAmount(sorted.reduce((s, a) => s + a.openingCredit, 0));
  const sumPeriodDr = roundAmount(sorted.reduce((s, a) => s + a.periodDebit, 0));
  const sumPeriodCr = roundAmount(sorted.reduce((s, a) => s + a.periodCredit, 0));

  emit(
    {
      reportTitle: "دفتر الأستاذ العام — ملخص الحسابات",
      reportCode: "GL-001",
      periodFrom: meta.dateFrom,
      periodTo: meta.dateTo,
      filters: meta.accountFilter ?? "جميع الحسابات ذات حركة في الفترة",
      notes: "الأرصدة الافتتاحية والختامية حسب منطق النظام الحالي",
    },
    [
      {
        title: "حركة الحسابات للفترة",
        headers: [
          "م",
          "رمز الحساب",
          "اسم الحساب",
          "نوع الحساب",
          "طبيعة الحساب",
          "افتتاحي مدين",
          "افتتاحي دائن",
          "حركة مدين",
          "حركة دائن",
          "ختامي مدين",
          "ختامي دائن",
          "صافي الرصيد",
          "جهة الرصيد",
        ],
        rows,
      },
      {
        title: "مجاميع دفتر الأستاذ",
        headers: ["البند", "مدين", "دائن"],
        rows: [
          ["الرصيد الافتتاحي", sumOpenDr, sumOpenCr],
          ["حركة الفترة", sumPeriodDr, sumPeriodCr],
          ["عدد الحسابات", sorted.length, ""],
        ],
      },
    ],
    `دفتر-الأستاذ-${meta.dateFrom}-${meta.dateTo}.csv`,
  );
}

// ——— ميزان المراجعة ———

export function exportTrialBalanceCsv(lines: TrialBalanceLine[], asOf: string) {
  const totals = summarizeTrialBalance(lines);
  const bodyRows = trialBalanceSectionRows(lines);

  const footer: (string | number)[][] = [
    [
      "",
      "",
      "الإجمالي العام",
      "",
      roundAmount(totals.totalDebit),
      roundAmount(totals.totalCredit),
      roundAmount(totals.difference),
      totals.isBalanced ? "متوازن ✓" : `غير متوازن (فرق ${roundAmount(totals.difference)})`,
    ],
    ["", "", "عدد الحسابات في الميزان", totals.lineCount, "", "", "", ""],
  ];

  emit(
    {
      reportTitle: "ميزان المراجعة",
      reportCode: "TB-001",
      asOf,
      filters: totals.isBalanced
        ? "الميزان متوازن — جاهز للمراجعة"
        : `تنبيه: فرق الميزان ${roundAmount(totals.difference)} ر.س`,
      notes: "مجمّع حسب نوع الحساب (أصول، خصوم، حقوق ملكية، إيرادات، تكلفة، مصروفات)",
    },
    [
      {
        title: "ميزان المراجعة التفصيلي",
        subtitle: `كما في تاريخ ${asOf}`,
        headers: [
          "م",
          "رمز الحساب",
          "اسم الحساب",
          "نوع / مجموعة",
          "طبيعة الحساب",
          "رصيد مدين",
          "رصيد دائن",
          "صافي الرصيد",
          "جهة الرصيد",
        ],
        rows: [...bodyRows, ...footer],
      },
    ],
    `ميزان-مراجعة-${asOf}.csv`,
  );
}

// ——— المصروفات ———

export async function exportExpensesCsv(status?: number, from?: string, to?: string) {
  const items = await fetchAllExpenses(status, from, to);

  const rows = items.map((e, idx) => [
    idx + 1,
    e.expenseNumber,
    e.expenseDate,
    e.categoryName,
    roundAmount(e.amount),
    roundAmount(e.taxAmount),
    roundAmount(e.totalAmount),
    expenseStatusLabels[e.status] ?? e.status,
    e.status === 2 ? "نعم" : "لا",
    e.description,
  ]);

  const sumAmount = roundAmount(items.reduce((s, e) => s + e.amount, 0));
  const sumTax = roundAmount(items.reduce((s, e) => s + e.taxAmount, 0));
  const sumTotal = roundAmount(items.reduce((s, e) => s + e.totalAmount, 0));
  const posted = items.filter((e) => e.status === 2).length;
  const draft = items.filter((e) => e.status === 1).length;

  const statusLabel = status != null ? (expenseStatusLabels[status] ?? status) : "جميع الحالات";
  const periodLabel =
    from && to ? ` · الفترة ${from} — ${to}` : "";

  emit(
    {
      reportTitle: "سجل المصروفات",
      reportCode: "EXP-001",
      filters: `الحالة: ${statusLabel}${periodLabel} · مرحّل ${posted} · مسودة ${draft} · الإجمالي ${items.length}`,
      notes: "المصروفات المرحّلة فقط تُنشئ قيوداً في دفتر اليومية",
    },
    [
      {
        title: "سجل المصروفات التفصيلي",
        headers: [
          "م",
          "رقم المصروف",
          "التاريخ",
          "التصنيف",
          "المبلغ (قبل الضريبة)",
          "ضريبة القيمة المضافة",
          "الإجمالي",
          "الحالة",
          "مُرحّل للمحاسبة",
          "البيان",
        ],
        rows,
      },
      {
        title: "ملخص المصروفات",
        headers: ["البند", "المبلغ (ر.س)"],
        rows: [
          ["عدد السجلات", items.length],
          ["مجموع قبل الضريبة", sumAmount],
          ["مجموع الضريبة", sumTax],
          ["الإجمالي شامل الضريبة", sumTotal],
        ],
      },
    ],
    `سجل-المصروفات.csv`,
  );
}

// ——— قائمة الدخل ———

const PL_SECTION_ORDER = ["الإيرادات", "تكلفة البضاعة", "المصروفات", "أخرى"] as const;

export function exportProfitLossCsv(
  lines: ProfitLossLine[],
  summary: { from: string; to: string; totalRevenue: number; totalExpenses: number; netProfit: number },
) {
  const grouped = new Map<string, ProfitLossLine[]>();
  for (const l of lines) {
    const arr = grouped.get(l.section) ?? [];
    arr.push(l);
    grouped.set(l.section, arr);
  }

  const rows: (string | number)[][] = [];
  let seq = 0;
  let revenueSub = 0;
  let cogsSub = 0;
  let expenseSub = 0;

  for (const section of PL_SECTION_ORDER) {
    const secLines = grouped.get(section);
    if (!secLines?.length) continue;

    rows.push(["", `■ ${section}`, "", "", ""]);
    const sorted = [...secLines].sort((a, b) => compareAccountCode(a.accountCode, b.accountCode));
    for (const l of sorted) {
      seq++;
      rows.push([seq, l.accountCode, l.accountName, roundAmount(l.amount), section]);
    }
    const sub = roundAmount(sorted.reduce((s, l) => s + l.amount, 0));
    rows.push(["", "", `مجموع ${section}`, sub, "مجموع فرعي"]);
    rows.push(["", "", "", "", ""]);

    if (section === "الإيرادات") revenueSub = sub;
    else if (section === "تكلفة البضاعة") cogsSub = sub;
    else if (section === "المصروفات") expenseSub = sub;
  }

  const grossProfit = roundAmount(revenueSub - cogsSub);

  const statementSummary: (string | number)[][] = [
    ["إجمالي الإيرادات", roundAmount(summary.totalRevenue)],
    ["إجمالي تكلفة البضاعة (من التفاصيل)", cogsSub],
    ["مجمل الربح (إيرادات − تكلفة بضاعة)", grossProfit],
    ["إجمالي المصروفات التشغيلية (من التفاصيل)", expenseSub],
    ["إجمالي المصروفات والتكاليف (النظام)", roundAmount(summary.totalExpenses)],
    ["صافي الربح / (الخسارة)", roundAmount(summary.netProfit)],
    [
      "نسبة هامش صافي الربح",
      summary.totalRevenue > 0 ? `${roundAmount((summary.netProfit / summary.totalRevenue) * 100)}%` : "—",
    ],
  ];

  emit(
    {
      reportTitle: "قائمة الدخل",
      reportCode: "PL-001",
      periodFrom: summary.from,
      periodTo: summary.to,
      notes: "الأرقام من الحسابات المرحّلة ضمن الفترة — للمقارنة مع ميزان المراجعة",
    },
    [
      {
        title: "تفاصيل قائمة الدخل",
        headers: ["م", "رمز الحساب", "اسم الحساب", "المبلغ (ر.س)", "القسم"],
        rows,
      },
      {
        title: "ملخص قائمة الدخل",
        headers: ["البند", "المبلغ (ر.س)"],
        rows: statementSummary,
      },
    ],
    `قائمة-الدخل-${summary.from}-${summary.to}.csv`,
  );
}

export function exportProfitLossComparisonCsv(
  current: { from: string; to: string; totalRevenue: number; totalExpenses: number; netProfit: number },
  previous: { from: string; to: string; totalRevenue: number; totalExpenses: number; netProfit: number },
) {
  const rows: (string | number)[][] = [
    ["إجمالي الإيرادات", roundAmount(current.totalRevenue), roundAmount(previous.totalRevenue)],
    ["المصروفات والتكلفة", roundAmount(current.totalExpenses), roundAmount(previous.totalExpenses)],
    ["صافي الربح / الخسارة", roundAmount(current.netProfit), roundAmount(previous.netProfit)],
  ];

  emit(
    {
      reportTitle: "مقارنة قائمة الدخل — فترتان",
      reportCode: "PL-CMP-001",
      periodFrom: current.from,
      periodTo: current.to,
      notes: `الفترة السابقة: ${previous.from} → ${previous.to}`,
    },
    [
      {
        title: "مقارنة الملخص",
        headers: ["البند", `الفترة الحالية (${current.from} → ${current.to})`, `الفترة السابقة (${previous.from} → ${previous.to})`],
        rows,
      },
    ],
    `مقارنة-قائمة-الدخل-${current.from}-${current.to}.csv`,
  );
}

// ——— المركز المالي ———

const BS_SECTIONS: { typeIds: number[]; title: string }[] = [
  { typeIds: [1], title: "الأصول" },
  { typeIds: [2], title: "الخصوم" },
  { typeIds: [3], title: "حقوق الملكية" },
];

export function exportBalanceSheetCsv(lines: TrialBalanceLine[], asOf: string) {
  const sections: ReportSection[] = [];
  const bsHeaders = [
    "م",
    "رمز الحساب",
    "اسم الحساب",
    "التصنيف",
    "مدين",
    "دائن",
    "الرصيد",
    "جهة الرصيد",
  ];

  let assets = 0;
  let liabilities = 0;
  let equity = 0;

  for (const { typeIds, title } of BS_SECTIONS) {
    const secLines = lines
      .filter((l) => typeIds.includes(l.accountTypeId) && Math.abs(l.balance) >= AMOUNT_TOLERANCE)
      .sort((a, b) => compareAccountCode(a.accountCode, b.accountCode));

    let seq = 0;
    const rows: (string | number)[][] = [];
    for (const l of secLines) {
      seq++;
      const { debit, credit } = splitBalanceColumns(l.accountTypeId, l.balance);
      rows.push([
        seq,
        l.accountCode,
        l.accountName,
        accountTypeLabels[l.accountTypeId] ?? "",
        debit,
        credit,
        roundAmount(Math.abs(l.balance)),
        balanceSideLabel(l.accountTypeId, l.balance),
      ]);
    }

    const total = roundAmount(secLines.reduce((s, l) => s + l.balance, 0));
    rows.push(["", "", `إجمالي ${title}`, "", "", "", total, ""]);

    if (typeIds[0] === 1) assets = total;
    else if (typeIds[0] === 2) liabilities = total;
    else equity = total;

    sections.push({ title, headers: bsHeaders, rows });
  }

  const equationDiff = roundAmount(assets - (liabilities + equity));

  sections.push({
    title: "ملخص المركز المالي والمعادلة المحاسبية",
    headers: ["البند", "المبلغ (ر.س)", "ملاحظة"],
    rows: [
      ["إجمالي الأصول", assets, ""],
      ["إجمالي الخصوم", liabilities, ""],
      ["إجمالي حقوق الملكية", equity, ""],
      ["الخصوم + حقوق الملكية", roundAmount(liabilities + equity), ""],
      ["الفرق (أصول − خصوم − ملكية)", equationDiff, Math.abs(equationDiff) < 0.02 ? "محقق ✓" : "يتطلب مراجعة"],
    ],
  });

  emit(
    {
      reportTitle: "قائمة المركز المالي",
      reportCode: "BS-001",
      asOf,
      filters:
        Math.abs(equationDiff) < 0.02
          ? "المعادلة: الأصول = الخصوم + حقوق الملكية"
          : `فرق المعادلة: ${equationDiff} ر.س`,
      notes: "يُستمد من ميزان المراجعة — يعرض الحسابات ذات رصيد فقط",
    },
    sections,
    `المركز-المالي-${asOf}.csv`,
  );
}
