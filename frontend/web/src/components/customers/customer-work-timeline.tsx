"use client";

import { useState } from "react";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import {
  Briefcase,
  Car,
  CreditCard,
  ExternalLink,
  Receipt,
  RotateCcw,
  Wrench,
} from "lucide-react";

import {
  customersApi,
  workEventCategoryLabels,
  workEventTypeLabels,
  type CustomerWorkEventCategory,
  type CustomerWorkTimelineItem,
} from "@/lib/api/customers";
import { formatCurrency, formatDate } from "@/lib/utils";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { ContentCard, EmptyState, LoadingState } from "@/components/shared";
import { cn } from "@/lib/utils";

type CustomerWorkTimelineProps = {
  customerId: number;
};

/** Local keys — avoids Turbopack HMR stale `queryKeys` exports */
export const customerWorkTimelineKeys = {
  all: (customerId: number) => ["customers", "work-timeline", customerId] as const,
  list: (customerId: number, category: string | number) =>
    ["customers", "work-timeline", customerId, category] as const,
};

type FilterKey = "all" | CustomerWorkEventCategory;

const filters: { key: FilterKey; label: string }[] = [
  { key: "all", label: "الكل" },
  { key: 1, label: "صيانة" },
  { key: 2, label: "مبيعات" },
  { key: 3, label: "مدفوعات" },
  { key: 4, label: "تسويات" },
];

const typeIcons: Record<number, typeof Receipt> = {
  1: Car,
  2: Wrench,
  3: Receipt,
  4: CreditCard,
  5: RotateCcw,
  6: Briefcase,
};

const categoryColors: Record<number, string> = {
  1: "bg-sky-500/10 text-sky-700 dark:text-sky-400",
  2: "bg-violet-500/10 text-violet-700 dark:text-violet-400",
  3: "bg-emerald-500/10 text-emerald-700 dark:text-emerald-400",
  4: "bg-amber-500/10 text-amber-700 dark:text-amber-400",
};

function eventHref(item: CustomerWorkTimelineItem, customerId: number): string | null {
  if (!item.entityId) return null;
  switch (item.entityType) {
    case "invoice":
      return `/sales/${item.entityId}`;
    case "return":
      return `/sales?tab=returns&customerId=${customerId}`;
    case "payment":
      return `/sales?tab=payments&customerId=${customerId}`;
    case "bnplSettlement":
      return `/sales?tab=bnpl&customerId=${customerId}`;
    case "visit":
    case "serviceOrder":
      return "/workshop";
    default:
      return null;
  }
}

export function CustomerWorkTimeline({ customerId }: CustomerWorkTimelineProps) {
  const [filter, setFilter] = useState<FilterKey>("all");
  const category = filter === "all" ? undefined : filter;

  const { data, isLoading } = useQuery({
    queryKey: customerWorkTimelineKeys.list(customerId, category ?? "all"),
    queryFn: () => customersApi.workTimeline(customerId, 1, 50, category),
  });

  const events = data?.items ?? [];

  return (
    <ContentCard
      title="سجل العمل"
      description={`${data?.totalItems ?? events.length} حدث تجاري`}
    >
      <div className="flex flex-wrap gap-2 mb-6">
        {filters.map((f) => (
          <Button
            key={String(f.key)}
            type="button"
            size="sm"
            variant={filter === f.key ? "default" : "outline"}
            onClick={() => setFilter(f.key)}
          >
            {f.label}
          </Button>
        ))}
      </div>

      {isLoading ? (
        <LoadingState label="جارٍ تحميل سجل العمل..." />
      ) : events.length === 0 ? (
        <EmptyState
          icon={Briefcase}
          title="لا توجد أحداث"
          description="ستظهر هنا الزيارات والفواتير والمدفوعات والتسويات"
        />
      ) : (
        <ol className="relative border-s border-muted ms-3 space-y-6">
          {events.map((item) => {
            const Icon = typeIcons[item.eventType] ?? Receipt;
            const href = eventHref(item, customerId);

            return (
              <li key={item.eventKey} className="ms-6">
                <span className="absolute -start-1.5 mt-1.5 size-3 rounded-full bg-primary/30 border-2 border-background" />
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <div className="space-y-1 min-w-0 flex-1">
                    <div className="flex flex-wrap items-center gap-2">
                      <Badge variant="secondary" className={cn("gap-1", categoryColors[item.category])}>
                        <Icon className="size-3" />
                        {workEventCategoryLabels[item.category]}
                      </Badge>
                      <Badge variant="outline">{workEventTypeLabels[item.eventType]}</Badge>
                      <time className="text-xs text-muted-foreground">{formatDate(item.occurredAt)}</time>
                    </div>
                    <p className="text-sm font-medium">{item.title}</p>
                    {item.subtitle && (
                      <p className="text-sm text-muted-foreground">{item.subtitle}</p>
                    )}
                    <div className="flex flex-wrap items-center gap-x-3 gap-y-1 text-xs text-muted-foreground">
                      {item.referenceNumber && (
                        <span dir="ltr">{item.referenceNumber}</span>
                      )}
                      {item.vehiclePlate && (
                        item.vehicleId ? (
                          <Link
                            href={`/vehicles/${item.vehicleId}`}
                            className="text-primary hover:underline"
                          >
                            لوحة: {item.vehiclePlate}
                          </Link>
                        ) : (
                          <span>لوحة: {item.vehiclePlate}</span>
                        )
                      )}
                      {item.amount != null && (
                        <span className="font-medium text-foreground">{formatCurrency(item.amount)}</span>
                      )}
                    </div>
                  </div>
                  {href && (
                    <Button asChild variant="ghost" size="sm" className="shrink-0 gap-1">
                      <Link href={href}>
                        عرض
                        <ExternalLink className="size-3.5" />
                      </Link>
                    </Button>
                  )}
                </div>
              </li>
            );
          })}
        </ol>
      )}
    </ContentCard>
  );
}
