"use client";

import { useEffect, useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { Building2, Users } from "lucide-react";
import { customersApi, type CustomerType } from "@/lib/api/customers";
import { createCustomerFormSchema } from "@/lib/validations/customer.schema";
import { queryKeys } from "@/lib/query/keys";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { FormField, toast } from "@/components/shared";
import { cn } from "@/lib/utils";

type QuickCustomerAddProps = {
  onCreated: (customer: { id: number; displayName: string; phone?: string }) => void;
  open?: boolean;
  onOpenChange?: (open: boolean) => void;
  initialDisplayName?: string;
  initialPhone?: string;
  /** إخفاء زر «عميل جديد» عند استخدام + من البحث */
  hideTrigger?: boolean;
};

export function QuickCustomerAdd({
  onCreated,
  open: controlledOpen,
  onOpenChange,
  initialDisplayName = "",
  initialPhone = "",
  hideTrigger = false,
}: QuickCustomerAddProps) {
  const queryClient = useQueryClient();
  const [internalOpen, setInternalOpen] = useState(false);
  const open = controlledOpen ?? internalOpen;
  const setOpen = onOpenChange ?? setInternalOpen;

  const [type, setType] = useState<CustomerType>(1);
  const [displayName, setDisplayName] = useState("");
  const [phone, setPhone] = useState("");
  const [nameError, setNameError] = useState<string>();
  const [phoneError, setPhoneError] = useState<string>();

  useEffect(() => {
    if (!open) return;
    setDisplayName(initialDisplayName);
    setPhone(initialPhone);
    setNameError(undefined);
    setPhoneError(undefined);
  }, [open, initialDisplayName, initialPhone]);

  const mutation = useMutation({
    mutationFn: () =>
      customersApi.create({
        type,
        displayName: displayName.trim(),
        displayNameAr: null,
        email: null,
        phone: phone.trim(),
        taxNumber: null,
        notes: null,
        creditLimit: 0,
      }),
    onSuccess: (customer) => {
      toast.success("تم إضافة العميل وربطه بالمركبة");
      queryClient.invalidateQueries({ queryKey: queryKeys.customers.all });
      onCreated({
        id: customer.id,
        displayName: customer.displayName,
        phone: customer.phone ?? undefined,
      });
      setOpen(false);
      setDisplayName("");
      setPhone("");
      setType(1);
    },
    onError: (err: Error) => toast.error(err.message),
  });

  const handleSave = () => {
    const parsed = createCustomerFormSchema.safeParse({
      type,
      displayName,
      phone,
      creditLimit: 0,
    });
    if (!parsed.success) {
      const errors = parsed.error.flatten().fieldErrors;
      setNameError(errors.displayName?.[0]);
      setPhoneError(errors.phone?.[0]);
      return;
    }
    mutation.mutate();
  };

  if (!open) {
    if (hideTrigger) return null;
    return (
      <Button type="button" variant="outline" size="sm" className="gap-1.5" onClick={() => setOpen(true)}>
        عميل جديد
      </Button>
    );
  }

  return (
    <div className="rounded-xl border border-dashed border-primary/40 bg-primary/5 p-4 space-y-4">
      <p className="text-sm font-medium">إضافة عميل سريعة</p>

      <div className="grid grid-cols-2 gap-2" role="radiogroup" aria-label="نوع العميل">
        {([
          { t: 1 as CustomerType, label: "فرد", icon: Users },
          { t: 2 as CustomerType, label: "شركة", icon: Building2 },
        ]).map(({ t, label, icon: Icon }) => (
          <button
            key={t}
            type="button"
            role="radio"
            aria-checked={type === t}
            onClick={() => setType(t)}
            className={cn(
              "flex items-center justify-center gap-2 p-2.5 rounded-lg border text-sm font-medium transition-all",
              type === t ? "border-primary bg-primary/10 text-primary" : "hover:bg-accent",
            )}
          >
            <Icon className="size-4" />
            {label}
          </button>
        ))}
      </div>

      <div className="grid gap-3 sm:grid-cols-2">
        <FormField htmlFor="quick-customer-name" label="الاسم" required error={nameError}>
          <Input
            id="quick-customer-name"
            value={displayName}
            placeholder={type === 2 ? "اسم الشركة" : "اسم العميل"}
            onChange={(e) => {
              setDisplayName(e.target.value);
              if (nameError) setNameError(undefined);
            }}
          />
        </FormField>
        <FormField htmlFor="quick-customer-phone" label="الجوال" required error={phoneError}>
          <Input
            id="quick-customer-phone"
            dir="ltr"
            type="tel"
            placeholder="05XXXXXXXX"
            value={phone}
            onChange={(e) => {
              setPhone(e.target.value);
              if (phoneError) setPhoneError(undefined);
            }}
          />
        </FormField>
      </div>

      <div className="flex flex-wrap gap-2">
        <Button type="button" size="sm" onClick={handleSave} disabled={mutation.isPending}>
          {mutation.isPending ? "جارٍ الحفظ..." : "حفظ العميل وربطه"}
        </Button>
        <Button type="button" size="sm" variant="ghost" onClick={() => setOpen(false)}>
          إلغاء
        </Button>
      </div>
    </div>
  );
}
