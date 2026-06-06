import { api, type ApiPagedResponse, API_BASE_URL } from "./client";
import { type PosReceipt, normalizePosReceipt } from "./pos";

export type SalesInvoiceListItem = {
  id: number;
  publicId: string;
  invoiceNumber: string;
  invoiceType: number;
  status: number;
  paymentStatus: number;
  invoiceDate: string;
  customerId?: number | null;
  vehicleId?: number | null;
  customerName?: string | null;
  vehiclePlate?: string | null;
  grandTotal: number;
  paidAmount: number;
  balanceDue: number;
  dueDate?: string | null;
  paymentMethodsSummary?: string | null;
  createdAt: string;
};

export type SalesInvoiceDetail = {
  id: number;
  publicId: string;
  invoiceNumber: string;
  invoiceType: number;
  status: number;
  paymentStatus: number;
  branchId: number;
  customerId?: number | null;
  customerName?: string | null;
  vehicleId?: number | null;
  vehiclePlate?: string | null;
  serviceOrderId?: number | null;
  invoiceDate: string;
  dueDate?: string | null;
  subtotal: number;
  discountAmount: number;
  taxAmount: number;
  grandTotal: number;
  paidAmount: number;
  balanceDue: number;
  notes?: string | null;
  postedAt?: string | null;
  createdAt: string;
  lines: {
    id: number;
    lineNumber: number;
    productId?: number | null;
    description: string;
    quantity: number;
    unitPrice: number;
    discountAmount: number;
    taxRate: number;
    taxAmount: number;
    lineTotal: number;
    returnedQuantity: number;
    returnableQuantity: number;
  }[];
  payments: {
    id: number;
    paymentNumber: string;
    methodName: string;
    methodNameAr?: string | null;
    amount: number;
    paymentDate: string;
    referenceNumber?: string | null;
    createdAt: string;
  }[];
  returns: {
    id: number;
    publicId: string;
    returnNumber: string;
    returnDate: string;
    grandTotal: number;
    reason?: string | null;
    status: number;
  }[];
};

export type SalesPaymentListItem = {
  id: number;
  paymentNumber: string;
  methodName: string;
  customerName?: string | null;
  amount: number;
  paymentDate: string;
  referenceNumber?: string | null;
  invoiceId?: number | null;
  invoiceNumber?: string | null;
  createdAt: string;
};

export type DailySalesReport = {
  from: string;
  to: string;
  branchId: number;
  rows: {
    date: string;
    invoiceCount: number;
    grossSales: number;
    discountTotal: number;
    taxTotal: number;
    netSales: number;
    posCount: number;
    serviceCount: number;
    cogsTotal: number;
    returnsTotal: number;
  }[];
  totalInvoices: number;
  totalGross: number;
  totalDiscount: number;
  totalTax: number;
  totalNet: number;
  totalReturns: number;
  totalCogs: number;
};

export type SalesReturnListItem = {
  id: number;
  returnNumber: string;
  returnDate: string;
  originalInvoiceId: number;
  originalInvoiceNumber: string;
  customerName?: string | null;
  grandTotal: number;
  reason?: string | null;
  status: number;
};

export type SalesReturnDetail = {
  id: number;
  returnNumber: string;
  originalInvoiceId: number;
  originalInvoiceNumber: string;
  returnDate: string;
  reason?: string | null;
  grandTotal: number;
  lines: {
    id: number;
    originalLineId: number;
    description: string;
    quantity: number;
    lineTotal: number;
  }[];
};

export type ReceivablesAgingBucket = {
  key: string;
  label: string;
  invoiceCount: number;
  totalBalance: number;
};

export type ReceivablesAgingReport = {
  buckets: ReceivablesAgingBucket[];
  totalOutstanding: number;
  totalInvoices: number;
  overdueCount: number;
};

export type BnplSettlementListItem = {
  id: number;
  settlementNumber: string;
  status: number;
  paymentMethodId: number;
  methodName: string;
  methodNameAr?: string | null;
  platformReference: string;
  amount: number;
  expectedSettlementDate: string;
  settledDate?: string | null;
  salesInvoiceId: number;
  invoiceNumber: string;
  customerName?: string | null;
  createdAt: string;
};

export const bnplSettlementStatusLabels: Record<number, string> = {
  1: "معلّقة",
  2: "مُسوّاة",
  3: "ملغاة",
};

export type AuditEvent = {
  id: number;
  occurredAt: string;
  userId?: number | null;
  action: string;
  oldValues?: string | null;
  newValues?: string | null;
};

export type PagedResult<T> = {
  items: T[];
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
};

export const invoiceTypeLabels: Record<number, string> = {
  1: "قياسية",
  2: "نقطة بيع",
  3: "أمر خدمة",
};

export const invoiceStatusLabels: Record<number, string> = {
  1: "مسودة",
  2: "مُرحّلة",
  3: "مدفوعة جزئياً",
  4: "مدفوعة",
  5: "ملغاة",
  6: "مُرجعة",
};

export const paymentStatusLabels: Record<number, string> = {
  1: "غير مدفوعة",
  2: "جزئي",
  3: "مدفوعة",
};

export const salesApi = {
  listInvoices: (params: Record<string, unknown> = {}) =>
    api
      .get<ApiPagedResponse<SalesInvoiceListItem>>("/sales/invoices", { params })
      .then((r) => r.data as unknown as PagedResult<SalesInvoiceListItem>),

  getInvoice: (id: number) =>
    api.get<SalesInvoiceDetail>(`/sales/invoices/${id}`).then((r) => r.data),

  printInvoice: (id: number) =>
    api.get<PosReceipt>(`/sales/invoices/${id}/print`).then((r) => normalizePosReceipt(r.data)),

  audit: (id: number) =>
    api.get<AuditEvent[]>(`/sales/invoices/${id}/audit`).then((r) => r.data),

  recordPayment: (id: number, body: { paymentMethodId: number; amount: number; referenceNumber?: string }) =>
    api.post<SalesInvoiceDetail>(`/sales/invoices/${id}/payments`, body).then((r) => r.data),

  voidInvoice: (id: number, reason?: string) =>
    api.post(`/sales/invoices/${id}/void`, { reason }),

  listPayments: (params: Record<string, unknown> = {}) =>
    api
      .get<ApiPagedResponse<SalesPaymentListItem>>("/sales/payments", { params })
      .then((r) => r.data as unknown as PagedResult<SalesPaymentListItem>),

  createReturn: (body: {
    invoiceId: number;
    reason?: string;
    lines: { originalLineId: number; quantity: number }[];
  }) =>
    api.post<{ returnId: number; returnNumber: string; grandTotal: number }>("/sales/returns", body).then((r) => r.data),

  getReturn: (id: number) =>
    api.get<SalesReturnDetail>(`/sales/returns/${id}`).then((r) => r.data),

  listReturns: (params: Record<string, unknown> = {}) =>
    api
      .get<ApiPagedResponse<SalesReturnListItem>>("/sales/returns", { params })
      .then((r) => r.data as unknown as PagedResult<SalesReturnListItem>),

  listBnplSettlements: (params: Record<string, unknown> = {}) =>
    api
      .get<ApiPagedResponse<BnplSettlementListItem>>("/sales/bnpl-settlements", { params })
      .then((r) => r.data as unknown as PagedResult<BnplSettlementListItem>),

  settleBnpl: (id: number, body: { settledDate?: string; bankReference?: string }) =>
    api.post<BnplSettlementListItem>(`/sales/bnpl-settlements/${id}/settle`, body).then((r) => r.data),

  receivablesAging: (params: { branchId?: number } = {}) =>
    api.get<ReceivablesAgingReport>("/sales/reports/aging", { params }).then((r) => r.data),

  dailyReport: (params: { from?: string; to?: string; branchId?: number } = {}) =>
    api.get<DailySalesReport>("/sales/reports/daily", { params }).then((r) => r.data),

  exportInvoicesUrl: (params: Record<string, unknown> = {}) => {
    const q = new URLSearchParams();
    for (const [k, v] of Object.entries(params)) {
      if (v !== undefined && v !== null && v !== "") q.set(k, String(v));
    }
    return `${API_BASE_URL}/api/v1/sales/invoices/export?${q}`;
  },

  exportPaymentsUrl: (params: Record<string, unknown> = {}) => {
    const q = new URLSearchParams();
    for (const [k, v] of Object.entries(params)) {
      if (v !== undefined && v !== null && v !== "") q.set(k, String(v));
    }
    return `${API_BASE_URL}/api/v1/sales/payments/export?${q}`;
  },
};
