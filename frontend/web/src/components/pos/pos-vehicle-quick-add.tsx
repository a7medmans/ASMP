"use client";

import { useEffect, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogFooter,
} from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { FormField, toast } from "@/components/shared";
import { PlateInput } from "@/components/vehicles/plate-input";
import { VehicleColorSelect } from "@/components/vehicles/vehicle-color-select";
import { VehicleMakeSelect } from "@/components/vehicles/vehicle-make-select";
import { VehicleModelSelect } from "@/components/vehicles/vehicle-model-select";
import {
  vehiclesApi,
  type CreateVehicleRequest,
  type VehicleListItem,
} from "@/lib/api/vehicles";
import { queryKeys } from "@/lib/query/keys";
import {
  DEFAULT_OIL_INTERVAL_DAYS,
  DEFAULT_OIL_INTERVAL_KM,
  MODEL_YEARS,
} from "@/lib/vehicles/vehicle-form-options";
import { vehicleFormSchema } from "@/lib/validations/vehicle.schema";

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  customerId: number;
  customerName: string;
  onCreated: (vehicle: VehicleListItem) => void;
};

export function PosVehicleQuickAdd({
  open,
  onOpenChange,
  customerId,
  customerName,
  onCreated,
}: Props) {
  const queryClient = useQueryClient();
  const [plateNumber, setPlateNumber] = useState("");
  const [makeId, setMakeId] = useState("");
  const [modelId, setModelId] = useState("");
  const [makeName, setMakeName] = useState("");
  const [modelName, setModelName] = useState("");
  const [modelYear, setModelYear] = useState("");
  const [color, setColor] = useState("");
  const [errors, setErrors] = useState<Record<string, string>>({});

  const { data: makes } = useQuery({
    queryKey: queryKeys.vehicles.makes,
    queryFn: () => vehiclesApi.makes(),
    enabled: open,
    staleTime: 0,
  });

  const { data: models } = useQuery({
    queryKey: queryKeys.vehicles.models(Number(makeId)),
    queryFn: () => vehiclesApi.models(Number(makeId)),
    enabled: open && !!makeId,
    staleTime: 0,
  });

  useEffect(() => {
    if (!open) return;
    setPlateNumber("");
    setMakeId("");
    setModelId("");
    setMakeName("");
    setModelName("");
    setModelYear("");
    setColor("");
    setErrors({});
  }, [open]);

  const mutation = useMutation({
    mutationFn: async () => {
      const payload: CreateVehicleRequest = {
        customerId,
        plateNumber: plateNumber.trim(),
        plateRegion: null,
        makeId: makeId ? Number(makeId) : null,
        modelId: modelId ? Number(modelId) : null,
        makeName: makeName.trim() || null,
        modelName: modelName.trim() || null,
        modelYear: modelYear ? Number(modelYear) : null,
        color: color.trim() || null,
        recommendedOilIntervalKm: DEFAULT_OIL_INTERVAL_KM,
        recommendedOilIntervalDays: DEFAULT_OIL_INTERVAL_DAYS,
      };
      return vehiclesApi.create(payload);
    },
    onSuccess: async (v) => {
      toast.success("تمت إضافة المركبة");
      await queryClient.invalidateQueries({ queryKey: queryKeys.vehicles.all });
      await queryClient.refetchQueries({ queryKey: queryKeys.vehicles.makes });
      if (v.makeId) {
        await queryClient.refetchQueries({ queryKey: queryKeys.vehicles.models(v.makeId) });
      }
      onCreated({
        id: v.id,
        publicId: v.publicId,
        customerId: v.customerId,
        customerName: v.customerName,
        plateNumber: v.plateNumber,
        makeName: v.makeName,
        modelName: v.modelName,
        modelYear: v.modelYear,
        isActive: v.isActive,
        createdAt: v.createdAt,
      });
      onOpenChange(false);
    },
    onError: (err: Error) => toast.error(err.message),
  });

  const handleSave = () => {
    const parsed = vehicleFormSchema.safeParse({
      customerId,
      plateNumber,
      makeId: makeId || null,
      modelId: modelId || null,
      makeName: makeName || null,
      modelName: modelName || null,
      modelYear: modelYear || null,
      color: color || null,
      recommendedOilIntervalKm: DEFAULT_OIL_INTERVAL_KM,
      recommendedOilIntervalDays: DEFAULT_OIL_INTERVAL_DAYS,
      isActive: true,
    });
    if (!parsed.success) {
      const fieldErrors = parsed.error.flatten().fieldErrors;
      const next: Record<string, string> = {};
      Object.entries(fieldErrors).forEach(([k, v]) => {
        if (v?.[0]) next[k] = v[0];
      });
      setErrors(next);
      return;
    }
    mutation.mutate();
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-lg max-h-[90vh] overflow-y-auto" dir="rtl">
        <DialogHeader>
          <DialogTitle>مركبة سريعة — {customerName}</DialogTitle>
        </DialogHeader>

        <div className="space-y-4">
          <FormField label="رقم اللوحة" htmlFor="plateNumber" required error={errors.plateNumber}>
            <PlateInput
              value={plateNumber}
              onChange={(v) => {
                setPlateNumber(v);
                if (errors.plateNumber) setErrors((e) => ({ ...e, plateNumber: "" }));
              }}
            />
          </FormField>

          <div className="grid gap-3 sm:grid-cols-2">
            <FormField label="الماركة" htmlFor="makeId">
              <VehicleMakeSelect
                id="makeId"
                makes={makes}
                makeId={makeId}
                makeName={makeName}
                onChange={({ makeId: id, makeName: name }) => {
                  setMakeId(id);
                  setMakeName(name);
                  setModelId("");
                  setModelName("");
                }}
              />
            </FormField>
            <FormField label="الموديل" htmlFor="modelId">
              <VehicleModelSelect
                id="modelId"
                models={models}
                makeId={makeId}
                makeName={makeName}
                modelId={modelId}
                modelName={modelName}
                modelsLoading={!!makeId && !models}
                onChange={({ modelId: id, modelName: name }) => {
                  setModelId(id);
                  setModelName(name);
                }}
              />
            </FormField>
            <FormField label="سنة الصنع" htmlFor="modelYear" error={errors.modelYear}>
              <Select
                value={modelYear || "none"}
                onValueChange={(v) => setModelYear(v === "none" ? "" : v)}
              >
                <SelectTrigger id="modelYear">
                  <SelectValue placeholder="اختر" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="none">— اختر —</SelectItem>
                  {MODEL_YEARS.map((y) => (
                    <SelectItem key={y} value={String(y)}>
                      {y}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </FormField>
            <FormField label="اللون" htmlFor="color">
              <VehicleColorSelect id="color" value={color} onChange={setColor} />
            </FormField>
          </div>
        </div>

        <DialogFooter className="gap-2 sm:gap-0">
          <Button type="button" variant="outline" onClick={() => onOpenChange(false)}>
            إلغاء
          </Button>
          <Button type="button" onClick={handleSave} disabled={mutation.isPending}>
            {mutation.isPending ? "جارٍ الحفظ..." : "حفظ واختيار"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
