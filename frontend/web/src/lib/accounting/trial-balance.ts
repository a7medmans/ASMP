import type { TrialBalanceLine } from "@/lib/api/accounting";

const TOLERANCE = 0.01;

export type TrialBalanceTotals = {
  totalDebit: number;
  totalCredit: number;
  difference: number;
  isBalanced: boolean;
  lineCount: number;
};

export function summarizeTrialBalance(lines: TrialBalanceLine[]): TrialBalanceTotals {
  const totalDebit = lines.reduce((s, l) => s + l.debit, 0);
  const totalCredit = lines.reduce((s, l) => s + l.credit, 0);
  const difference = totalDebit - totalCredit;
  return {
    totalDebit,
    totalCredit,
    difference,
    isBalanced: Math.abs(difference) <= TOLERANCE,
    lineCount: lines.length,
  };
}

/** أصول / خصوم / حقوق ملكية من ميزان المراجعة */
export function summarizeBalanceSheet(lines: TrialBalanceLine[]) {
  let assets = 0;
  let liabilities = 0;
  let equity = 0;
  for (const l of lines) {
    const bal = l.balance;
    if (l.accountTypeId === 1) assets += bal;
    else if (l.accountTypeId === 2) liabilities += bal;
    else if (l.accountTypeId === 3) equity += bal;
  }
  return { assets, liabilities, equity };
}
