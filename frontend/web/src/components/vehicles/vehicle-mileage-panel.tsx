"use client";

import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Gauge, Droplets } from "lucide-react";
import { vehiclesApi, mileageSourceLabels, type MileageLog } from "@/lib/api/vehicles";
import { queryKeys } from "@/lib/query/keys";
import { formatDate } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { ContentCard, EmptyState, FormField, toast } from "@/components/shared";
import { mileageFormSchema, oilChangeFormSchema } from "@/lib/validations/vehicle.schema";

type VehicleMileagePanelProps = {
  vehicleId: number;
  currentMileage?: number | null;
  initialLogs?: MileageLog[];
};

export function VehicleMileagePanel({ vehicleId, currentMileage, initialLogs }: VehicleMileagePanelProps) {
  const queryClient = useQueryClient();
  const [mileage, setMileage] = useState("");
  const [oilMileage, setOilMileage] = useState("");
  const [oilDate, setOilDate] = useState(new Date().toISOString().slice(0, 10));

  const { data } = useQuery({
    queryKey: queryKeys.vehicles.mileage(vehicleId, 1),
    queryFn: () => vehiclesApi.mileage(vehicleId),
    initialData: initialLogs
      ? {
          items: initialLogs,
          page: 1,
          pageSize: 20,
          totalItems: initialLogs.length,
          totalPages: 1,
          hasNext: false,
          hasPrevious: false,
        }
      : undefined,
  });

  const invalidate = () => {
    queryClient.invalidateQueries({ queryKey: queryKeys.vehicles.profile(vehicleId) });
    queryClient.invalidateQueries({ queryKey: queryKeys.vehicles.mileage(vehicleId, 1) });
    queryClient.invalidateQueries({ queryKey: queryKeys.vehicles.activity(vehicleId, 1) });
    queryClient.invalidateQueries({ queryKey: ["vehicles", "work-timeline", vehicleId] });
    queryClient.invalidateQueries({ queryKey: queryKeys.vehicles.all });
  };

  const mileageMutation = useMutation({
    mutationFn: () => vehiclesApi.recordMileage(vehicleId, Number(mileage)),
    onSuccess: () => {
      toast.success("تم تسجيل قراءة العداد");
      setMileage("");
      invalidate();
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const oilMutation = useMutation({
    mutationFn: () => vehiclesApi.recordOilChange(vehicleId, Number(oilMileage), oilDate),
    onSuccess: () => {
      toast.success("تم تسجيل تغيير الزيت");
      setOilMileage("");
      invalidate();
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const handleMileage = () => {
    const parsed = mileageFormSchema.safeParse({ mileage });
    if (!parsed.success) {
      toast.error(parsed.error.flatten().fieldErrors.mileage?.[0] ?? "بيانات غير صالحة");
      return;
    }
    mileageMutation.mutate();
  };

  const handleOilChange = () => {
    const parsed = oilChangeFormSchema.safeParse({ mileage: oilMileage, date: oilDate });
    if (!parsed.success) {
      toast.error("تحقق من قراءة العداد والتاريخ");
      return;
    }
    oilMutation.mutate();
  };

  const logs = data?.items ?? [];

  return (
    <div className="grid gap-4 lg:grid-cols-2">
      <ContentCard title="تسجيل قراءة" description={currentMileage != null ? `الحالية: ${currentMileage.toLocaleString()} كم` : undefined}>
        <div className="space-y-3">
          <FormField label="قراءة العداد (كم)" htmlFor="mileage">
            <Input id="mileage" type="number" min={currentMileage ?? 0} dir="ltr" value={mileage} onChange={(e) => setMileage(e.target.value)} />
          </FormField>
          <Button size="sm" disabled={!mileage || mileageMutation.isPending} onClick={handleMileage}>
            <Gauge className="size-4" />
            تسجيل القراءة
          </Button>
        </div>
      </ContentCard>

      <ContentCard title="تسجيل تغيير زيت">
        <div className="space-y-3">
          <FormField label="قراءة العداد (كم)" htmlFor="oilMileage">
            <Input id="oilMileage" type="number" min={0} dir="ltr" value={oilMileage} onChange={(e) => setOilMileage(e.target.value)} />
          </FormField>
          <FormField label="التاريخ" htmlFor="oilDate">
            <Input id="oilDate" type="date" dir="ltr" value={oilDate} onChange={(e) => setOilDate(e.target.value)} />
          </FormField>
          <Button size="sm" disabled={!oilMileage || oilMutation.isPending} onClick={handleOilChange}>
            <Droplets className="size-4" />
            تسجيل تغيير الزيت
          </Button>
        </div>
      </ContentCard>

      <ContentCard title="سجل القراءات" description={`${data?.totalItems ?? logs.length} قراءة`} className="lg:col-span-2">
        {logs.length === 0 ? (
          <EmptyState title="لا توجد قراءات" description="سجّل أول قراءة للعداد" />
        ) : (
          <ul className="space-y-2">
            {logs.map((log) => (
              <li key={log.id} className="flex items-center justify-between gap-2 rounded-lg border px-4 py-3 text-sm">
                <div>
                  <p className="font-medium tabular-nums">{log.mileage.toLocaleString()} كم</p>
                  <p className="text-xs text-muted-foreground">{mileageSourceLabels[log.sourceType]}</p>
                </div>
                <time className="text-xs text-muted-foreground">{formatDate(log.recordedAt)}</time>
              </li>
            ))}
          </ul>
        )}
      </ContentCard>
    </div>
  );
}
