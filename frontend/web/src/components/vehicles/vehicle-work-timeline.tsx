"use client";

import { useState } from "react";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import {
  Briefcase,
  Car,
  Droplets,
  ExternalLink,
  Receipt,
  ShoppingBag,
  Wrench,
} from "lucide-react";

import {
  vehiclesApi,
  vehicleWorkEventLabels,
  type VehicleWorkEventType,
  type VehicleWorkTimelineItem,
} from "@/lib/api/vehicles";
import { formatCurrency, formatDate } from "@/lib/utils";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { ContentCard, EmptyState, LoadingState } from "@/components/shared";
import { cn } from "@/lib/utils";

type VehicleWorkTimelineProps = {
  vehicleId: number;
};

/** Local keys — avoids Turbopack HMR stale `queryKeys` exports */
export const vehicleWorkTimelineKeys = {
  all: (vehicleId: number) => ["vehicles", "work-timeline", vehicleId] as const,
  list: (vehicleId: number, filter: string | number) =>
    ["vehicles", "work-timeline", vehicleId, filter] as const,
};

type FilterKey = "all" | number;

const filters: { key: FilterKey; label: string }[] = [
  { key: "all", label: "الكل" },
  { key: 100, label: "زيارات" },
  { key: 101, label: "أوامر" },
  { key: 103, label: "مبيعات" },
  { key: 102, label: "زيت يدوي" },
  { key: 2, label: "زيت" },
  { key: 3, label: "فلاتر" },
  { key: 4, label: "كفرات" },
  { key: 5, label: "فرامل" },
  { key: 6, label: "مكيف" },
  { key: 7, label: "بطارية" },
  { key: 8, label: "كهرباء" },
  { key: 16, label: "تشخيص" },
  { key: 14, label: "قطع" },
];

const typeIcons: Record<VehicleWorkEventType, typeof Car> = {
  1: Car,
  2: Wrench,
  3: Droplets,
  4: ShoppingBag,
};

const categoryColors: Record<number, string> = {
  1: "bg-slate-500/10 text-slate-700 dark:text-slate-300",
  2: "bg-amber-500/10 text-amber-700 dark:text-amber-400",
  3: "bg-orange-500/10 text-orange-700 dark:text-orange-400",
  4: "bg-zinc-500/10 text-zinc-700 dark:text-zinc-300",
  5: "bg-red-500/10 text-red-700 dark:text-red-400",
  6: "bg-sky-500/10 text-sky-700 dark:text-sky-400",
  7: "bg-yellow-500/10 text-yellow-700 dark:text-yellow-400",
  8: "bg-violet-500/10 text-violet-700 dark:text-violet-400",
};

function eventHref(item: VehicleWorkTimelineItem): string | null {
  if (!item.entityId) return null;
  switch (item.entityType) {
    case "serviceOrder":
    case "visit":
      return "/workshop";
    case "invoice":
      return `/sales/${item.entityId}`;
    default:
      return null;
  }
}

function eventLinkLabel(item: VehicleWorkTimelineItem): string {
  if (item.entityType === "invoice") return "الفاتورة";
  return "مركز الخدمة";
}

export function VehicleWorkTimeline({ vehicleId }: VehicleWorkTimelineProps) {
  const [filter, setFilter] = useState<FilterKey>("all");
  const apiFilter = filter === "all" ? undefined : filter;

  const { data, isLoading } = useQuery({
    queryKey: vehicleWorkTimelineKeys.list(vehicleId, filter),
    queryFn: () => vehiclesApi.workTimeline(vehicleId, 1, 50, apiFilter),
  });

  const events = data?.items ?? [];

  return (
    <ContentCard
      title="سجل العمل"
      description={`${data?.totalItems ?? events.length} حدث على المركبة`}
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
          description="ستظهر هنا الزيارات وأوامر الصيانة وتغييرات الزيت"
        />
      ) : (
        <ol className="relative border-s border-muted ms-3 space-y-6">
          {events.map((item) => {
            const Icon = typeIcons[item.eventType] ?? Wrench;
            const href = eventHref(item);

            return (
              <li key={item.eventKey} className="ms-6">
                <span className="absolute -start-1.5 mt-1.5 size-3 rounded-full bg-primary/30 border-2 border-background" />
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <div className="space-y-2 min-w-0 flex-1">
                    <div className="flex flex-wrap items-center gap-2">
                      <Badge variant="secondary" className="gap-1">
                        <Icon className="size-3" />
                        {vehicleWorkEventLabels[item.eventType]}
                      </Badge>
                      <time className="text-xs text-muted-foreground">{formatDate(item.occurredAt)}</time>
                    </div>

                    <p className="text-sm font-medium">{item.title}</p>
                    {item.subtitle && (
                      <p className="text-sm text-muted-foreground leading-relaxed">{item.subtitle}</p>
                    )}

                    {item.lineGroups.length > 0 && (
                      <div className="flex flex-wrap gap-1.5 pt-1">
                        {item.lineGroups.map((group) => (
                          <Badge
                            key={`${item.eventKey}-${group.category}`}
                            variant="outline"
                            className={cn("text-xs", categoryColors[group.category] ?? "")}
                          >
                            {group.categoryLabel}
                            {group.total > 0 ? ` · ${formatCurrency(group.total)}` : ""}
                          </Badge>
                        ))}
                      </div>
                    )}

                    {item.lineGroups.some((g) => g.items.length > 0) && (
                      <ul className="text-xs text-muted-foreground space-y-0.5 ps-1">
                        {item.lineGroups.flatMap((group) =>
                          group.items.map((line, idx) => (
                            <li key={`${item.eventKey}-${group.category}-${idx}`}>
                              <span className="text-foreground/80">{group.categoryLabel}:</span> {line}
                            </li>
                          )),
                        )}
                      </ul>
                    )}

                    <div className="flex flex-wrap items-center gap-x-3 gap-y-1 text-xs text-muted-foreground">
                      {item.referenceNumber && <span dir="ltr">{item.referenceNumber}</span>}
                      {item.linkedInvoiceNumber && item.linkedInvoiceId && (
                        <Link
                          href={`/sales/${item.linkedInvoiceId}`}
                          className="inline-flex items-center gap-1 text-primary hover:underline"
                        >
                          <Receipt className="size-3" />
                          مُفوتر — {item.linkedInvoiceNumber}
                        </Link>
                      )}
                      {item.mileage != null && <span>{item.mileage.toLocaleString()} كم</span>}
                      {item.amount != null && (
                        <span className="font-medium text-foreground">{formatCurrency(item.amount)}</span>
                      )}
                    </div>
                  </div>

                  {href && (
                    <Button asChild variant="ghost" size="sm" className="shrink-0 gap-1">
                      <Link href={href}>
                        {eventLinkLabel(item)}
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
