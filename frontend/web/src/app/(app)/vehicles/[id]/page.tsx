"use client";

import { useState } from "react";
import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { use } from "react";
import { parseRouteNumericId } from "@/lib/routing/parse-route-id";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowRight, Loader2, Trash2 } from "lucide-react";

import { vehiclesApi, transmissionLabels } from "@/lib/api/vehicles";
import { queryKeys } from "@/lib/query/keys";
import { Button } from "@/components/ui/button";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { ConfirmDialog, LoadingState, toast } from "@/components/shared";
import { VehicleProfileHeader } from "@/components/vehicles/vehicle-profile-header";
import { VehicleMileagePanel } from "@/components/vehicles/vehicle-mileage-panel";
import { VehicleActivityTimeline } from "@/components/vehicles/vehicle-activity-timeline";
import { VehicleWorkTimeline, vehicleWorkTimelineKeys } from "@/components/vehicles/vehicle-work-timeline";
import { VehicleFormDialog } from "@/components/vehicles/vehicle-form-dialog";
import { SalesEntityInvoicesPanel } from "@/components/sales/sales-entity-invoices-panel";

export default function VehicleProfilePage({ params }: PageProps<"/vehicles/[id]">) {
  const { id } = use(params);
  const pathname = usePathname();
  const vehicleId = parseRouteNumericId(id, pathname, "vehicles");
  const router = useRouter();
  const queryClient = useQueryClient();
  const [showEdit, setShowEdit] = useState(false);
  const [showDelete, setShowDelete] = useState(false);

  const { data: profile, isLoading, isError } = useQuery({
    queryKey: queryKeys.vehicles.profile(vehicleId),
    queryFn: () => vehiclesApi.profile(vehicleId),
    enabled: !Number.isNaN(vehicleId),
  });

  const deleteMutation = useMutation({
    mutationFn: () => vehiclesApi.delete(vehicleId),
    onSuccess: () => {
      toast.success("تم حذف المركبة");
      queryClient.invalidateQueries({ queryKey: queryKeys.vehicles.all });
      router.push("/vehicles");
    },
    onError: (e: Error) => toast.error(e.message),
  });

  if (Number.isNaN(vehicleId)) {
    return <div className="text-center py-12 text-muted-foreground">معرّف غير صالح</div>;
  }

  if (isLoading) return <LoadingState label="جارٍ تحميل ملف المركبة..." />;
  if (isError || !profile) {
    return (
      <div className="text-center py-12 space-y-4">
        <p className="text-muted-foreground">المركبة غير موجودة</p>
        <Button asChild variant="outline">
          <Link href="/vehicles">العودة للقائمة</Link>
        </Button>
      </div>
    );
  }

  const { vehicle } = profile;

  return (
    <div className="space-y-6">
      <Button asChild variant="ghost" size="sm" className="gap-2 -ms-2">
        <Link href="/vehicles">
          <ArrowRight className="size-4" />
          العودة للمركبات
        </Link>
      </Button>

      <VehicleProfileHeader
        vehicle={vehicle}
        oilRecommendation={profile.oilRecommendation}
        onEdit={() => setShowEdit(true)}
        onDelete={() => setShowDelete(true)}
      />

      <Tabs defaultValue="overview" className="w-full">
        <TabsList className="flex-wrap h-auto">
          <TabsTrigger value="overview">نظرة عامة</TabsTrigger>
          <TabsTrigger value="work">سجل العمل ({profile.totalWorkEvents})</TabsTrigger>
          <TabsTrigger value="mileage">العداد ({profile.totalMileageLogs})</TabsTrigger>
          <TabsTrigger value="audit">سجل التعديلات ({profile.totalActivities})</TabsTrigger>
          <TabsTrigger value="invoices">الفواتير ({profile.totalInvoices})</TabsTrigger>
        </TabsList>

        <TabsContent value="overview">
          <div className="rounded-xl border bg-card p-5 space-y-3 max-w-xl">
            <h3 className="font-semibold">مواصفات المركبة</h3>
            <Row label="ناقل الحركة" value={vehicle.transmission ? transmissionLabels[vehicle.transmission] : "—"} />
            <Row label="منطقة اللوحة" value={vehicle.plateRegion ?? "—"} />
            <Row label="فترة الزيت" value={`${vehicle.recommendedOilIntervalKm.toLocaleString()} كم / ${vehicle.recommendedOilIntervalDays} يوم`} />
            {vehicle.notes && (
              <div>
                <p className="text-xs text-muted-foreground mb-1">ملاحظات</p>
                <p className="text-sm whitespace-pre-wrap">{vehicle.notes}</p>
              </div>
            )}
          </div>
        </TabsContent>

        <TabsContent value="work">
          <VehicleWorkTimeline vehicleId={vehicleId} />
        </TabsContent>

        <TabsContent value="mileage">
          <VehicleMileagePanel
            vehicleId={vehicleId}
            currentMileage={vehicle.currentMileage}
            initialLogs={profile.recentMileageLogs}
          />
        </TabsContent>

        <TabsContent value="audit">
          <VehicleActivityTimeline
            vehicleId={vehicleId}
            initialActivity={profile.recentActivity}
            title="سجل التعديلات"
            description="تغييرات الملف وقراءات العداد المسجّلة يدوياً"
          />
        </TabsContent>

        <TabsContent value="invoices">
          <SalesEntityInvoicesPanel vehicleId={vehicleId} />
        </TabsContent>
      </Tabs>

      {showEdit && (
        <VehicleFormDialog
          open={showEdit}
          onOpenChange={setShowEdit}
          vehicle={vehicle}
          onSuccess={() => {
            queryClient.invalidateQueries({ queryKey: queryKeys.vehicles.profile(vehicleId) });
            queryClient.invalidateQueries({ queryKey: vehicleWorkTimelineKeys.all(vehicleId) });
          }}
        />
      )}

      <ConfirmDialog
        open={showDelete}
        onOpenChange={setShowDelete}
        title="حذف المركبة"
        description={`هل أنت متأكد من حذف «${vehicle.plateNumber}»؟`}
        confirmText="حذف"
        confirmIcon={deleteMutation.isPending ? <Loader2 className="size-4 animate-spin" /> : <Trash2 className="size-4" />}
        destructive
        loading={deleteMutation.isPending}
        onConfirm={() => deleteMutation.mutate()}
      />
    </div>
  );
}

function Row({ label, value }: { label: string; value: string }) {
  return (
    <div>
      <p className="text-xs text-muted-foreground mb-0.5">{label}</p>
      <p className="text-sm font-medium">{value}</p>
    </div>
  );
}
