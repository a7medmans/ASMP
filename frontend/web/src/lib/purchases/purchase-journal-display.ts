import type { JournalDetail, JournalLine } from "@/lib/api/accounting";
import type { PurchaseInvoiceDetail } from "@/lib/api/purchases";

export type PurchaseJournalActivity = {
  key: string;
  kind: "invoice" | "payment" | "return" | "refund" | "credit_application";
  label: string;
  journalEntryId: number;
  amount: number;
  reference?: string;
};

const paymentActivityLabel = (paymentType: number): { kind: PurchaseJournalActivity["kind"]; label: string } => {
  switch (paymentType) {
    case 4:
      return { kind: "refund", label: "استرداد نقدي من المورد" };
    case 5:
      return { kind: "credit_application", label: "تطبيق رصيد مسترد" };
    default:
      return { kind: "payment", label: "دفع للمورد" };
  }
};

export function listPurchaseJournalActivities(invoice: PurchaseInvoiceDetail): PurchaseJournalActivity[] {
  const items: PurchaseJournalActivity[] = [];

  if (invoice.journalEntryId) {
    items.push({
      key: `inv-${invoice.journalEntryId}`,
      kind: "invoice",
      label: "ترحيل فاتورة الشراء",
      journalEntryId: invoice.journalEntryId,
      amount: invoice.grandTotal,
      reference: invoice.invoiceNumber,
    });
  }

  for (const p of invoice.payments) {
    if (!p.journalEntryId) continue;
    const meta = paymentActivityLabel(p.paymentType ?? 2);
    items.push({
      key: `pay-${p.id}`,
      kind: meta.kind,
      label: meta.label,
      journalEntryId: p.journalEntryId,
      amount: p.amount,
      reference: p.paymentNumber,
    });
  }

  for (const r of invoice.returns ?? []) {
    if (!r.journalEntryId) continue;
    items.push({
      key: `ret-${r.id}`,
      kind: "return",
      label: "مرتجع مشتريات",
      journalEntryId: r.journalEntryId,
      amount: r.grandTotal,
      reference: r.returnNumber,
    });
  }

  return items;
}

export type ConsolidatedJournalLine = {
  lineKey: string;
  accountCode: string;
  accountName: string;
  debitAmount: number;
  creditAmount: number;
};

/** دمج بنود القيد لنفس الحساب — يوضح أن ذمم الموردين تظهر مرتين لأنها تفصل بين قيمة البضاعة والضريبة */
export function consolidateJournalLines(lines: JournalLine[]): ConsolidatedJournalLine[] {
  const map = new Map<string, ConsolidatedJournalLine>();

  for (const line of lines) {
    const key = `${line.accountCode}|${line.accountName}`;
    const existing = map.get(key);
    if (existing) {
      existing.debitAmount += line.debitAmount;
      existing.creditAmount += line.creditAmount;
    } else {
      map.set(key, {
        lineKey: key,
        accountCode: line.accountCode,
        accountName: line.accountName,
        debitAmount: line.debitAmount,
        creditAmount: line.creditAmount,
      });
    }
  }

  return Array.from(map.values());
}

export function summarizeJournalEntry(entry: JournalDetail): {
  lines: ConsolidatedJournalLine[];
  totalDebit: number;
  totalCredit: number;
} {
  const lines = consolidateJournalLines(entry.lines);
  const totalDebit = lines.reduce((s, l) => s + l.debitAmount, 0);
  const totalCredit = lines.reduce((s, l) => s + l.creditAmount, 0);
  return { lines, totalDebit, totalCredit };
}
