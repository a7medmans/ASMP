import { api, type ApiPagedResponse } from "./client";

export type FuelType = 1 | 2 | 3 | 4;
export type TransmissionType = 1 | 2;
export type OilChangeStatus = 0 | 1 | 2 | 3;
export type MileageSourceType = 1 | 2 | 3 | 4;
export type VehicleActivityType = 1 | 2 | 3 | 4 | 5 | 6;

export type VehicleWorkEventType = 1 | 2 | 3 | 4;

export type VehicleWorkLineCategory = 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 | 13 | 14 | 15 | 16 | 17;

export type VehicleWorkLineGroup = {
  category: VehicleWorkLineCategory;
  categoryLabel: string;
  items: string[];
  total: number;
};

export type VehicleWorkTimelineItem = {
  eventKey: string;
  eventType: VehicleWorkEventType;
  title: string;
  subtitle?: string | null;
  referenceNumber?: string | null;
  amount?: number | null;
  mileage?: number | null;
  occurredAt: string;
  entityId?: number | null;
  entityType?: string | null;
  status?: number | null;
  lineCategories: VehicleWorkLineCategory[];
  lineGroups: VehicleWorkLineGroup[];
  linkedInvoiceId?: number | null;
  linkedInvoiceNumber?: string | null;
};

export type VehicleListItem = {
  id: number;
  publicId: string;
  customerId: number;
  customerName: string;
  plateNumber: string;
  makeName?: string | null;
  modelName?: string | null;
  modelYear?: number | null;
  vin?: string | null;
  currentMileage?: number | null;
  fuelType?: FuelType | null;
  isActive: boolean;
  createdAt: string;
};

export type VehicleDetail = {
  id: number;
  publicId: string;
  customerId: number;
  customerName: string;
  makeId?: number | null;
  modelId?: number | null;
  makeName?: string | null;
  modelName?: string | null;
  modelYear?: number | null;
  plateNumber: string;
  plateRegion?: string | null;
  vin?: string | null;
  color?: string | null;
  fuelType?: FuelType | null;
  transmission?: TransmissionType | null;
  currentMileage?: number | null;
  lastServiceMileage?: number | null;
  lastOilChangeMileage?: number | null;
  lastOilChangeDate?: string | null;
  recommendedOilIntervalKm: number;
  recommendedOilIntervalDays: number;
  notes?: string | null;
  isActive: boolean;
  createdAt: string;
  updatedAt?: string | null;
};

export type VehicleLookupItem = {
  id: number;
  publicId: string;
  plateNumber: string;
  makeName?: string | null;
  modelName?: string | null;
  modelYear?: number | null;
  customerName: string;
  customerId: number;
};

export type Make = { id: number; name: string; nameAr?: string | null };
export type Model = { id: number; makeId: number; name: string; nameAr?: string | null };

export type MileageLog = {
  id: number;
  mileage: number;
  sourceType: MileageSourceType;
  recordedAt: string;
  recordedBy?: number | null;
};

export type VehicleActivity = {
  id: number;
  type: VehicleActivityType;
  description: string;
  userId?: number | null;
  createdAt: string;
};

export type OilRecommendation = {
  status: OilChangeStatus;
  kmUntilDue?: number | null;
  daysUntilDue?: number | null;
  nextDueMileage?: number | null;
  nextDueDate?: string | null;
  message: string;
};

export type VehicleProfile = {
  vehicle: VehicleDetail;
  oilRecommendation: OilRecommendation;
  recentMileageLogs: MileageLog[];
  recentActivity: VehicleActivity[];
  totalMileageLogs: number;
  totalActivities: number;
  totalWorkEvents: number;
  totalInvoices: number;
};

export type PagedResult<T> = {
  items: T[];
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
  hasNext: boolean;
  hasPrevious: boolean;
};

export type VehiclesListParams = {
  page?: number;
  pageSize?: number;
  search?: string;
  plate?: string;
  customerId?: number;
  sortBy?: string;
  sortDescending?: boolean;
};

export type CreateVehicleRequest = {
  customerId: number;
  plateNumber: string;
  plateRegion?: string | null;
  makeId?: number | null;
  modelId?: number | null;
  makeName?: string | null;
  modelName?: string | null;
  modelYear?: number | null;
  vin?: string | null;
  color?: string | null;
  fuelType?: FuelType | null;
  transmission?: TransmissionType | null;
  currentMileage?: number | null;
  lastServiceMileage?: number | null;
  lastOilChangeMileage?: number | null;
  lastOilChangeDate?: string | null;
  recommendedOilIntervalKm?: number;
  recommendedOilIntervalDays?: number;
  notes?: string | null;
};

export type UpdateVehicleRequest = Omit<CreateVehicleRequest, "lastOilChangeMileage" | "lastOilChangeDate"> & {
  isActive: boolean;
};

export type VehicleStats = {
  totalVehicles: number;
  activeVehicles: number;
  oilDueSoonCount: number;
  oilOverdueCount: number;
};

export const fuelTypeLabels: Record<FuelType, string> = {
  1: "بنزين",
  2: "ديزل",
  3: "هجين",
  4: "كهربائي",
};

export const transmissionLabels: Record<TransmissionType, string> = {
  1: "يدوي",
  2: "أوتوماتيك",
};

export const oilStatusLabels: Record<OilChangeStatus, string> = {
  0: "غير معروف",
  1: "جيد",
  2: "قريب",
  3: "متأخر",
};

export const mileageSourceLabels: Record<MileageSourceType, string> = {
  1: "يدوي",
  2: "أمر صيانة",
  3: "تغيير زيت",
  4: "تسجيل",
};

export const vehicleActivityLabels: Record<VehicleActivityType, string> = {
  1: "تسجيل",
  2: "تحديث",
  3: "حذف",
  4: "قراءة عداد",
  5: "تغيير زيت",
  6: "صيانة",
};

export const vehicleWorkEventLabels: Record<VehicleWorkEventType, string> = {
  1: "زيارة",
  2: "أمر صيانة",
  3: "تغيير زيت",
  4: "بيع",
};

export const vehicleWorkLineCategoryLabels: Record<VehicleWorkLineCategory, string> = {
  1: "عام",
  2: "زيت",
  3: "فلاتر",
  4: "كفرات",
  5: "فرامل",
  6: "مكيف",
  7: "بطارية",
  8: "كهرباء",
  9: "محرك",
  10: "ناقل حركة",
  11: "تعليق",
  12: "تبريد",
  13: "سوائل",
  14: "قطع غيار",
  15: "أجور",
  16: "تشخيص",
  17: "هيكل",
};

export const vehiclesApi = {
  list: (params: VehiclesListParams = {}) =>
    api
      .get<ApiPagedResponse<VehicleListItem>>("/vehicles", { params })
      .then((r) => r.data as unknown as PagedResult<VehicleListItem>),

  lookup: (q: string, limit = 10) =>
    api.get<VehicleLookupItem[]>("/vehicles/lookup", { params: { q, limit } }).then((r) => r.data),

  byPlate: (plate: string) =>
    api.get<VehicleDetail>("/vehicles/by-plate", { params: { plate } }).then((r) => r.data),

  get: (id: number) => api.get<VehicleDetail>(`/vehicles/${id}`).then((r) => r.data),

  profile: (id: number) => api.get<VehicleProfile>(`/vehicles/${id}/profile`).then((r) => r.data),

  mileage: (id: number, page = 1, pageSize = 20) =>
    api
      .get<ApiPagedResponse<MileageLog>>(`/vehicles/${id}/mileage`, { params: { page, pageSize } })
      .then((r) => r.data as unknown as PagedResult<MileageLog>),

  activity: (id: number, page = 1, pageSize = 20) =>
    api
      .get<ApiPagedResponse<VehicleActivity>>(`/vehicles/${id}/activity`, { params: { page, pageSize } })
      .then((r) => r.data as unknown as PagedResult<VehicleActivity>),

  workTimeline: (id: number, page = 1, pageSize = 20, filter?: number) =>
    api
      .get<ApiPagedResponse<VehicleWorkTimelineItem>>(`/vehicles/${id}/work-timeline`, {
        params: { page, pageSize, filter },
      })
      .then((r) => r.data as unknown as PagedResult<VehicleWorkTimelineItem>),

  makes: () => api.get<Make[]>("/vehicles/makes").then((r) => r.data),

  models: (makeId: number) =>
    api.get<Model[]>(`/vehicles/makes/${makeId}/models`).then((r) => r.data),

  stats: () => api.get<VehicleStats>("/vehicles/stats").then((r) => r.data),

  create: (req: CreateVehicleRequest) =>
    api.post<VehicleDetail>("/vehicles", req).then((r) => r.data),

  update: (id: number, req: UpdateVehicleRequest) =>
    api.put<VehicleDetail>(`/vehicles/${id}`, req).then((r) => r.data),

  delete: (id: number) => api.delete(`/vehicles/${id}`).then(() => undefined),

  recordMileage: (id: number, mileage: number, notes?: string) =>
    api.post<VehicleDetail>(`/vehicles/${id}/mileage`, { mileage, notes }).then((r) => r.data),

  recordOilChange: (id: number, mileage: number, date: string, notes?: string) =>
    api.post<VehicleDetail>(`/vehicles/${id}/oil-change`, { mileage, date, notes }).then((r) => r.data),
};
