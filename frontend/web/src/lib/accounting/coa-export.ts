/**
 * تصدير دليل الحسابات — كامل الحقول، تجميع منظم، وتنسيق شجري.
 */

import type { AccountListItem } from "@/lib/api/accounting";
import { accountingApi } from "@/lib/api/accounting";
import { siteConfig } from "@/config/site";
import { accountTypeLabels } from "@/lib/accounting/labels";
import { buildAccountTree, flattenAccountTree, type AccountTreeNode } from "@/lib/accounting/account-tree";
import { downloadCsvRows } from "@/lib/accounting/export-csv";
import {
  ACCOUNT_TYPE_REPORT_ORDER,
  accountTypeSectionLabel,
  balanceSideLabel,
  buildReportDocument,
  compareAccountCode,
  financialStatementGroup,
  normalBalanceLabel,
  roundAmount,
  splitBalanceColumns,
  toDateTimeDisplay,
  type ReportSection,
} from "@/lib/accounting/report-format";

const COMPANY = siteConfig.nameAr;

const COA_COLUMNS = [
  "م",
  "معرّف النظام",
  "المعرف العام",
  "رمز الحساب",
  "اسم الحساب (عربي — هيكل شجري)",
  "اسم الحساب (عربي)",
  "اسم الحساب (إنجليزي)",
  "مسار الحساب",
  "المستوى",
  "نوع الحساب",
  "رمز نوع الحساب",
  "القائمة المالية",
  "طبيعة الرصيد (النظام)",
  "طبيعة الرصيد (محاسبي)",
  "معرّف الحساب الأب",
  "رمز الحساب الأب",
  "اسم الحساب الأب",
  "قابل للترحيل",
  "حساب نظام",
  "نشط",
  "الوصف",
  "تاريخ الإنشاء",
  "رصيد مدين",
  "رصيد دائن",
  "صافي الرصيد",
  "جهة الرصيد",
  "حالة الرصيد",
] as const;

function normalBalanceFromSystem(code: string): string {
  const c = code?.toUpperCase();
  if (c === "D") return "مدين";
  if (c === "C") return "دائن";
  return code || "—";
}

function treeDisplayName(depth: number, name: string): string {
  if (depth <= 0) return name;
  const branch = "│   ".repeat(Math.max(0, depth - 1));
  return `${branch}├── ${name}`;
}

type AccountMaps = {
  byId: Map<number, AccountListItem>;
  codeById: Map<number, string>;
  pathById: Map<number, string>;
  parentNameById: Map<number, string>;
};

function buildAccountMaps(accounts: AccountListItem[]): AccountMaps {
  const byId = new Map(accounts.map((a) => [a.id, a]));
  const codeById = new Map(accounts.map((a) => [a.id, a.accountCode]));

  const pathById = new Map<number, string>();
  const parentNameById = new Map<number, string>();

  const pathFor = (id: number): string => {
    const cached = pathById.get(id);
    if (cached !== undefined) return cached;
    const acc = byId.get(id);
    if (!acc) return "";
    const label = acc.nameAr ?? acc.name;
    if (!acc.parentId || !byId.has(acc.parentId)) {
      pathById.set(id, label);
      return label;
    }
    const full = `${pathFor(acc.parentId)} › ${label}`;
    pathById.set(id, full);
    return full;
  };

  for (const a of accounts) {
    pathFor(a.id);
    if (a.parentId && byId.has(a.parentId)) {
      const p = byId.get(a.parentId)!;
      parentNameById.set(a.id, p.nameAr ?? p.name);
    } else {
      parentNameById.set(a.id, "");
    }
  }

  return { byId, codeById, pathById, parentNameById };
}

function accountToRow(
  a: AccountTreeNode,
  seq: number,
  maps: AccountMaps,
): (string | number)[] {
  const { debit, credit } = splitBalanceColumns(a.accountTypeId, a.balance);
  const parentCode = a.parentId ? (maps.codeById.get(a.parentId) ?? "") : "";
  const displayAr = a.nameAr ?? a.name;
  const hasBalance = Math.abs(a.balance) >= 0.005;

  return [
    seq,
    a.id,
    a.publicId,
    a.accountCode,
    treeDisplayName(a.depth, displayAr),
    displayAr,
    a.name,
    maps.pathById.get(a.id) ?? displayAr,
    a.level,
    accountTypeLabels[a.accountTypeId] ?? a.accountTypeName,
    a.accountTypeCode,
    financialStatementGroup(a.accountTypeId),
    normalBalanceFromSystem(a.normalBalance),
    normalBalanceLabel(a.accountTypeId),
    a.parentId ?? "",
    parentCode,
    maps.parentNameById.get(a.id) ?? "",
    a.isPostable ? "نعم" : "لا",
    a.isSystem ? "نعم" : "لا",
    a.isActive ? "نعم" : "لا",
    a.description?.trim() ?? "",
    toDateTimeDisplay(a.createdAt),
    debit,
    credit,
    roundAmount(a.balance),
    balanceSideLabel(a.accountTypeId, a.balance),
    hasBalance ? "له رصيد" : "بدون رصيد",
  ];
}

function buildSummaryByType(accounts: AccountListItem[]): (string | number)[][] {
  const rows: (string | number)[][] = [];
  for (const typeId of ACCOUNT_TYPE_REPORT_ORDER) {
    const group = accounts.filter((a) => a.accountTypeId === typeId);
    if (!group.length) continue;
    const balanceSum = roundAmount(group.reduce((s, a) => s + a.balance, 0));
    rows.push([
      accountTypeSectionLabel(typeId),
      financialStatementGroup(typeId),
      group.length,
      group.filter((a) => a.isActive).length,
      group.filter((a) => a.isPostable).length,
      group.filter((a) => a.isSystem).length,
      group.filter((a) => Math.abs(a.balance) >= 0.005).length,
      balanceSum,
    ]);
  }
  return rows;
}

function buildGroupedTreeSections(accounts: AccountListItem[], maps: AccountMaps): ReportSection[] {
  const sections: ReportSection[] = [];

  for (const typeId of ACCOUNT_TYPE_REPORT_ORDER) {
    const groupAccounts = accounts.filter((a) => a.accountTypeId === typeId);
    if (!groupAccounts.length) continue;

    const tree = buildAccountTree(groupAccounts);
    const flat = flattenAccountTree(tree);
    const rows = flat.map((a, i) => accountToRow(a, i + 1, maps));

    const typeBalance = roundAmount(groupAccounts.reduce((s, a) => s + a.balance, 0));
    rows.push([
      "",
      "",
      "",
      "",
      `◆ إجمالي ${accountTypeSectionLabel(typeId)}`,
      "",
      "",
      "",
      "",
      "",
      "",
      "",
      "",
      "",
      "",
      "",
      "",
      "",
      "",
      "",
      "",
      "",
      "",
      "",
      typeBalance,
      "",
      `${groupAccounts.length} حساب`,
    ]);

    sections.push({
      title: `◆ ${accountTypeSectionLabel(typeId)} — ${financialStatementGroup(typeId)}`,
      subtitle: `${groupAccounts.length} حساب · ترتيب شجري حسب التسلسل الهرمي`,
      headers: [...COA_COLUMNS],
      rows,
    });
  }

  return sections;
}

function buildFlatRegister(accounts: AccountListItem[], maps: AccountMaps): ReportSection {
  const sorted = [...accounts].sort((a, b) => compareAccountCode(a.accountCode, b.accountCode));
  const rows = sorted.map((a, i) => {
    const node: AccountTreeNode = { ...a, children: [], depth: Math.max(0, a.level - 1) };
    return accountToRow(node, i + 1, maps);
  });

  return {
    title: "السجل المرجعي المسطح",
    subtitle: "جميع الحسابات مرتبة برمز الحساب — للبحث والمراجعة السريعة",
    headers: [...COA_COLUMNS],
    rows,
  };
}

function buildColumnLegend(): ReportSection {
  return {
    title: "دليل الأعمدة",
    subtitle: "شرح الحقول المستخدمة في هذا التقرير",
    headers: ["العمود", "الوصف"],
    rows: [
      ["معرّف النظام / المعرف العام", "معرفات فريدة للربط مع القيود والتكامل"],
      ["رمز الحساب", "المفتاح الرئيسي في دليل الحسابات — فريد"],
      ["اسم الحساب (عربي — هيكل شجري)", "يعرض التسلسل الهرمي بصرياً (├──)"],
      ["مسار الحساب", "سلسلة الأباء من الجذر إلى الحساب الحالي"],
      ["المستوى", "عمق الحساب في الشجرة (1 = رئيسي)"],
      ["طبيعة الرصيد (النظام)", "من نوع الحساب في قاعدة البيانات (مدين/دائن)"],
      ["قابل للترحيل", "الحسابات الفرعية التفصيلية التي تُقبل عليها القيود"],
      ["حساب نظام", "حسابات محمية يُنشئها النظام"],
      ["الأرصدة", "من القيود المرحّلة فقط — مدين / دائن / صافي"],
    ],
  };
}

async function fetchAllAccounts(): Promise<AccountListItem[]> {
  const all: AccountListItem[] = [];
  let page = 1;
  let totalPages = 1;
  do {
    const res = await accountingApi.accounts.list({ page, pageSize: 500 });
    all.push(...res.items);
    totalPages = res.totalPages;
    page++;
  } while (page <= totalPages && page <= 20);
  return all.sort((a, b) => compareAccountCode(a.accountCode, b.accountCode));
}

export async function exportChartOfAccountsCsv() {
  const accounts = await fetchAllAccounts();
  const maps = buildAccountMaps(accounts);

  const postable = accounts.filter((a) => a.isPostable).length;
  const active = accounts.filter((a) => a.isActive).length;
  const system = accounts.filter((a) => a.isSystem).length;
  const withBalance = accounts.filter((a) => Math.abs(a.balance) >= 0.005).length;
  const totalBalance = roundAmount(accounts.reduce((s, a) => s + a.balance, 0));

  const sections: ReportSection[] = [
    buildColumnLegend(),
    {
      title: "ملخص دليل الحسابات",
      subtitle: "نظرة عامة قبل التفاصيل",
      headers: ["البند", "القيمة"],
      rows: [
        ["إجمالي الحسابات", accounts.length],
        ["حسابات نشطة", active],
        ["قابلة للترحيل", postable],
        ["حسابات نظام", system],
        ["حسابات لها رصيد مرحّل", withBalance],
        ["مجموع الأرصدة الصافية", totalBalance],
      ],
    },
    {
      title: "توزيع الحسابات حسب النوع",
      headers: [
        "نوع الحساب",
        "القائمة المالية",
        "العدد",
        "نشط",
        "قابل للترحيل",
        "نظام",
        "له رصيد",
        "مجموع الأرصدة",
      ],
      rows: buildSummaryByType(accounts),
    },
    ...buildGroupedTreeSections(accounts, maps),
    buildFlatRegister(accounts, maps),
  ];

  const doc = buildReportDocument(
    {
      reportTitle: "دليل الحسابات الكامل",
      reportCode: "COA-FULL",
      asOf: new Date().toISOString().slice(0, 10),
      notes:
        "يشمل جميع حقول الحساب من النظام — مرتب حسب نوع الحساب (شجري) ثم سجل مسطح مرجعي",
      filters: `${accounts.length} حساب · ${ACCOUNT_TYPE_REPORT_ORDER.length} تصنيفات مالية`,
    },
    COMPANY,
    sections,
  );

  downloadCsvRows("دليل-الحسابات-كامل.csv", doc);
}
