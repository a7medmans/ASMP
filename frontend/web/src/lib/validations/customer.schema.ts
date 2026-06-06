import { z } from "zod";

const customerFormBase = {
  type: z.union([z.literal(1), z.literal(2)]),
  displayName: z.string().min(1, "اسم العميل مطلوب").max(200),
  displayNameAr: z.string().max(200).optional().nullable(),
  email: z.string().email("البريد الإلكتروني غير صالح").optional().or(z.literal("")),
  taxNumber: z.string().max(50).optional().nullable(),
  notes: z.string().max(2000).optional().nullable(),
  creditLimit: z.coerce.number().min(0, "الحد الائتماني لا يمكن أن يكون سالباً"),
};

const phoneDigitsValid = (v: string) => v.replace(/\D/g, "").length >= 9;

const requiredPhoneSchema = z
  .string()
  .min(1, "رقم الجوال مطلوب")
  .refine(phoneDigitsValid, "رقم الجوال غير صالح (مثال: 05XXXXXXXX)");

const optionalPhoneSchema = z
  .string()
  .optional()
  .refine((v) => !v || phoneDigitsValid(v), "رقم الجوال غير صالح (مثال: 05XXXXXXXX)");

/** إضافة عميل جديد — الجوال إلزامي */
export const createCustomerFormSchema = z.object({
  ...customerFormBase,
  phone: requiredPhoneSchema,
});

/** تعديل عميل — الجوال اختياري */
export const updateCustomerFormSchema = z.object({
  ...customerFormBase,
  phone: optionalPhoneSchema,
});

/** @deprecated استخدم createCustomerFormSchema أو updateCustomerFormSchema */
export const customerFormSchema = updateCustomerFormSchema;

export type CustomerFormValues = z.infer<typeof createCustomerFormSchema>;

export const customerNoteSchema = z.object({
  content: z.string().min(1, "محتوى الملاحظة مطلوب").max(4000),
  isPinned: z.boolean().default(false),
});

export type CustomerNoteFormValues = z.infer<typeof customerNoteSchema>;
