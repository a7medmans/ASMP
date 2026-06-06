"use client";

import Link from "next/link";
import { Car, Droplets, Gauge, User } from "lucide-react";
import type { VehicleDetail, OilRecommendation } from "@/lib/api/vehicles";
import { fuelTypeLabels, oilStatusLabels } from "@/lib/api/vehicles";
import { formatDate, cn } from "@/lib/utils";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";

type VehicleProfileHeaderProps = {
  vehicle: VehicleDetail;
  oilRecommendation?: OilRecommendation;
  onEdit?: () => void;
  onDelete?: () => void;
};

const oilStatusColors: Record<number, string> = {
  0: "bg-muted text-muted-foreground",
  1: "bg-emerald-500/10 text-emerald-700 dark:text-emerald-400",
  2: "bg-amber-500/10 text-amber-700 dark:text-amber-400",
  3: "bg-red-500/10 text-red-700 dark:text-red-400",
};

export function VehicleProfileHeader({ vehicle, oilRecommendation, onEdit, onDelete }: VehicleProfileHeaderProps) {
  const vehicleTitle = [vehicle.makeName, vehicle.modelName, vehicle.modelYear].filter(Boolean).join(" ") || "مركبة";

  return (
    <div className="rounded-xl border bg-card p-5 lg:p-6">
      <div className="flex flex-col gap-4 lg:flex-row lg:items-start lg:justify-between">
        <div className="space-y-3 min-w-0">
          <div className="flex flex-wrap items-center gap-2">
            <h1 className="text-2xl font-bold font-mono" dir="ltr">{vehicle.plateNumber}</h1>
            {!vehicle.isActive && <Badge variant="secondary">غير نشطة</Badge>}
            {vehicle.fuelType && (
              <Badge variant="outline">{fuelTypeLabels[vehicle.fuelType]}</Badge>
            )}
          </div>
          <p className="text-muted-foreground">{vehicleTitle}</p>
          <div className="flex flex-wrap gap-4 text-sm text-muted-foreground">
            <Link href={`/customers/${vehicle.customerId}`} className="inline-flex items-center gap-1.5 hover:text-foreground">
              <User className="size-4" />
              {vehicle.customerName}
            </Link>
            {vehicle.vin && (
              <span className="inline-flex items-center gap-1.5 font-mono" dir="ltr">
                VIN: {vehicle.vin}
              </span>
            )}
            {vehicle.color && (
              <span className="inline-flex items-center gap-1.5">
                <Car className="size-4" />
                {vehicle.color}
              </span>
            )}
          </div>
        </div>

        <div className="flex gap-2 shrink-0">
          {onEdit && <Button variant="outline" size="sm" onClick={onEdit}>تعديل</Button>}
          {onDelete && (
            <Button variant="outline" size="sm" className="text-destructive" onClick={onDelete}>حذف</Button>
          )}
        </div>
      </div>

      <div className="grid grid-cols-2 lg:grid-cols-4 gap-4 mt-6 pt-6 border-t">
        <Stat label="قراءة العداد" value={vehicle.currentMileage != null ? `${vehicle.currentMileage.toLocaleString()} كم` : "—"} icon={Gauge} />
        <Stat label="آخر تغيير زيت" value={vehicle.lastOilChangeDate ? formatDate(vehicle.lastOilChangeDate) : "—"} icon={Droplets} />
        <Stat label="آخر صيانة" value={vehicle.lastServiceMileage != null ? `${vehicle.lastServiceMileage.toLocaleString()} كم` : "—"} />
        <Stat label="تاريخ التسجيل" value={formatDate(vehicle.createdAt)} />
      </div>

      {oilRecommendation && (
        <div className={cn("mt-4 rounded-lg border p-4", oilStatusColors[oilRecommendation.status])}>
          <div className="flex flex-wrap items-center gap-2 mb-1">
            <Droplets className="size-4" />
            <span className="font-medium">توصية الزيت: {oilStatusLabels[oilRecommendation.status]}</span>
          </div>
          <p className="text-sm">{oilRecommendation.message}</p>
          <div className="flex flex-wrap gap-4 mt-2 text-xs">
            {oilRecommendation.kmUntilDue != null && (
              <span>{oilRecommendation.kmUntilDue >= 0 ? `متبقي ${oilRecommendation.kmUntilDue.toLocaleString()} كم` : `متأخر ${Math.abs(oilRecommendation.kmUntilDue).toLocaleString()} كم`}</span>
            )}
            {oilRecommendation.daysUntilDue != null && (
              <span>{oilRecommendation.daysUntilDue >= 0 ? `متبقي ${oilRecommendation.daysUntilDue} يوم` : `متأخر ${Math.abs(oilRecommendation.daysUntilDue)} يوم`}</span>
            )}
          </div>
        </div>
      )}
    </div>
  );
}

function Stat({ label, value, icon: Icon }: { label: string; value: string; icon?: React.ComponentType<{ className?: string }> }) {
  return (
    <div>
      <p className="text-xs text-muted-foreground mb-1 flex items-center gap-1">
        {Icon && <Icon className="size-3.5" />}
        {label}
      </p>
      <p className="font-semibold tabular-nums">{value}</p>
    </div>
  );
}
