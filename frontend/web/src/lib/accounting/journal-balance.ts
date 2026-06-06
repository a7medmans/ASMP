export type ManualJournalLineInput = {
  accountId: number;
  debitAmount: number;
  creditAmount: number;
};

const TOLERANCE = 0.01;

export function sumJournalSides(lines: ManualJournalLineInput[]) {
  const totalDebit = lines.reduce((s, l) => s + (Number(l.debitAmount) || 0), 0);
  const totalCredit = lines.reduce((s, l) => s + (Number(l.creditAmount) || 0), 0);
  return { totalDebit, totalCredit, difference: totalDebit - totalCredit };
}

export function isJournalBalanced(lines: ManualJournalLineInput[]): boolean {
  const { totalDebit, totalCredit, difference } = sumJournalSides(lines);
  if (lines.length < 2) return false;
  if (totalDebit <= 0 || totalCredit <= 0) return false;
  return Math.abs(difference) <= TOLERANCE;
}

export function validateManualJournalLines(lines: ManualJournalLineInput[]): string | null {
  if (lines.length < 2) return "يجب إدخال سطرين على الأقل";
  for (const l of lines) {
    if (!l.accountId) return "اختر حساباً لكل سطر";
    const d = Number(l.debitAmount) || 0;
    const c = Number(l.creditAmount) || 0;
    if (d > 0 && c > 0) return "السطر إما مدين أو دائن — لا الاثنين معاً";
    if (d <= 0 && c <= 0) return "أدخل مبلغاً في المدين أو الدائن";
  }
  if (!isJournalBalanced(lines)) {
    const { difference } = sumJournalSides(lines);
    return `القيد غير متوازن — الفرق ${Math.abs(difference).toFixed(2)} ر.س`;
  }
  return null;
}
