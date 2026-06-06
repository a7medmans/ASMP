import { api, type ApiPagedResponse } from "./client";

export type CustomerType = 1 | 2;

export type CustomerListItem = {
  id: number;
  publicId: string;
  type: CustomerType;
  displayName: string;
  displayNameAr?: string | null;
  email?: string | null;
  phone?: string | null;
  balance: number;
  creditLimit: number;
  createdAt: string;
};

export type CustomerDetail = CustomerListItem & {
  taxNumber?: string | null;
  notes?: string | null;
  updatedAt?: string | null;
};

export type CustomerLookupItem = {
  id: number;
  publicId: string;
  displayName: string;
  phone?: string | null;
  type: CustomerType;
};

export type CustomerNote = {
  id: number;
  customerId: number;
  content: string;
  isPinned: boolean;
  createdAt: string;
  createdBy?: number | null;
  updatedAt?: string | null;
};

export type CustomerActivityType = 1 | 2 | 3 | 4 | 5 | 6;

export type CustomerActivity = {
  id: number;
  type: CustomerActivityType;
  description: string;
  userId?: number | null;
  userName?: string | null;
  createdAt: string;
};

export type CustomerReceivablesSummary = {
  glBalance: number;
  availableCredit: number;
  openInvoicesBalance: number;
  openInvoiceCount: number;
  overdueBalance: number;
  overdueInvoiceCount: number;
  lastTransactionAt?: string | null;
};

export type CustomerWorkEventCategory = 1 | 2 | 3 | 4;

export type CustomerWorkEventType = 1 | 2 | 3 | 4 | 5 | 6;

export type CustomerWorkTimelineItem = {
  eventKey: string;
  eventType: CustomerWorkEventType;
  category: CustomerWorkEventCategory;
  title: string;
  subtitle?: string | null;
  referenceNumber?: string | null;
  amount?: number | null;
  occurredAt: string;
  entityId?: number | null;
  entityType?: string | null;
  vehiclePlate?: string | null;
  vehicleId?: number | null;
};

export type CustomerProfile = {
  customer: CustomerDetail;
  notes: CustomerNote[];
  recentActivity: CustomerActivity[];
  totalNotes: number;
  totalActivities: number;
  totalInvoices: number;
  totalWorkEvents: number;
  receivables: CustomerReceivablesSummary;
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

export type CustomersListParams = {
  page?: number;
  pageSize?: number;
  search?: string;
  phone?: string;
  sortBy?: string;
  sortDescending?: boolean;
};

export type CreateCustomerRequest = {
  type: CustomerType;
  displayName: string;
  displayNameAr?: string | null;
  email?: string | null;
  phone?: string | null;
  taxNumber?: string | null;
  notes?: string | null;
  creditLimit?: number;
};

export type UpdateCustomerRequest = Omit<CreateCustomerRequest, "type"> & {
  creditLimit: number;
};

export type CustomerStats = {
  totalCustomers: number;
  individualCount: number;
  companyCount: number;
  totalBalance: number;
};

export const customersApi = {
  list: (params: CustomersListParams = {}) =>
    api
      .get<ApiPagedResponse<CustomerListItem>>("/customers", { params })
      .then((r) => r.data as unknown as PagedResult<CustomerListItem>),

  lookup: (q: string, limit = 10) =>
    api
      .get<CustomerLookupItem[]>("/customers/lookup", { params: { q, limit } })
      .then((r) => r.data),

  byPhone: (phone: string) =>
    api.get<CustomerDetail>("/customers/by-phone", { params: { phone } }).then((r) => r.data),

  get: (id: number) =>
    api.get<CustomerDetail>(`/customers/${id}`).then((r) => r.data),

  profile: (id: number) =>
    api.get<CustomerProfile>(`/customers/${id}/profile`).then((r) => r.data),

  notes: (id: number, page = 1, pageSize = 20) =>
    api
      .get<ApiPagedResponse<CustomerNote>>(`/customers/${id}/notes`, { params: { page, pageSize } })
      .then((r) => r.data as unknown as PagedResult<CustomerNote>),

  activity: (id: number, page = 1, pageSize = 20) =>
    api
      .get<ApiPagedResponse<CustomerActivity>>(`/customers/${id}/activity`, { params: { page, pageSize } })
      .then((r) => r.data as unknown as PagedResult<CustomerActivity>),

  workTimeline: (id: number, page = 1, pageSize = 20, category?: CustomerWorkEventCategory) =>
    api
      .get<ApiPagedResponse<CustomerWorkTimelineItem>>(`/customers/${id}/work-timeline`, {
        params: { page, pageSize, category },
      })
      .then((r) => r.data as unknown as PagedResult<CustomerWorkTimelineItem>),

  stats: () =>
    api.get<CustomerStats>("/customers/stats").then((r) => r.data),

  create: (req: CreateCustomerRequest) =>
    api.post<CustomerDetail>("/customers", req).then((r) => r.data),

  update: (id: number, req: UpdateCustomerRequest) =>
    api.put<CustomerDetail>(`/customers/${id}`, req).then((r) => r.data),

  delete: (id: number) => api.delete(`/customers/${id}`).then(() => undefined),

  addNote: (id: number, content: string, isPinned = false) =>
    api.post<CustomerNote>(`/customers/${id}/notes`, { content, isPinned }).then((r) => r.data),

  updateNote: (id: number, noteId: number, content: string, isPinned = false) =>
    api.put<CustomerNote>(`/customers/${id}/notes/${noteId}`, { content, isPinned }).then((r) => r.data),

  deleteNote: (id: number, noteId: number) =>
    api.delete(`/customers/${id}/notes/${noteId}`).then(() => undefined),
};

export const activityTypeLabels: Record<CustomerActivityType, string> = {
  1: "إنشاء",
  2: "تحديث",
  3: "حذف",
  4: "ملاحظة جديدة",
  5: "تعديل ملاحظة",
  6: "حذف ملاحظة",
};

export const workEventCategoryLabels: Record<CustomerWorkEventCategory, string> = {
  1: "صيانة",
  2: "مبيعات",
  3: "مدفوعات",
  4: "تسويات",
};

export const workEventTypeLabels: Record<CustomerWorkEventType, string> = {
  1: "زيارة",
  2: "أمر صيانة",
  3: "فاتورة",
  4: "تحصيل",
  5: "مرتجع",
  6: "تسوية BNPL",
};
