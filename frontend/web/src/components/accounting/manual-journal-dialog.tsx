"use client";

import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { Plus, Trash2, Scale } from "lucide-react";
import {
  Dialog,
  DialogContent,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { AccountLookup } from "./account-lookup";
import { accountingApi, type AccountListItem } from "@/lib/api/accounting";
import { todayIso } from "@/lib/accounting/date-presets";
import {
  isJournalBalanced,
  sumJournalSides,
  validateManualJournalLines,
} from "@/lib/accounting/journal-balance";
import { formatCurrency, cn } from "@/lib/utils";
import { toast } from "@/components/shared";

type LineRow = {
  key: string;
  accountId: number;
  accountLabel: string;
  debitAmount: string;
  creditAmount: string;
  lineDescription: string;
};

const emptyLine = (): LineRow => ({
  key: crypto.randomUUID(),
  accountId: 0,
  accountLabel: "",
  debitAmount: "",
  creditAmount: "",
  lineDescription: "",
});

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onSuccess: (journalId: number) => void;
};

export function ManualJournalDialog({ open, onOpenChange, onSuccess }: Props) {
  const [entryDate, setEntryDate] = useState(todayIso());
  const [description, setDescription] = useState("");
  const [lines, setLines] = useState<LineRow[]>([emptyLine(), emptyLine()]);
  const [lookupQuery, setLookupQuery] = useState("");
  const [activeLineKey, setActiveLineKey] = useState<string | null>(null);

  const reset = () => {
    setEntryDate(todayIso());
    setDescription("");
    setLines([emptyLine(), emptyLine()]);
    setLookupQuery("");
    setActiveLineKey(null);
  };

  const mutation = useMutation({
    mutationFn: () =>
      accountingApi.journal.create({
        entryDate,
        description: description.trim(),
        lines: lines.map((l) => ({
          accountId: l.accountId,
          debitAmount: parseFloat(l.debitAmount) || 0,
          creditAmount: parseFloat(l.creditAmount) || 0,
          description: l.lineDescription.trim() || undefined,
        })),
      }),
    onSuccess: (created) => {
      toast.success(`تم ترحيل القيد ${created.entryNumber}`);
      onOpenChange(false);
      reset();
      onSuccess(created.id);
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const numericLines = lines.map((l) => ({
    accountId: l.accountId,
    debitAmount: parseFloat(l.debitAmount) || 0,
    creditAmount: parseFloat(l.creditAmount) || 0,
  }));
  const { totalDebit, totalCredit, difference } = sumJournalSides(numericLines);
  const balanced = isJournalBalanced(numericLines);
  const validationError = validateManualJournalLines(numericLines);

  const pickAccount = (a: AccountListItem) => {
    if (!activeLineKey) return;
    setLines((prev) =>
      prev.map((l) =>
        l.key === activeLineKey
          ? { ...l, accountId: a.id, accountLabel: `${a.accountCode} — ${a.nameAr ?? a.name}` }
          : l,
      ),
    );
    setActiveLineKey(null);
  };

  const updateLine = (key: string, patch: Partial<LineRow>) => {
    setLines((prev) => prev.map((l) => (l.key === key ? { ...l, ...patch } : l)));
  };

  const canSubmit =
    description.trim().length > 0 && !validationError && !mutation.isPending;

  return (
    <Dialog
      open={open}
      onOpenChange={(o) => {
        onOpenChange(o);
        if (!o) reset();
      }}
    >
      <DialogContent dir="rtl" className="max-w-2xl max-h-[90vh] overflow-y-auto">
        <DialogHeader>
          <DialogTitle>قيد يومية يدوي</DialogTitle>
        </DialogHeader>

        <div className="grid gap-3 sm:grid-cols-2">
          <div>
            <Label>تاريخ القيد</Label>
            <Input type="date" className="mt-1" value={entryDate} onChange={(e) => setEntryDate(e.target.value)} />
          </div>
          <div className="sm:col-span-2">
            <Label>البيان / وصف القيد</Label>
            <Input
              className="mt-1"
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              placeholder="مثال: تسوية رصيد نهاية الشهر"
            />
          </div>
        </div>

        <div className="space-y-2">
          <Label>بنود القيد</Label>
          {activeLineKey && (
            <AccountLookup
              value={lookupQuery}
              onChange={setLookupQuery}
              onSelect={pickAccount}
              placeholder="اختر الحساب للسطر النشط..."
            />
          )}
          <div className="rounded-md border overflow-hidden">
            <table className="w-full text-sm">
              <thead>
                <tr className="bg-muted/50 text-muted-foreground">
                  <th className="text-right p-2 font-medium">الحساب</th>
                  <th className="text-right p-2 font-medium w-24">مدين</th>
                  <th className="text-right p-2 font-medium w-24">دائن</th>
                  <th className="w-10" />
                </tr>
              </thead>
              <tbody>
                {lines.map((line) => (
                  <tr key={line.key} className="border-t">
                    <td className="p-2">
                      <Button
                        type="button"
                        variant={activeLineKey === line.key ? "default" : "outline"}
                        size="sm"
                        className="w-full justify-start text-xs h-8 truncate"
                        onClick={() => {
                          setActiveLineKey(line.key);
                          setLookupQuery("");
                        }}
                      >
                        {line.accountLabel || "اختر حساباً..."}
                      </Button>
                    </td>
                    <td className="p-2">
                      <Input
                        type="number"
                        min={0}
                        step="0.01"
                        className="h-8"
                        value={line.debitAmount}
                        onChange={(e) =>
                          updateLine(line.key, { debitAmount: e.target.value, creditAmount: e.target.value ? "" : line.creditAmount })
                        }
                      />
                    </td>
                    <td className="p-2">
                      <Input
                        type="number"
                        min={0}
                        step="0.01"
                        className="h-8"
                        value={line.creditAmount}
                        onChange={(e) =>
                          updateLine(line.key, { creditAmount: e.target.value, debitAmount: e.target.value ? "" : line.debitAmount })
                        }
                      />
                    </td>
                    <td className="p-2">
                      {lines.length > 2 && (
                        <Button
                          type="button"
                          variant="ghost"
                          size="icon"
                          className="size-8"
                          onClick={() => setLines((p) => p.filter((l) => l.key !== line.key))}
                        >
                          <Trash2 className="size-4 text-destructive" />
                        </Button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Button type="button" variant="outline" size="sm" onClick={() => setLines((p) => [...p, emptyLine()])}>
            <Plus className="size-4 ml-1" />
            إضافة سطر
          </Button>
        </div>

        <div
          className={cn(
            "flex flex-wrap items-center gap-3 rounded-lg border px-3 py-2 text-sm",
            balanced ? "border-emerald-200 bg-emerald-50/80 dark:bg-emerald-950/20" : "border-amber-200 bg-amber-50/80",
          )}
        >
          <Scale className="size-4 shrink-0" />
          <span>مدين: {formatCurrency(totalDebit)}</span>
          <span>دائن: {formatCurrency(totalCredit)}</span>
          <span className={balanced ? "text-emerald-700 font-medium" : "text-amber-700 font-medium"}>
            {balanced ? "متوازن" : `فرق: ${formatCurrency(Math.abs(difference))}`}
          </span>
          {validationError && !balanced && (
            <span className="text-destructive text-xs w-full">{validationError}</span>
          )}
        </div>

        <DialogFooter>
          <Button variant="outline" onClick={() => onOpenChange(false)}>
            إلغاء
          </Button>
          <Button onClick={() => mutation.mutate()} disabled={!canSubmit}>
            حفظ وترحيل القيد
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
