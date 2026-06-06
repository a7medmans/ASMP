"use client";



import { formatCurrency } from "@/lib/utils";

import type { ApAgingReport } from "@/lib/api/purchases";

import { cn } from "@/lib/utils";

import { LoadingState } from "@/components/shared";

import { ContentCard } from "@/components/shared";



type Props = {

  report: ApAgingReport | undefined;

  isLoading: boolean;

  isError?: boolean;

  onBucketClick?: (bucketKey: string) => void;

  selectedBucket?: string | null;

  variant?: "full" | "compact";

};



export function PurchaseApAging({

  report,

  isLoading,

  isError,

  onBucketClick,

  selectedBucket,

  variant = "full",

}: Props) {

  if (isLoading) {

    return (

      <ContentCard className="p-4">

        <LoadingState label="جارٍ تحميل أعمار مستحقات الموردين..." className="py-8" />

      </ContentCard>

    );

  }



  if (isError) {

    return (

      <ContentCard className="p-6 text-center space-y-2">

        <p className="text-sm font-medium">تعذّر تحميل تقرير مستحقات الموردين</p>

        <p className="text-xs text-muted-foreground">
          تأكد أن الخادم محدّث ويعمل، ثم أعد تحميل الصفحة.
        </p>

      </ContentCard>

    );

  }



  if (!report || report.buckets.length === 0) {

    if (variant === "compact") return null;

    return (

      <ContentCard className="p-6 text-center text-sm text-muted-foreground">

        لا توجد مستحقات مفتوحة على الموردين حالياً

        {report && report.totalOutstanding > 0 && (

          <p className="mt-2 text-foreground font-medium">

            إجمالي المستحق: {formatCurrency(report.totalOutstanding)}

          </p>

        )}

      </ContentCard>

    );

  }



  return (

    <div className="rounded-lg border bg-card p-4 space-y-3">

      <div className="flex flex-wrap items-center justify-between gap-2">

        <div>

          <p className="font-medium text-sm">أعمار مستحقات الموردين</p>
          <p className="text-xs text-muted-foreground">
            تصنيف المبالغ المستحقة حسب مدة التأخير عن تاريخ الاستحقاق
          </p>
          <p className="text-xs text-muted-foreground mt-1">
            {report.totalInvoices} فاتورة · إجمالي {formatCurrency(report.totalOutstanding)}
            {report.overdueCount > 0 && ` · ${report.overdueCount} متأخرة`}
          </p>

        </div>

      </div>

      <div className="grid gap-2 sm:grid-cols-2 lg:grid-cols-3">

        {report.buckets.map((b) => (

          <button

            key={b.key}

            type="button"

            className={cn(
              "rounded-md border p-3 text-right text-sm transition-colors hover:bg-muted/50",
              onBucketClick && "cursor-pointer",
              selectedBucket === b.key && "border-primary bg-primary/5 ring-1 ring-primary/30",
            )}

            onClick={() => onBucketClick?.(b.key)}

          >

            <p className="font-medium">{b.label}</p>

            <p className="text-xs text-muted-foreground mt-0.5">{b.invoiceCount} فاتورة</p>

            <p className="text-base font-semibold tabular-nums mt-1">{formatCurrency(b.totalBalance)}</p>

          </button>

        ))}

      </div>

    </div>

  );

}


