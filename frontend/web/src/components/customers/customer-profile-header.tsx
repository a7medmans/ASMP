"use client";

import { Building2, Mail, Phone, Users } from "lucide-react";
import type { CustomerDetail, CustomerReceivablesSummary } from "@/lib/api/customers";
import { formatCurrency, formatDate, cn } from "@/lib/utils";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";

type CustomerProfileHeaderProps = {
  customer: CustomerDetail;
  receivables: CustomerReceivablesSummary;
  onEdit?: () => void;
  onDelete?: () => void;
};

export function CustomerProfileHeader({
  customer,
  receivables,
  onEdit,
  onDelete,
}: CustomerProfileHeaderProps) {
  const { glBalance, lastTransactionAt } = receivables;

  return (
    <div className="rounded-xl border bg-card p-5 lg:p-6">
      <div className="flex flex-col gap-4 lg:flex-row lg:items-start lg:justify-between">
        <div className="space-y-3 min-w-0">
          <div className="flex flex-wrap items-center gap-2">
            <h1 className="text-2xl font-bold truncate">{customer.displayName}</h1>
            {customer.type === 1 ? (
              <Badge variant="secondary">
                <Users className="size-3 me-1" /> فرد
              </Badge>
            ) : (
              <Badge variant="outline">
                <Building2 className="size-3 me-1" /> شركة
              </Badge>
            )}
          </div>
          {customer.displayNameAr && customer.displayNameAr !== customer.displayName && (
            <p className="text-muted-foreground">{customer.displayNameAr}</p>
          )}
          <div className="flex flex-wrap gap-4 text-sm text-muted-foreground">
            {customer.phone && (
              <span className="inline-flex items-center gap-1.5">
                <Phone className="size-4" />
                <span dir="ltr">{customer.phone}</span>
              </span>
            )}
            {customer.email && (
              <span className="inline-flex items-center gap-1.5">
                <Mail className="size-4" />
                <span dir="ltr">{customer.email}</span>
              </span>
            )}
          </div>
        </div>

        <div className="flex gap-2 shrink-0">
          {onEdit && (
            <Button variant="outline" size="sm" onClick={onEdit}>
              تعديل
            </Button>
          )}
          {onDelete && (
            <Button variant="outline" size="sm" className="text-destructive" onClick={onDelete}>
              حذف
            </Button>
          )}
        </div>
      </div>

      <div className="grid grid-cols-2 lg:grid-cols-4 gap-4 mt-6 pt-6 border-t">
        <Stat
          label="رصيد الذمم (GL)"
          value={formatBalanceLabel(glBalance)}
          highlight={glBalance > 0.01}
          warn={glBalance > 0.01}
        />
        <Stat label="الحد الائتماني" value={formatCurrency(customer.creditLimit)} />
        <Stat label="تاريخ الإنشاء" value={formatDate(customer.createdAt)} />
        <Stat
          label="آخر معاملة"
          value={lastTransactionAt ? formatDate(lastTransactionAt) : "—"}
        />
      </div>
    </div>
  );
}

function formatBalanceLabel(glBalance: number): string {
  if (glBalance > 0.01) return `مدين ${formatCurrency(glBalance)}`;
  if (glBalance < -0.01) return `دائن ${formatCurrency(Math.abs(glBalance))}`;
  return formatCurrency(0);
}

function Stat({
  label,
  value,
  highlight,
  warn,
}: {
  label: string;
  value: string;
  highlight?: boolean;
  warn?: boolean;
}) {
  return (
    <div>
      <p className="text-xs text-muted-foreground mb-1">{label}</p>
      <p
        className={cn(
          "font-semibold tabular-nums text-sm",
          highlight && !warn && "text-emerald-600",
          warn && "text-amber-700 dark:text-amber-400",
        )}
      >
        {value}
      </p>
    </div>
  );
}
