import { z } from "zod";
import { isPlateValid, parsePlateNumber } from "@/lib/vehicles/plate";
import { OIL_INTERVAL_DAY_OPTIONS, OIL_INTERVAL_KM_OPTIONS } from "@/lib/vehicles/vehicle-form-options";

function validatePlateNumber(value: string) {
  const parts = parsePlateNumber(value);
  return isPlateValid(parts);
}

export const vehicleFormSchema = z.object({
  customerId: z.coerce.number().min(1, "العميل مطلوب"),
  plateNumber: z
    .string()
    .min(1, "رقم اللوحة مطلوب")
    .max(24)
    .refine(validatePlateNumber, "أدخل حرفاً واحداً ورقماً واحداً على الأقل"),
  plateRegion: z.string().max(50).optional().nullable(),
  makeId: z.coerce.number().optional().nullable(),
  modelId: z.coerce.number().optional().nullable(),
  makeName: z.string().max(100).optional().nullable(),
  modelName: z.string().max(100).optional().nullable(),
  modelYear: z.coerce.number().min(1980).max(new Date().getFullYear() + 1).optional().nullable(),
  vin: z
    .string()
    .optional()
    .refine((v) => !v || v.trim().length === 17, "رقم الهيكل (VIN) يجب أن يكون 17 حرفاً"),
  color: z.string().max(50).optional().nullable(),
  fuelType: z.union([z.literal(1), z.literal(2), z.literal(3), z.literal(4)]).optional().nullable(),
  transmission: z.union([z.literal(1), z.literal(2)]).optional().nullable(),
  currentMileage: z.coerce.number().min(0).optional().nullable(),
  lastServiceMileage: z.coerce.number().min(0).optional().nullable(),
  lastOilChangeMileage: z.coerce.number().min(0).optional().nullable(),
  lastOilChangeDate: z.string().optional().nullable(),
  recommendedOilIntervalKm: z.coerce
    .number()
    .refine((n) => OIL_INTERVAL_KM_OPTIONS.includes(n), "اختر فترة زيت صالحة بالكيلومتر"),
  recommendedOilIntervalDays: z.coerce
    .number()
    .refine(
      (n) => (OIL_INTERVAL_DAY_OPTIONS as readonly number[]).includes(n),
      "اختر فترة زيت صالحة بالأيام",
    ),
  notes: z.string().max(2000).optional().nullable(),
  isActive: z.boolean().default(true),
});

export type VehicleFormValues = z.infer<typeof vehicleFormSchema>;

export const mileageFormSchema = z.object({
  mileage: z.coerce.number().min(0, "قراءة العداد غير صالحة"),
});

export const oilChangeFormSchema = z.object({
  mileage: z.coerce.number().min(0, "قراءة العداد غير صالحة"),
  date: z.string().min(1, "التاريخ مطلوب"),
});
