"use client";

import { useEffect, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Save } from "lucide-react";
import {
  vehiclesApi,
  fuelTypeLabels,
  transmissionLabels,
  type VehicleDetail,
  type CreateVehicleRequest,
  type FuelType,
  type TransmissionType,
} from "@/lib/api/vehicles";
import { queryKeys } from "@/lib/query/keys";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { Button } from "@/components/ui/button";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import {
  AppDialog,
  FormField,
  FormSection,
  FormActions,
  toast,
} from "@/components/shared";
import { vehicleFormSchema } from "@/lib/validations/vehicle.schema";
import { CustomerLookup } from "@/components/customers/customer-lookup";
import { PlateInput } from "@/components/vehicles/plate-input";
import { QuickCustomerAdd } from "@/components/vehicles/quick-customer-add";
import { guessCustomerSearchFields } from "@/lib/customers/guess-search-fields";
import { VehicleColorSelect } from "@/components/vehicles/vehicle-color-select";
import { VehicleMakeSelect } from "@/components/vehicles/vehicle-make-select";
import { VehicleModelSelect } from "@/components/vehicles/vehicle-model-select";
import {
  DEFAULT_OIL_INTERVAL_DAYS,
  DEFAULT_OIL_INTERVAL_KM,
  MODEL_YEARS,
  OIL_INTERVAL_DAY_OPTIONS,
  OIL_INTERVAL_KM_OPTIONS,
} from "@/lib/vehicles/vehicle-form-options";
import type { CustomerLookupItem } from "@/lib/api/customers";

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  vehicle: VehicleDetail | null;
  defaultCustomerId?: number;
  defaultCustomerName?: string;
  onSuccess?: () => void;
};

type FormState = {
  customerId: number;
  customerName: string;
  plateNumber: string;
  plateRegion: string;
  makeId: string;
  modelId: string;
  makeName: string;
  modelName: string;
  modelYear: string;
  vin: string;
  color: string;
  fuelType: string;
  transmission: string;
  currentMileage: string;
  lastServiceMileage: string;
  lastOilChangeMileage: string;
  lastOilChangeDate: string;
  recommendedOilIntervalKm: string;
  recommendedOilIntervalDays: string;
  notes: string;
  isActive: boolean;
};

const empty = (customerId = 0, customerName = ""): FormState => ({
  customerId,
  customerName,
  plateNumber: "",
  plateRegion: "",
  makeId: "",
  modelId: "",
  makeName: "",
  modelName: "",
  modelYear: "",
  vin: "",
  color: "",
  fuelType: "",
  transmission: "",
  currentMileage: "",
  lastServiceMileage: "",
  lastOilChangeMileage: "",
  lastOilChangeDate: "",
  recommendedOilIntervalKm: String(DEFAULT_OIL_INTERVAL_KM),
  recommendedOilIntervalDays: String(DEFAULT_OIL_INTERVAL_DAYS),
  notes: "",
  isActive: true,
});

export function VehicleFormDialog({
  open,
  onOpenChange,
  vehicle,
  defaultCustomerId,
  defaultCustomerName,
  onSuccess,
}: Props) {
  const queryClient = useQueryClient();
  const isEdit = vehicle !== null;
  const [form, setForm] = useState<FormState>(empty(defaultCustomerId, defaultCustomerName ?? ""));
  const [customerSearch, setCustomerSearch] = useState("");
  const [quickAddOpen, setQuickAddOpen] = useState(false);
  const [quickAddSeed, setQuickAddSeed] = useState({ displayName: "", phone: "" });
  const [errors, setErrors] = useState<Record<string, string>>({});

  const { data: makes } = useQuery({
    queryKey: queryKeys.vehicles.makes,
    queryFn: vehiclesApi.makes,
    enabled: open,
    staleTime: 0,
  });

  const makeIdNum = form.makeId ? Number(form.makeId) : 0;
  const { data: models } = useQuery({
    queryKey: queryKeys.vehicles.models(makeIdNum),
    queryFn: () => vehiclesApi.models(makeIdNum),
    enabled: open && makeIdNum > 0,
    staleTime: 0,
  });

  useEffect(() => {
    if (vehicle) {
      setForm({
        customerId: vehicle.customerId,
        customerName: vehicle.customerName,
        plateNumber: vehicle.plateNumber,
        plateRegion: vehicle.plateRegion ?? "",
        makeId: vehicle.makeId?.toString() ?? "",
        modelId: vehicle.modelId?.toString() ?? "",
        makeName: vehicle.makeName ?? "",
        modelName: vehicle.modelName ?? "",
        modelYear: vehicle.modelYear?.toString() ?? "",
        vin: vehicle.vin ?? "",
        color: vehicle.color ?? "",
        fuelType: vehicle.fuelType?.toString() ?? "",
        transmission: vehicle.transmission?.toString() ?? "",
        currentMileage: vehicle.currentMileage?.toString() ?? "",
        lastServiceMileage: vehicle.lastServiceMileage?.toString() ?? "",
        lastOilChangeMileage: vehicle.lastOilChangeMileage?.toString() ?? "",
        lastOilChangeDate: vehicle.lastOilChangeDate ?? "",
        recommendedOilIntervalKm: vehicle.recommendedOilIntervalKm.toString(),
        recommendedOilIntervalDays: vehicle.recommendedOilIntervalDays.toString(),
        notes: vehicle.notes ?? "",
        isActive: vehicle.isActive,
      });
    } else {
      setForm(empty(defaultCustomerId ?? 0, defaultCustomerName ?? ""));
    }
    setErrors({});
  }, [vehicle, open, defaultCustomerId, defaultCustomerName]);

  const mutation = useMutation({
    mutationFn: async () => {
      const payload: CreateVehicleRequest = {
        customerId: form.customerId,
        plateNumber: form.plateNumber.trim(),
        plateRegion: form.plateRegion.trim() || null,
        makeId: form.makeId ? Number(form.makeId) : null,
        modelId: form.modelId ? Number(form.modelId) : null,
        makeName: form.makeName.trim() || null,
        modelName: form.modelName.trim() || null,
        modelYear: form.modelYear ? Number(form.modelYear) : null,
        vin: form.vin.trim() || null,
        color: form.color.trim() || null,
        fuelType: form.fuelType ? (Number(form.fuelType) as FuelType) : null,
        transmission: form.transmission ? (Number(form.transmission) as TransmissionType) : null,
        currentMileage: form.currentMileage ? Number(form.currentMileage) : null,
        lastServiceMileage: form.lastServiceMileage ? Number(form.lastServiceMileage) : null,
        lastOilChangeMileage: !isEdit && form.lastOilChangeMileage ? Number(form.lastOilChangeMileage) : null,
        lastOilChangeDate: !isEdit && form.lastOilChangeDate ? form.lastOilChangeDate : null,
        recommendedOilIntervalKm: Number(form.recommendedOilIntervalKm) || 5000,
        recommendedOilIntervalDays: Number(form.recommendedOilIntervalDays) || DEFAULT_OIL_INTERVAL_DAYS,
        notes: form.notes.trim() || null,
      };

      if (isEdit && vehicle) {
        return vehiclesApi.update(vehicle.id, {
          ...payload,
          isActive: form.isActive,
        });
      }
      return vehiclesApi.create(payload);
    },
    onSuccess: async (saved) => {
      toast.success(isEdit ? "تم تحديث المركبة" : "تم تسجيل المركبة بنجاح");
      await queryClient.invalidateQueries({ queryKey: queryKeys.vehicles.all });
      await queryClient.refetchQueries({ queryKey: queryKeys.vehicles.makes });
      if (saved.makeId) {
        await queryClient.refetchQueries({
          queryKey: queryKeys.vehicles.models(saved.makeId),
        });
      }
      onOpenChange(false);
      onSuccess?.();
    },
    onError: (err: Error) => toast.error(err.message),
  });

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    const parsed = vehicleFormSchema.safeParse({
      ...form,
      makeId: form.makeId || null,
      modelId: form.modelId || null,
      fuelType: form.fuelType ? Number(form.fuelType) : null,
      transmission: form.transmission ? Number(form.transmission) : null,
      modelYear: form.modelYear || null,
      currentMileage: form.currentMileage || null,
      lastServiceMileage: form.lastServiceMileage || null,
      lastOilChangeMileage: form.lastOilChangeMileage || null,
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

  const handleCustomerSelect = (item: CustomerLookupItem) => {
    setForm((f) => ({ ...f, customerId: item.id, customerName: item.displayName }));
    setCustomerSearch("");
  };

  return (
    <AppDialog
      open={open}
      onOpenChange={onOpenChange}
      title={isEdit ? "تعديل مركبة" : "تسجيل مركبة جديدة"}
      description="أدخل بيانات المركبة وربطها بالعميل."
      size="xl"
    >
      <form onSubmit={handleSubmit} className="space-y-6">
        <div className="space-y-3">
          <FormField label="العميل" htmlFor="customerId" required error={errors.customerId}>
            {form.customerId > 0 ? (
              <div className="flex items-center gap-2">
                <Input value={form.customerName} readOnly className="bg-muted" />
                <Button type="button" variant="outline" size="sm" onClick={() => setForm((f) => ({ ...f, customerId: 0, customerName: "" }))}>
                  تغيير
                </Button>
              </div>
            ) : (
              <div className="space-y-3">
                <CustomerLookup
                  value={customerSearch}
                  onChange={setCustomerSearch}
                  onSelect={handleCustomerSelect}
                  placeholder="ابحث بالاسم أو الجوال..."
                  onRequestAdd={(query) => {
                    setQuickAddSeed(guessCustomerSearchFields(query));
                    setQuickAddOpen(true);
                  }}
                />
                <QuickCustomerAdd
                  hideTrigger
                  open={quickAddOpen}
                  onOpenChange={setQuickAddOpen}
                  initialDisplayName={quickAddSeed.displayName}
                  initialPhone={quickAddSeed.phone}
                  onCreated={(c) => {
                    setForm((f) => ({ ...f, customerId: c.id, customerName: c.displayName }));
                    setCustomerSearch("");
                    setQuickAddOpen(false);
                  }}
                />
              </div>
            )}
          </FormField>
        </div>

        <FormField label="رقم اللوحة" htmlFor="plateNumber" required error={errors.plateNumber}>
          <PlateInput
            value={form.plateNumber}
            onChange={(plateNumber) => {
              setForm({ ...form, plateNumber });
              if (errors.plateNumber) setErrors((e) => ({ ...e, plateNumber: "" }));
            }}
          />
        </FormField>

        <FormSection columns={2}>
          <FormField label="الماركة" htmlFor="makeId">
            <VehicleMakeSelect
              id="makeId"
              makes={makes}
              makeId={form.makeId}
              makeName={form.makeName}
              onChange={({ makeId, makeName }) =>
                setForm({ ...form, makeId, makeName, modelId: "", modelName: "" })
              }
            />
          </FormField>
          <FormField label="الموديل" htmlFor="modelId">
            <VehicleModelSelect
              id="modelId"
              models={models}
              makeId={form.makeId}
              makeName={form.makeName}
              modelId={form.modelId}
              modelName={form.modelName}
              modelsLoading={makeIdNum > 0 && !models}
              onChange={({ modelId, modelName }) => setForm({ ...form, modelId, modelName })}
            />
          </FormField>
          <FormField label="سنة الصنع" htmlFor="modelYear" error={errors.modelYear}>
            <Select value={form.modelYear || "none"} onValueChange={(v) => setForm({ ...form, modelYear: v === "none" ? "" : v })}>
              <SelectTrigger id="modelYear"><SelectValue placeholder="اختر السنة" /></SelectTrigger>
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
            <VehicleColorSelect id="color" value={form.color} onChange={(color) => setForm({ ...form, color })} />
          </FormField>
          <FormField label="VIN" htmlFor="vin" error={errors.vin}>
            <Input id="vin" dir="ltr" maxLength={17} placeholder="17 حرفاً" value={form.vin} onChange={(e) => setForm({ ...form, vin: e.target.value.toUpperCase() })} />
          </FormField>
          <FormField label="نوع الوقود" htmlFor="fuelType">
            <Select value={form.fuelType || "none"} onValueChange={(v) => setForm({ ...form, fuelType: v === "none" ? "" : v })}>
              <SelectTrigger id="fuelType"><SelectValue placeholder="اختر" /></SelectTrigger>
              <SelectContent>
                <SelectItem value="none">—</SelectItem>
                {(Object.entries(fuelTypeLabels) as [string, string][]).map(([k, label]) => (
                  <SelectItem key={k} value={k}>{label}</SelectItem>
                ))}
              </SelectContent>
            </Select>
          </FormField>
          <FormField label="ناقل الحركة" htmlFor="transmission">
            <Select value={form.transmission || "none"} onValueChange={(v) => setForm({ ...form, transmission: v === "none" ? "" : v })}>
              <SelectTrigger id="transmission"><SelectValue placeholder="اختر" /></SelectTrigger>
              <SelectContent>
                <SelectItem value="none">—</SelectItem>
                {(Object.entries(transmissionLabels) as [string, string][]).map(([k, label]) => (
                  <SelectItem key={k} value={k}>{label}</SelectItem>
                ))}
              </SelectContent>
            </Select>
          </FormField>
          <FormField label="قراءة العداد (كم)" htmlFor="currentMileage">
            <Input id="currentMileage" type="number" min={0} dir="ltr" value={form.currentMileage} onChange={(e) => setForm({ ...form, currentMileage: e.target.value })} />
          </FormField>
          <FormField label="آخر صيانة (كم)" htmlFor="lastServiceMileage">
            <Input id="lastServiceMileage" type="number" min={0} dir="ltr" value={form.lastServiceMileage} onChange={(e) => setForm({ ...form, lastServiceMileage: e.target.value })} />
          </FormField>
          {!isEdit && (
            <>
              <FormField label="آخر تغيير زيت (كم)" htmlFor="lastOilChangeMileage">
                <Input id="lastOilChangeMileage" type="number" min={0} dir="ltr" value={form.lastOilChangeMileage} onChange={(e) => setForm({ ...form, lastOilChangeMileage: e.target.value })} />
              </FormField>
              <FormField label="تاريخ آخر تغيير زيت" htmlFor="lastOilChangeDate">
                <Input id="lastOilChangeDate" type="date" dir="ltr" value={form.lastOilChangeDate} onChange={(e) => setForm({ ...form, lastOilChangeDate: e.target.value })} />
              </FormField>
            </>
          )}
          <FormField label="فترة الزيت (كم)" htmlFor="recommendedOilIntervalKm">
            <Select
              value={form.recommendedOilIntervalKm}
              onValueChange={(v) => setForm({ ...form, recommendedOilIntervalKm: v })}
            >
              <SelectTrigger id="recommendedOilIntervalKm">
                <SelectValue placeholder="اختر بالكيلومتر" />
              </SelectTrigger>
              <SelectContent>
                {OIL_INTERVAL_KM_OPTIONS.map((km) => (
                  <SelectItem key={km} value={String(km)}>
                    {km.toLocaleString("ar-SA")} كم
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </FormField>
          <FormField label="فترة الزيت (يوم)" htmlFor="recommendedOilIntervalDays">
            <Select
              value={form.recommendedOilIntervalDays}
              onValueChange={(v) => setForm({ ...form, recommendedOilIntervalDays: v })}
            >
              <SelectTrigger id="recommendedOilIntervalDays">
                <SelectValue placeholder="اختر بالأيام" />
              </SelectTrigger>
              <SelectContent>
                {OIL_INTERVAL_DAY_OPTIONS.map((days) => (
                  <SelectItem key={days} value={String(days)}>
                    {days.toLocaleString("ar-SA")} يوم
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </FormField>
          {isEdit && (
            <FormField label="الحالة" htmlFor="isActive" className="sm:col-span-2">
              <Select value={form.isActive ? "active" : "inactive"} onValueChange={(v) => setForm({ ...form, isActive: v === "active" })}>
                <SelectTrigger id="isActive"><SelectValue /></SelectTrigger>
                <SelectContent>
                  <SelectItem value="active">نشطة</SelectItem>
                  <SelectItem value="inactive">غير نشطة</SelectItem>
                </SelectContent>
              </Select>
            </FormField>
          )}
          <FormField label="ملاحظات" htmlFor="notes" className="sm:col-span-2">
            <Textarea id="notes" rows={3} value={form.notes} onChange={(e) => setForm({ ...form, notes: e.target.value })} />
          </FormField>
        </FormSection>

        <FormActions onCancel={() => onOpenChange(false)} isSubmitting={mutation.isPending} submitLabel={isEdit ? "حفظ التعديلات" : "تسجيل المركبة"}>
          <Button type="submit" disabled={mutation.isPending}>
            <Save className="size-4" />
            {mutation.isPending ? "جارٍ الحفظ..." : isEdit ? "حفظ التعديلات" : "تسجيل المركبة"}
          </Button>
        </FormActions>
      </form>
    </AppDialog>
  );
}
