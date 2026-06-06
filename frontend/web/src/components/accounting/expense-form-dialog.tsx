"use client";

import { useEffect, useMemo, useState, type ReactNode } from "react";
import { useMutation, useQuery } from "@tanstack/react-query";
import { Info, Loader2, Receipt } from "lucide-react";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import { Separator } from "@/components/ui/separator";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { accountingApi, type ExpenseDetail } from "@/lib/api/accounting";
import { posApi } from "@/lib/api/pos";
import { queryKeys } from "@/lib/query/keys";
import { todayIso } from "@/lib/accounting/date-presets";
import { expenseCategoryDisplayName } from "@/lib/accounting/expense-category-display";
import { formatCurrency, cn } from "@/lib/utils";
import { toast } from "@/components/shared";

export type ExpenseFormSuccess = {
  id: number;
  expenseNumber: string;
  posted: boolean;
};

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onSuccess: (result: ExpenseFormSuccess) => void;
  canPost: boolean;
  /** عند التعديل: معرّف مصروف مسودة */
  expenseId?: number | null;
  /** حدود فترة الصفحة — للتحذير فقط */
  periodFrom?: string;
  periodTo?: string;
};

type FormState = {
  categoryId: number;
  expenseDate: string;
  amount: string;
  taxAmount: string;
  description: string;
  vendorName: string;
  paymentMethodId: number;
  referenceNumber: string;
  attachmentUrl: string;
};

const emptyForm = (): FormState => ({
  categoryId: 0,
  expenseDate: todayIso(),
  amount: "",
  taxAmount: "0",
  description: "",
  vendorName: "",
  paymentMethodId: 0,
  referenceNumber: "",
  attachmentUrl: "",
});

type FieldErrors = Partial<Record<keyof FormState | "form", string>>;

type AmountEntryMode = "exclusive" | "inclusive";

const VAT_RATE = 0.15;

function roundMoney(n: number) {
  return Math.round(n * 100) / 100;
}

function computeAmounts(
  input: number,
  mode: AmountEntryMode,
  applyVat: boolean,
): { amount: number; taxAmount: number } {
  if (!Number.isFinite(input) || input <= 0) return { amount: 0, taxAmount: 0 };
  if (mode === "inclusive") {
    const gross = input;
    const amount = roundMoney(gross / (1 + VAT_RATE));
    return { amount, taxAmount: roundMoney(gross - amount) };
  }
  if (!applyVat) return { amount: input, taxAmount: 0 };
  const amount = input;
  return { amount, taxAmount: roundMoney(amount * VAT_RATE) };
}

function validateForm(
  form: FormState,
  opts?: { referenceRequired?: boolean },
): FieldErrors {
  const errors: FieldErrors = {};
  if (form.categoryId <= 0) errors.categoryId = "اختر تصنيف المصروف";
  if (!form.description.trim()) errors.description = "البيان مطلوب للقيد المحاسبي";
  const amount = parseFloat(form.amount);
  if (!Number.isFinite(amount) || amount <= 0) errors.amount = "أدخل مبلغاً أكبر من صفر";
  const tax = parseFloat(form.taxAmount);
  if (form.taxAmount.trim() !== "" && (!Number.isFinite(tax) || tax < 0))
    errors.taxAmount = "قيمة ضريبة غير صالحة";
  if (opts?.referenceRequired && form.paymentMethodId > 0 && !form.referenceNumber.trim())
    errors.referenceNumber = "رقم المرجع مطلوب لطريقة الدفع المختارة";
  return errors;
}

function detailToForm(d: ExpenseDetail): FormState {
  return {
    categoryId: d.categoryId,
    expenseDate: d.expenseDate,
    amount: String(d.amount),
    taxAmount: String(d.taxAmount),
    description: d.description,
    vendorName: d.vendorName ?? "",
    paymentMethodId: d.paymentMethodId ?? 0,
    referenceNumber: d.referenceNumber ?? "",
    attachmentUrl: d.attachmentUrl ?? "",
  };
}

function buildPayload(form: FormState) {
  return {
    categoryId: form.categoryId,
    expenseDate: form.expenseDate,
    amount: parseFloat(form.amount),
    taxAmount: parseFloat(form.taxAmount) || 0,
    description: form.description.trim(),
    vendorName: form.vendorName.trim() || undefined,
    paymentMethodId: form.paymentMethodId > 0 ? form.paymentMethodId : undefined,
    referenceNumber: form.referenceNumber.trim() || undefined,
    attachmentUrl: form.attachmentUrl.trim() || undefined,
  };
}

function FieldHint({ error, children }: { error?: string; children?: ReactNode }) {
  if (error)
    return <p className="text-xs text-destructive mt-1">{error}</p>;
  if (children)
    return <p className="text-xs text-muted-foreground mt-1">{children}</p>;
  return null;
}

export function ExpenseFormDialog({
  open,
  onOpenChange,
  onSuccess,
  canPost,
  expenseId,
  periodFrom,
  periodTo,
}: Props) {
  const isEdit = expenseId != null && expenseId > 0;
  const [form, setForm] = useState(emptyForm);
  const [touched, setTouched] = useState(false);
  const [entryMode, setEntryMode] = useState<AmountEntryMode>("exclusive");
  const [inputAmount, setInputAmount] = useState("");
  const [applyVat15, setApplyVat15] = useState(false);
  const [hydratedExpenseId, setHydratedExpenseId] = useState<number | null>(null);

  const editExpenseId = expenseId != null && expenseId > 0 ? expenseId : 0;

  const {
    data: existing,
    isLoading: loadingExisting,
    isError: loadExpenseError,
    error: loadExpenseErrorObj,
  } = useQuery({
    queryKey: queryKeys.accounting.expenseDetail(editExpenseId),
    queryFn: () => accountingApi.expenses.get(editExpenseId),
    enabled: open && isEdit && editExpenseId > 0,
  });

  const editDataReady =
    isEdit &&
    existing != null &&
    Number(existing.id) === editExpenseId;

  useEffect(() => {
    if (open) {
      setTouched(false);
      setHydratedExpenseId(null);
      if (!isEdit) {
        setForm(emptyForm());
        setEntryMode("exclusive");
        setInputAmount("");
        setApplyVat15(false);
      }
      return;
    }
    setForm(emptyForm());
    setEntryMode("exclusive");
    setInputAmount("");
    setApplyVat15(false);
    setTouched(false);
    setHydratedExpenseId(null);
  }, [open, isEdit]);

  useEffect(() => {
    if (!open || !isEdit || !editDataReady || !existing) return;
    setForm(detailToForm(existing));
    setEntryMode("exclusive");
    setApplyVat15(existing.taxAmount > 0);
    setInputAmount(String(existing.amount));
    setHydratedExpenseId(editExpenseId);
  }, [open, isEdit, editDataReady, existing, editExpenseId]);

  useEffect(() => {
    if (!open || !isEdit || !loadExpenseError) return;
    const msg =
      loadExpenseErrorObj instanceof Error
        ? loadExpenseErrorObj.message
        : "تعذّر تحميل بيانات المصروف";
    toast.error(msg);
  }, [open, isEdit, loadExpenseError, loadExpenseErrorObj]);

  const { data: categories = [], isLoading: categoriesLoading } = useQuery({
    queryKey: queryKeys.accounting.expenseCategories,
    queryFn: () => accountingApi.expenses.categories(),
    enabled: open,
  });

  const categoryOptions = useMemo(() => {
    const active = categories.filter((c) => c.isActive);
    if (form.categoryId > 0 && !active.some((c) => c.id === form.categoryId)) {
      const current = categories.find((c) => c.id === form.categoryId);
      if (current) return [...active, current];
    }
    return active;
  }, [categories, form.categoryId]);

  const selectedCategory = useMemo(
    () => categories.find((c) => c.id === form.categoryId),
    [categories, form.categoryId],
  );

  const { data: linkedAccount } = useQuery({
    queryKey: queryKeys.accounting.accountDetail(selectedCategory?.accountId ?? 0),
    queryFn: () => accountingApi.accounts.get(selectedCategory!.accountId!),
    enabled: open && !!selectedCategory?.accountId,
  });

  const { data: paymentMethods = [] } = useQuery({
    queryKey: queryKeys.pos.paymentMethods,
    queryFn: () => posApi.paymentMethods(),
    enabled: open,
  });

  const baseAmount = parseFloat(form.amount) || 0;
  const taxAmount = parseFloat(form.taxAmount) || 0;
  const totalAmount = baseAmount + taxAmount;

  const dateOutOfPeriod =
    periodFrom &&
    periodTo &&
    form.expenseDate &&
    (form.expenseDate < periodFrom || form.expenseDate > periodTo);

  const selectedPayment = paymentMethods.find((m) => m.id === form.paymentMethodId);
  const referenceRequired = selectedPayment?.requiresReference ?? false;

  const errors = useMemo(
    () => validateForm(form, { referenceRequired }),
    [form, referenceRequired],
  );
  const showErrors = touched;
  const valid = Object.keys(errors).length === 0;

  useEffect(() => {
    const raw = inputAmount.trim();
    if (raw === "") {
      if (isEdit && hydratedExpenseId !== editExpenseId) return;
      setForm((f) => (f.amount === "" && f.taxAmount === "0" ? f : { ...f, amount: "", taxAmount: "0" }));
      return;
    }
    const input = parseFloat(raw);
    if (!Number.isFinite(input) || input < 0) return;
    const { amount, taxAmount } = computeAmounts(
      input,
      entryMode,
      entryMode === "inclusive" ? true : applyVat15,
    );
    const nextAmount = String(amount);
    const nextTax = String(taxAmount);
    setForm((f) =>
      f.amount === nextAmount && f.taxAmount === nextTax
        ? f
        : { ...f, amount: nextAmount, taxAmount: nextTax },
    );
  }, [inputAmount, entryMode, applyVat15, isEdit, hydratedExpenseId, editExpenseId]);

  const switchEntryMode = (mode: AmountEntryMode) => {
    if (mode === entryMode) return;
    const input = parseFloat(inputAmount);
    if (Number.isFinite(input) && input > 0) {
      const { amount, taxAmount } = computeAmounts(
        input,
        entryMode,
        entryMode === "inclusive" ? true : applyVat15,
      );
      const gross = roundMoney(amount + taxAmount);
      if (mode === "inclusive") {
        setInputAmount(applyVat15 ? String(gross) : inputAmount);
      } else {
        setInputAmount(String(amount));
        setApplyVat15(taxAmount > 0);
      }
    }
    setEntryMode(mode);
  };

  const hasVatInBreakdown = entryMode === "inclusive" || applyVat15;

  const finish = (detail: ExpenseDetail, posted: boolean) => {
    onOpenChange(false);
    onSuccess({
      id: detail.id,
      expenseNumber: detail.expenseNumber,
      posted,
    });
  };

  const saveDraft = useMutation({
    mutationFn: async () => {
      const payload = buildPayload(form);
      if (isEdit && expenseId) return accountingApi.expenses.update(expenseId, payload);
      return accountingApi.expenses.create(payload);
    },
    onSuccess: (detail) => finish(detail, false),
    onError: (e: Error) => toast.error(e.message),
  });

  const saveAndPost = useMutation({
    mutationFn: async () => {
      const payload = buildPayload(form);
      const saved =
        isEdit && expenseId
          ? await accountingApi.expenses.update(expenseId, payload)
          : await accountingApi.expenses.create(payload);
      if (canPost) return accountingApi.expenses.post(saved.id);
      return saved;
    },
    onSuccess: (detail) => finish(detail, canPost),
    onError: (e: Error) => toast.error(e.message),
  });

  const editBlocking =
    isEdit && (!editDataReady || hydratedExpenseId !== editExpenseId) && !loadExpenseError;
  const busy =
    saveDraft.isPending ||
    saveAndPost.isPending ||
    editBlocking ||
    (isEdit && loadExpenseError);

  const trySubmit = (mode: "draft" | "post") => {
    setTouched(true);
    if (!valid || editBlocking) return;
    if (mode === "draft") saveDraft.mutate();
    else saveAndPost.mutate();
  };

  const patch = (patch: Partial<FormState>) => setForm((f) => ({ ...f, ...patch }));

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent dir="rtl" className="max-w-xl max-h-[90vh] overflow-y-auto">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2">
            <Receipt className="size-5 text-amber-600" />
            {isEdit ? `تعديل مصروف ${existing?.expenseNumber ?? ""}` : "تسجيل مصروف جديد"}
          </DialogTitle>
          <DialogDescription className="text-start leading-relaxed">
            <span className="flex items-start gap-2">
              <Info className="size-4 shrink-0 mt-0.5" />
              <span>
                <strong>مسودة:</strong> حفظ للمراجعة دون قيد محاسبي.
                {canPost && (
                  <>
                    {" "}
                    <strong>حفظ وترحيل:</strong> إنشاء قيد يومية فوراً على حساب التصنيف.
                  </>
                )}
              </span>
            </span>
          </DialogDescription>
        </DialogHeader>

        {editBlocking ? (
          <div className="flex items-center justify-center gap-2 py-12 text-muted-foreground">
            <Loader2 className="size-5 animate-spin" />
            جاري تحميل بيانات المصروف…
          </div>
        ) : isEdit && loadExpenseError ? (
          <div className="py-8 text-center text-sm text-destructive">
            تعذّر تحميل بيانات المصروف للتعديل. أغلق النافذة وحاول مرة أخرى.
          </div>
        ) : (
        <div className="space-y-5">
          <section className="space-y-3">
            <p className="text-sm font-medium text-muted-foreground">التصنيف والتاريخ</p>
            <div className="grid gap-3 sm:grid-cols-2">
              <div className="sm:col-span-2">
                <Label htmlFor="exp-category">تصنيف المصروف</Label>
                <Select
                  value={form.categoryId ? String(form.categoryId) : ""}
                  onValueChange={(v) => patch({ categoryId: Number(v) })}
                  disabled={categoriesLoading || categoryOptions.length === 0}
                >
                  <SelectTrigger id="exp-category" className="mt-1">
                    <SelectValue
                      placeholder={
                        categoriesLoading
                          ? "جاري التحميل..."
                          : categoryOptions.length === 0
                            ? "لا توجد تصنيفات — أضفها من إعدادات المحاسبة"
                            : "اختر التصنيف..."
                      }
                    />
                  </SelectTrigger>
                  <SelectContent>
                    {categoryOptions.map((c) => (
                      <SelectItem key={c.id} value={String(c.id)}>
                        {c.code} — {expenseCategoryDisplayName(c)}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
                <FieldHint error={showErrors ? errors.categoryId : undefined}>
                  {selectedCategory && !selectedCategory.accountId && !linkedAccount
                    ? "تنبيه: التصنيف غير مربوط بحساب — عند الترحيل قد يُستخدم حساب افتراضي (6100)"
                    : linkedAccount
                      ? `يُرحّل على: ${linkedAccount.accountCode} — ${linkedAccount.nameAr ?? linkedAccount.name}`
                      : undefined}
                </FieldHint>
              </div>
              <div>
                <Label htmlFor="exp-date">تاريخ المصروف</Label>
                <Input
                  id="exp-date"
                  type="date"
                  className="mt-1"
                  value={form.expenseDate}
                  onChange={(e) => patch({ expenseDate: e.target.value })}
                />
                {dateOutOfPeriod && (
                  <p className="text-xs text-amber-700 dark:text-amber-400 mt-1">
                    التاريخ خارج فترة التصفية الحالية ({periodFrom} — {periodTo}) — سيظهر المصروف عند
                    توسيع الفترة.
                  </p>
                )}
              </div>
              <div>
                <Label htmlFor="exp-vendor">اسم المورد (اختياري)</Label>
                <Input
                  id="exp-vendor"
                  className="mt-1"
                  value={form.vendorName}
                  onChange={(e) => patch({ vendorName: e.target.value })}
                  placeholder="مورد الخدمة أو البضاعة"
                />
              </div>
            </div>
          </section>

          <Separator />

          <section className="space-y-3">
            <p className="text-sm font-medium text-muted-foreground">المبالغ والضريبة</p>
            <div
              className="inline-flex w-full rounded-lg border bg-muted/40 p-0.5"
              role="group"
              aria-label="طريقة إدخال المبلغ"
            >
              <button
                type="button"
                className={cn(
                  "flex-1 rounded-md px-3 py-2 text-sm font-medium transition-colors",
                  entryMode === "exclusive"
                    ? "bg-background text-foreground shadow-sm"
                    : "text-muted-foreground hover:text-foreground",
                )}
                onClick={() => switchEntryMode("exclusive")}
              >
                غير شامل الضريبة
              </button>
              <button
                type="button"
                className={cn(
                  "flex-1 rounded-md px-3 py-2 text-sm font-medium transition-colors",
                  entryMode === "inclusive"
                    ? "bg-background text-foreground shadow-sm"
                    : "text-muted-foreground hover:text-foreground",
                )}
                onClick={() => switchEntryMode("inclusive")}
              >
                شامل الضريبة
              </button>
            </div>
            <div>
              <Label htmlFor="exp-amount">
                {entryMode === "exclusive" ? "المبلغ قبل الضريبة" : "المبلغ شامل الضريبة"}
              </Label>
              <Input
                id="exp-amount"
                type="number"
                min={0}
                step="0.01"
                inputMode="decimal"
                className="mt-1"
                value={inputAmount}
                onChange={(e) => setInputAmount(e.target.value)}
              />
              <FieldHint error={showErrors ? errors.amount : undefined} />
            </div>
            {entryMode === "exclusive" && (
              <label className="flex items-center gap-2 text-sm cursor-pointer select-none">
                <input
                  id="exp-vat-apply"
                  type="checkbox"
                  className="size-4 rounded border-input"
                  checked={applyVat15}
                  onChange={(e) => setApplyVat15(e.target.checked)}
                />
                <span>أضف ضريبة القيمة المضافة 15%</span>
              </label>
            )}
            <div
              className={cn(
                "rounded-lg border bg-muted/40 px-4 py-3 space-y-2 text-sm",
                totalAmount > 0 && "border-primary/20",
              )}
            >
              <p className="font-medium text-muted-foreground">تفصيل المبلغ</p>
              <div className="flex items-center justify-between gap-4">
                <span className="text-muted-foreground">بدون ضريبة</span>
                <span className="tabular-nums font-medium">{formatCurrency(baseAmount)}</span>
              </div>
              <div className="flex items-center justify-between gap-4">
                <span className="text-muted-foreground">
                  بالضريبة{hasVatInBreakdown ? " (15%)" : ""}
                </span>
                <span className="tabular-nums font-medium">{formatCurrency(taxAmount)}</span>
              </div>
              <Separator className="bg-border/80" />
              <div className="flex items-center justify-between gap-4">
                <span className="font-medium">الإجمالي</span>
                <span className="text-lg font-bold tabular-nums">{formatCurrency(totalAmount)}</span>
              </div>
            </div>
          </section>

          <Separator />

          <section className="space-y-3">
            <p className="text-sm font-medium text-muted-foreground">البيان ومرجع الدفع</p>
            <div>
              <Label htmlFor="exp-desc">البيان / الوصف</Label>
              <Textarea
                id="exp-desc"
                className="mt-1 min-h-[80px] resize-y"
                value={form.description}
                onChange={(e) => patch({ description: e.target.value })}
                placeholder="وصف المصروف — يظهر في القيد المحاسبي والتقارير"
              />
              <FieldHint error={showErrors ? errors.description : undefined} />
            </div>
            <div className="grid gap-3 sm:grid-cols-2">
              <div>
                <Label htmlFor="exp-pay">طريقة الدفع (اختياري)</Label>
                <Select
                  value={form.paymentMethodId ? String(form.paymentMethodId) : ""}
                  onValueChange={(v) =>
                    patch({ paymentMethodId: v ? Number(v) : 0, referenceNumber: "" })
                  }
                >
                  <SelectTrigger id="exp-pay" className="mt-1">
                    <SelectValue placeholder="غير محدد" />
                  </SelectTrigger>
                  <SelectContent>
                    {paymentMethods.map((m) => (
                      <SelectItem key={m.id} value={String(m.id)}>
                        {m.nameAr ?? m.name}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              </div>
              <div>
                <Label htmlFor="exp-ref">
                  رقم المرجع {referenceRequired ? "" : "(اختياري)"}
                </Label>
                <Input
                  id="exp-ref"
                  className="mt-1"
                  value={form.referenceNumber}
                  onChange={(e) => patch({ referenceNumber: e.target.value })}
                  placeholder={referenceRequired ? "مطلوب لطريقة الدفع" : "رقم إيصال أو تحويل"}
                  disabled={!form.paymentMethodId}
                />
                <FieldHint error={showErrors ? errors.referenceNumber : undefined} />
              </div>
              <div className="sm:col-span-2">
                <Label htmlFor="exp-attach">رابط المرفق (اختياري)</Label>
                <Input
                  id="exp-attach"
                  type="url"
                  className="mt-1"
                  dir="ltr"
                  value={form.attachmentUrl}
                  onChange={(e) => patch({ attachmentUrl: e.target.value })}
                  placeholder="https://..."
                />
              </div>
            </div>
          </section>
        </div>
        )}

        <DialogFooter className="flex-col-reverse sm:flex-row gap-2 sm:gap-2">
          <Button variant="outline" onClick={() => onOpenChange(false)} disabled={busy} className="sm:ml-0">
            إلغاء
          </Button>
          <Button
            variant="secondary"
            onClick={() => trySubmit("draft")}
            disabled={busy}
          >
            {saveDraft.isPending ? (
              <Loader2 className="size-4 animate-spin ml-1" />
            ) : null}
            {isEdit ? "حفظ التعديل" : "حفظ كمسودة"}
          </Button>
          {canPost && (
            <Button onClick={() => trySubmit("post")} disabled={busy}>
              {saveAndPost.isPending ? (
                <Loader2 className="size-4 animate-spin ml-1" />
              ) : null}
              {isEdit ? "حفظ وترحيل" : "حفظ وترحيل"}
            </Button>
          )}
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
