"use client";

import { useQuery } from "@tanstack/react-query";
import { Activity } from "lucide-react";
import { vehicleActivityLabels, vehiclesApi, type VehicleActivity } from "@/lib/api/vehicles";
import { queryKeys } from "@/lib/query/keys";
import { formatDate } from "@/lib/utils";
import { Badge } from "@/components/ui/badge";
import { ContentCard, EmptyState, LoadingState } from "@/components/shared";

type VehicleActivityTimelineProps = {
  vehicleId: number;
  initialActivity?: VehicleActivity[];
  title?: string;
  description?: string;
};

const typeColors: Record<number, string> = {
  1: "bg-emerald-500/10 text-emerald-700 dark:text-emerald-400",
  2: "bg-blue-500/10 text-blue-700 dark:text-blue-400",
  3: "bg-red-500/10 text-red-700 dark:text-red-400",
  4: "bg-violet-500/10 text-violet-700 dark:text-violet-400",
  5: "bg-amber-500/10 text-amber-700 dark:text-amber-400",
  6: "bg-orange-500/10 text-orange-700 dark:text-orange-400",
};

export function VehicleActivityTimeline({
  vehicleId,
  initialActivity,
  title = "سجل المركبة",
  description,
}: VehicleActivityTimelineProps) {
  const { data, isLoading } = useQuery({
    queryKey: queryKeys.vehicles.activity(vehicleId, 1),
    queryFn: () => vehiclesApi.activity(vehicleId),
    initialData: initialActivity
      ? {
          items: initialActivity,
          page: 1,
          pageSize: 20,
          totalItems: initialActivity.length,
          totalPages: 1,
          hasNext: false,
          hasPrevious: false,
        }
      : undefined,
  });

  const activities = data?.items ?? [];

  return (
    <ContentCard
      title={title}
      description={description ?? `${data?.totalItems ?? activities.length} حدث`}
    >
      {isLoading ? (
        <LoadingState label="جارٍ تحميل السجل..." />
      ) : activities.length === 0 ? (
        <EmptyState icon={Activity} title="لا يوجد نشاط" description="سيظهر سجل التغييرات هنا" />
      ) : (
        <ol className="relative border-s border-muted ms-3 space-y-6">
          {activities.map((item) => (
            <li key={item.id} className="ms-6">
              <span className="absolute -start-1.5 mt-1.5 size-3 rounded-full bg-primary/30 border-2 border-background" />
              <div className="flex flex-wrap items-center gap-2 mb-1">
                <Badge variant="secondary" className={typeColors[item.type] ?? ""}>
                  {vehicleActivityLabels[item.type]}
                </Badge>
                <time className="text-xs text-muted-foreground">{formatDate(item.createdAt)}</time>
              </div>
              <p className="text-sm">{item.description}</p>
            </li>
          ))}
        </ol>
      )}
    </ContentCard>
  );
}
