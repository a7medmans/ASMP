import { api, unwrapApiData, type ApiPagedResponse } from "./client";

export const visitStatusLabels: Record<number, string> = {
  1: "مسجّل",
  2: "قيد العمل",
  3: "بانتظار الموافقة",
  4: "مكتمل",
  5: "ملغي",
};

export const orderStatusLabels: Record<number, string> = {
  1: "مسودة",
  2: "مجدول",
  3: "قيد التنفيذ",
  4: "بانتظار قطع",
  5: "بانتظار موافقة",
  6: "فحص جودة",
  7: "مكتمل",
  8: "مفوتر",
  9: "ملغي",
};

export const orderPriorityLabels: Record<number, string> = {
  1: "عاجل",
  2: "عادي",
  3: "منخفض",
};

export type WorkshopDashboard = {
  activeVisits: number;
  openServiceOrders: number;
  inProgressOrders: number;
  awaitingParts: number;
  completedToday: number;
  bays: { bayId: number; name: string; bayNumber: number; isOccupied: boolean; currentOrderNumber?: string | null }[];
  ordersByStatus: { status: number; count: number }[];
  recentOrders: {
    id: number;
    publicId: string;
    orderNumber: string;
    status: string;
    vehiclePlate?: string | null;
    technicianName?: string | null;
    grandTotal: number;
  }[];
};

export type VisitListItem = {
  id: number;
  publicId: string;
  visitNumber: string;
  customerId: number;
  customerName: string;
  vehicleId: number;
  vehiclePlate: string;
  status: number;
  checkInAt: string;
  mileageIn?: number | null;
  serviceOrderCount: number;
};

export type ServiceOrderListItem = {
  id: number;
  publicId: string;
  orderNumber: string;
  visitNumber: string;
  status: number;
  priority: number;
  customerName: string;
  vehiclePlate: string;
  technicianName?: string | null;
  bayName?: string | null;
  grandTotal: number;
  promisedAt?: string | null;
  createdAt: string;
};

export type ServiceOrderDetail = {
  id: number;
  orderNumber: string;
  visitId: number;
  visitNumber: string;
  customerId: number;
  customerName: string;
  vehicleId: number;
  vehiclePlate: string;
  status: number;
  priority: number;
  bayId?: number | null;
  assignedTechnicianId?: number | null;
  technicianName?: string | null;
  laborTotal: number;
  partsTotal: number;
  discountAmount: number;
  taxAmount: number;
  grandTotal: number;
  salesInvoiceId?: number | null;
  notes?: string | null;
  lines: {
    id: number;
    lineType: number;
    productId?: number | null;
    productName?: string | null;
    serviceCode?: string | null;
    description: string;
    quantity: number;
    unitPrice: number;
    lineTotal: number;
    inventoryLedgerId?: number | null;
  }[];
  statusHistory: { id: number; fromStatus?: number | null; toStatus: number; changedAt: string; notes?: string | null }[];
  laborEntries: {
    id: number;
    technicianId: number;
    technicianName: string;
    startedAt: string;
    endedAt?: string | null;
    hourlyRate?: number | null;
    hours?: number | null;
    cost?: number | null;
  }[];
};

export type WorkshopService = {
  id: number;
  code: string;
  name: string;
  nameAr?: string | null;
  defaultHours: number;
  defaultPrice: number;
  taxRate: number;
  isActive: boolean;
};

export type Technician = { id: number; displayName: string; username: string };

export type VehicleHistoryOrder = {
  orderId: number;
  orderNumber: string;
  status: number;
  grandTotal: number;
  createdAt: string;
  invoiceId?: number | null;
};

export type VehicleHistoryVisit = {
  visitId: number;
  visitNumber: string;
  checkInAt: string;
  mileageIn?: number | null;
  orders: VehicleHistoryOrder[];
};

export type VehicleServiceHistory = {
  vehicleId: number;
  plateNumber: string;
  visits: VehicleHistoryVisit[];
};

export const workshopApi = {
  dashboard: (params?: { branchId?: number }) =>
    unwrapApiData(api.get<WorkshopDashboard>("/workshop/dashboard", { params })),

  visits: {
    list: (params?: { page?: number; pageSize?: number; search?: string; status?: number; activeOnly?: boolean }) =>
      api.get<ApiPagedResponse<VisitListItem>>("/workshop/visits", { params }).then((r) => r.data),
    checkIn: (body: {
      customerId: number;
      vehicleId: number;
      mileageIn?: number;
      fuelLevel?: number;
      customerComplaint?: string;
    }) => unwrapApiData(api.post<unknown>("/workshop/visits/check-in", body)),
  },

  orders: {
    list: (params?: {
      page?: number;
      pageSize?: number;
      search?: string;
      visitId?: number;
      status?: number;
      technicianId?: number;
    }) => api.get<ApiPagedResponse<ServiceOrderListItem>>("/workshop/service-orders", { params }).then((r) => r.data),
    get: (id: number) =>
      unwrapApiData(api.get<ServiceOrderDetail>(`/workshop/service-orders/${id}`)),
    create: (body: { visitId: number; priority?: number; bayId?: number; assignedTechnicianId?: number; notes?: string }) =>
      unwrapApiData(api.post<ServiceOrderDetail>("/workshop/service-orders", body)),
    updateStatus: (id: number, status: number, notes?: string) =>
      unwrapApiData(
        api.post<ServiceOrderDetail>(`/workshop/service-orders/${id}/status`, { status, notes }),
      ),
    addLine: (id: number, body: {
      lineType: number;
      productId?: number;
      catalogServiceId?: number;
      description: string;
      quantity: number;
      unitPrice: number;
    }) =>
      unwrapApiData(api.post<ServiceOrderDetail>(`/workshop/service-orders/${id}/lines`, body)),
    consumeParts: (id: number) =>
      unwrapApiData(api.post<ServiceOrderDetail>(`/workshop/service-orders/${id}/consume-parts`)),
    invoice: (id: number) =>
      unwrapApiData(api.post<{ invoiceId: number }>(`/workshop/service-orders/${id}/invoice`)),
  },

  services: {
    list: () =>
      unwrapApiData(api.get<WorkshopService[]>("/workshop/services", { params: { activeOnly: true } })),
    create: (body: { code: string; name: string; nameAr?: string; defaultHours: number; defaultPrice: number; taxRate: number; isActive: boolean }) =>
      api.post("/workshop/services", body),
  },

  technicians: () => unwrapApiData(api.get<Technician[]>("/workshop/technicians")),
  bays: () =>
    unwrapApiData(
      api.get<{ id: number; bayNumber: number; name: string; isOccupied: boolean }[]>("/workshop/bays"),
    ),
  vehicleHistory: (vehicleId: number) =>
    unwrapApiData(
      api.get<VehicleServiceHistory>(`/workshop/vehicles/${vehicleId}/history`),
    ),
};
