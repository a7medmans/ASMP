import { api } from "./client";

export type PaymentMethod = {
  id: number;
  code: string;
  name: string;
  nameAr?: string | null;
  requiresReference: boolean;
  settlementKind: number;
};

export type PosCustomerCredit = {
  customerId: number;
  creditLimit: number;
  glBalance: number;
  availableCredit: number;
};

export type PosLineInput = {
  productId?: number | null;
  description: string;
  quantity: number;
  unitPrice: number;
  discountAmount?: number;
  taxRate?: number | null;
};

export type PosPaymentInput = {
  paymentMethodId: number;
  amount: number;
  referenceNumber?: string | null;
};

export type PosCheckoutRequest = {
  customerId?: number | null;
  vehicleId?: number | null;
  headerDiscount: number;
  notes?: string | null;
  lines: PosLineInput[];
  payments: PosPaymentInput[];
  holdId?: number | null;
  /** 1 = quick sale, 2 = workshop (visit + order) */
  saleMode?: 1 | 2;
};

export type PosHoldRequest = {
  customerId?: number | null;
  vehicleId?: number | null;
  headerDiscount: number;
  notes?: string | null;
  label?: string | null;
  lines: PosLineInput[];
  holdId?: number | null;
};

export type PosCheckoutResult = {
  invoiceId: number;
  publicId: string;
  invoiceNumber: string;
  grandTotal: number;
  paidAmount: number;
  balanceDue: number;
  paymentStatus: number;
  serviceOrderId?: number | null;
  visitId?: number | null;
};

export type PosHoldListItem = {
  id: number;
  invoiceNumber: string;
  label?: string | null;
  grandTotal: number;
  lineCount: number;
  createdAt: string;
  customerName?: string | null;
};

export type PosHoldDetail = {
  id: number;
  invoiceNumber: string;
  customerId?: number | null;
  vehicleId?: number | null;
  headerDiscount: number;
  notes?: string | null;
  label?: string | null;
  lines: {
    productId?: number | null;
    description: string;
    quantity: number;
    unitPrice: number;
    discountAmount: number;
    taxRate: number;
  }[];
};

export type PosSuggestion = {
  productId: number;
  name: string;
  sellPrice: number;
  taxRate: number;
};

export type PosReceipt = {
  invoiceNumber: string;
  invoiceDate: string;
  branchName: string;
  customerName?: string | null;
  vehiclePlate?: string | null;
  lines: { description: string; quantity: number; unitPrice: number; lineTotal: number }[];
  subtotal: number;
  discountAmount: number;
  taxAmount: number;
  grandTotal: number;
  paidAmount: number;
  payments: { methodName: string; amount: number; referenceNumber?: string | null }[];
};

export function normalizePosReceipt(raw: Partial<PosReceipt> & Pick<PosReceipt, "invoiceNumber">): PosReceipt {
  const payments = raw.payments ?? [];
  const grandTotal = raw.grandTotal ?? 0;
  const paidAmount =
    raw.paidAmount ??
    payments
      .filter((p) => p.methodName !== "على الآجل")
      .reduce((sum, p) => sum + (p.amount ?? 0), 0);

  return {
    invoiceNumber: raw.invoiceNumber,
    invoiceDate: raw.invoiceDate ?? "",
    branchName: raw.branchName ?? "",
    customerName: raw.customerName ?? null,
    vehiclePlate: raw.vehiclePlate ?? null,
    lines: raw.lines ?? [],
    subtotal: raw.subtotal ?? 0,
    discountAmount: raw.discountAmount ?? 0,
    taxAmount: raw.taxAmount ?? 0,
    grandTotal,
    paidAmount,
    payments,
  };
}

export const posApi = {
  paymentMethods: () => api.get<PaymentMethod[]>("/pos/payment-methods").then((r) => r.data),
  customerCredit: (customerId: number) =>
    api.get<PosCustomerCredit>(`/pos/customers/${customerId}/credit`).then((r) => r.data),
  suggestions: (branchId?: number, limit = 8) =>
    api.get<PosSuggestion[]>("/pos/suggestions", { params: { branchId, limit } }).then((r) => r.data),
  holds: (branchId?: number) => api.get<PosHoldListItem[]>("/pos/holds", { params: { branchId } }).then((r) => r.data),
  getHold: (id: number) => api.get<PosHoldDetail>(`/pos/holds/${id}`).then((r) => r.data),
  saveHold: (req: PosHoldRequest, branchId?: number) =>
    api.post<PosHoldDetail>("/pos/holds", req, { params: { branchId } }).then((r) => r.data),
  deleteHold: (id: number) => api.delete(`/pos/holds/${id}`),
  checkout: (req: PosCheckoutRequest, branchId?: number) =>
    api.post<PosCheckoutResult>("/pos/checkout", req, { params: { branchId } }).then((r) => r.data),
  receipt: (invoiceId: number) =>
    api.get<PosReceipt>(`/pos/receipt/${invoiceId}`).then((r) => normalizePosReceipt(r.data)),
};
