import { api, API_BASE_URL, type ApiPagedResponse } from "./client";



export type SupplierLookupItem = {

  id: number;

  code: string;

  name: string;

  nameAr?: string | null;

  phone?: string | null;

};



export type SupplierListItem = {

  id: number;

  publicId: string;

  code: string;

  name: string;

  nameAr?: string | null;

  phone?: string | null;

  isActive: boolean;

  balance: number;

};



export type SupplierDetail = SupplierListItem & {

  contactPerson?: string | null;

  email?: string | null;

  taxNumber?: string | null;

  paymentTermsDays: number;

  notes?: string | null;

  creditLimit: number;

  createdAt: string;

};



export type PurchaseInvoiceListItem = {

  id: number;

  publicId: string;

  invoiceNumber: string;

  supplierInvoiceNumber?: string | null;

  supplierName: string;

  supplierId: number;

  invoiceDate: string;

  dueDate?: string | null;

  status: number;

  grandTotal: number;

  paidAmount: number;

  balanceDue: number;

  attachmentUrl?: string | null;

};



export type PurchaseReturnSummary = {

  id: number;

  returnNumber: string;

  returnDate: string;

  grandTotal: number;

  reason?: string | null;

  journalEntryId?: number | null;

};



export type PurchaseInvoiceDetail = {

  id: number;

  invoiceNumber: string;

  supplierInvoiceNumber?: string | null;

  supplierId: number;

  supplierName: string;

  branchId?: number;

  status: number;

  invoiceDate: string;

  dueDate?: string | null;

  subtotal: number;

  taxAmount: number;

  grandTotal: number;

  paidAmount: number;

  balanceDue: number;

  supplierCreditAmount?: number;

  attachmentUrl?: string | null;

  notes?: string | null;

  postedAt?: string | null;

  journalEntryId?: number | null;

  lines: {

    id: number;

    lineNumber?: number;

    productId: number;

    productName: string;

    sku?: string | null;

    quantity: number;

    unitCost: number;

    taxRate: number;

    taxAmount?: number;

    lineTotal: number;

    returnableQuantity?: number;

    inventoryLedgerId?: number | null;

    poLineId?: number | null;

    grnLineId?: number | null;

    inventoryMovement?: {
      ledgerId: number;
      transactionType: number;
      referenceType: string;
      referenceId: number;
      quantityDelta: number;
      unitCost: number;
      quantityAfter: number;
      wacAfter: number;
      occurredAt: string;
    } | null;

  }[];

  payments: {

    id: number;

    paymentNumber: string;

    methodName: string;

    amount: number;

    paymentDate: string;

    referenceNumber?: string | null;

    journalEntryId?: number | null;

    paymentType: number;

  }[];

  returns?: PurchaseReturnSummary[];

  purchaseOrderId?: number | null;
  orderNumber?: string | null;
  goodsReceiptId?: number | null;
  grnNumber?: string | null;
  match?: ThreeWayMatchReport | null;

};

export type PurchaseOrderListItem = {
  id: number;
  orderNumber: string;
  supplierName: string;
  orderDate: string;
  status: number;
  grandTotal: number;
  receivedPercent: number;
};

export type PurchaseOrderDetail = {
  id: number;
  orderNumber: string;
  supplierId: number;
  supplierName: string;
  status: number;
  orderDate: string;
  expectedDeliveryDate?: string | null;
  subtotal: number;
  taxAmount: number;
  grandTotal: number;
  notes?: string | null;
  lines: {
    id: number;
    productId: number;
    productName: string;
    sku?: string | null;
    quantity: number;
    unitCost: number;
    taxRate: number;
    receivedQuantity: number;
    remainingQuantity: number;
  }[];
  receipts: { id: number; grnNumber: string; receiptDate: string; status: number; totalQuantity: number }[];
};

export type GoodsReceiptListItem = {
  id: number;
  grnNumber: string;
  orderNumber: string;
  supplierName: string;
  receiptDate: string;
  status: number;
  totalQuantity: number;
};

export type GoodsReceiptDetail = {
  id: number;
  grnNumber: string;
  purchaseOrderId: number;
  orderNumber: string;
  supplierName: string;
  status: number;
  receiptDate: string;
  notes?: string | null;
  lines: {
    id: number;
    poLineId: number;
    productId: number;
    productName: string;
    quantity: number;
    unitCost: number;
    poQuantity: number;
    poUnitCost: number;
  }[];
};

export type ThreeWayMatchLine = {
  poLineId: number;
  productName: string;
  sku?: string | null;
  orderedQty: number;
  receivedQty: number;
  invoicedQty: number;
  poUnitCost: number;
  invoiceUnitCost: number;
  qtyMismatch: boolean;
  priceMismatch: boolean;
};

export type ThreeWayMatchReport = {
  purchaseOrderId?: number | null;
  orderNumber?: string | null;
  goodsReceiptId?: number | null;
  grnNumber?: string | null;
  invoiceId?: number | null;
  invoiceNumber?: string | null;
  isFullyMatched: boolean;
  lines: ThreeWayMatchLine[];
  alerts: string[];
};

export const purchaseOrderStatusLabels: Record<number, string> = {
  1: "مسودة",
  2: "معتمد",
  3: "استلام جزئي",
  4: "مستلم بالكامل",
  5: "ملغي",
};

export const grnStatusLabels: Record<number, string> = {
  1: "مسودة",
  2: "مُرحّل",
  3: "ملغي",
};



export type ApAgingBucket = {

  key: string;

  label: string;

  invoiceCount: number;

  totalBalance: number;

};



export type ApAgingReport = {

  buckets: ApAgingBucket[];

  totalOutstanding: number;

  totalInvoices: number;

  overdueCount: number;

};

export type ReorderSuggestion = {
  productId: number;
  sku: string;
  productName: string;
  quantityOnHand: number;
  minStockLevel: number;
  suggestedQty: number;
  lastSupplierId?: number | null;
  lastSupplierName?: string | null;
  lastUnitCost?: number | null;
};

export type PurchasePriceVariance = {
  productId: number;
  productName: string;
  newCost: number;
  baselineCost: number;
  baselineSource: string;
  variancePercent: number;
  exceedsThreshold: boolean;
};



export type PurchaseLineInput = { productId: number; quantity: number; unitCost: number; taxRate?: number };



export const purchaseStatusLabels: Record<number, string> = {

  1: "مسودة",

  2: "مُرحّلة",

  3: "مدفوعة جزئياً",

  4: "مدفوعة",

  5: "ملغاة",

  6: "مرتجعة",

};



export type SupplierCredit = {
  supplierId: number;
  branchBalance: number;
  glBalance: number;
  availableCredit: number;
};

export type PagedResult<T> = {

  items: T[];

  page: number;

  pageSize: number;

  totalItems: number;

  totalPages: number;

};



export const purchasesApi = {

  suppliers: {

    list: (params: Record<string, unknown> = {}) =>

      api.get<ApiPagedResponse<SupplierListItem>>("/purchases/suppliers", { params }).then((r) => r.data as unknown as PagedResult<SupplierListItem>),

    lookup: (q: string) => api.get<SupplierLookupItem[]>("/purchases/suppliers/lookup", { params: { q } }).then((r) => r.data),

    get: (id: number, branchId?: number) => api.get<SupplierDetail>(`/purchases/suppliers/${id}`, { params: { branchId } }).then((r) => r.data),

    create: (body: Record<string, unknown>) => api.post<SupplierDetail>("/purchases/suppliers", body).then((r) => r.data),

    update: (id: number, body: Record<string, unknown>) => api.put<SupplierDetail>(`/purchases/suppliers/${id}`, body).then((r) => r.data),

    delete: (id: number) => api.delete(`/purchases/suppliers/${id}`),

    history: (id: number, params: Record<string, unknown> = {}) =>

      api.get<ApiPagedResponse<PurchaseInvoiceListItem>>(`/purchases/suppliers/${id}/history`, { params }).then((r) => r.data as unknown as PagedResult<PurchaseInvoiceListItem>),

    credit: (id: number, branchId?: number) =>
      api.get<SupplierCredit>(`/purchases/suppliers/${id}/credit`, { params: { branchId } }).then((r) => r.data),

    refund: (id: number, body: { paymentMethodId: number; amount: number; referenceNumber?: string }, branchId?: number) =>
      api.post<{ paymentId: number; paymentNumber: string; amount: number; remainingCredit: number }>(
        `/purchases/suppliers/${id}/refunds`,
        body,
        { params: { branchId } },
      ).then((r) => r.data),

  },

  invoices: {

    list: (params: Record<string, unknown> = {}) =>

      api.get<ApiPagedResponse<PurchaseInvoiceListItem>>("/purchases/invoices", { params }).then((r) => r.data as unknown as PagedResult<PurchaseInvoiceListItem>),

    get: (id: number) => api.get<PurchaseInvoiceDetail>(`/purchases/invoices/${id}`).then((r) => r.data),

    suggestSupplierNumber: (params?: { branchId?: number; excludeInvoiceId?: number }) =>
      api
        .get<string>("/purchases/supplier-invoice-ref/suggest", { params })
        .then((r) => r.data),

    saveDraft: (body: Record<string, unknown>, branchId?: number, invoiceId?: number) =>

      api.post<PurchaseInvoiceDetail>("/purchases/invoices/draft", body, { params: { branchId, invoiceId } }).then((r) => r.data),

    post: (body: Record<string, unknown>, branchId?: number) =>

      api.post<PurchaseInvoiceDetail>("/purchases/invoices/post", body, { params: { branchId } }).then((r) => r.data),

    pay: (id: number, body: { paymentMethodId: number; amount: number; referenceNumber?: string }) =>

      api.post<PurchaseInvoiceDetail>(`/purchases/invoices/${id}/payments`, body).then((r) => r.data),

    applyCredit: (id: number, body: { amount: number }) =>
      api.post<PurchaseInvoiceDetail>(`/purchases/invoices/${id}/apply-credit`, body).then((r) => r.data),

    void: (id: number, reason?: string) =>

      api.post(`/purchases/invoices/${id}/void`, { reason }),

    payBulk: (body: {
      supplierId: number;
      paymentMethodId: number;
      amount: number;
      referenceNumber?: string;
      allocations: { invoiceId: number; amount: number }[];
    }) =>
      api.post<{ paymentId: number; paymentNumber: string; totalAmount: number; invoiceCount: number }>(
        "/purchases/payments/bulk",
        body,
      ).then((r) => r.data),

  },

  intelligence: {
    reorderSuggestions: () =>
      api.get<ReorderSuggestion[]>("/purchases/intelligence/reorder-suggestions").then((r) => r.data),

    checkPriceVariance: (body: {
      supplierId: number;
      lines: { productId: number; unitCost: number }[];
    }) =>
      api.post<PurchasePriceVariance[]>("/purchases/intelligence/price-variance", body).then((r) => r.data),
  },

  exportInvoicesUrl: (params: Record<string, unknown> = {}) => {
    const q = new URLSearchParams();
    for (const [k, v] of Object.entries(params)) {
      if (v !== undefined && v !== null && v !== "") q.set(k, String(v));
    }
    return `${API_BASE_URL}/api/v1/purchases/invoices/export?${q}`;
  },

  createReturn: (body: {

    invoiceId: number;

    reason?: string;

    lines: { originalLineId: number; quantity: number }[];

  }) =>

    api

      .post<{ returnId: number; returnNumber: string; grandTotal: number }>("/purchases/returns", body)

      .then((r) => r.data),

  apAging: (params: { branchId?: number } = {}) =>

    api.get<ApAgingReport>("/purchases/reports/aging", { params }).then((r) => r.data),

  report: (params: { from?: string; to?: string; branchId?: number } = {}) =>

    api.get<{

      totalInvoices: number;

      totalPurchases: number;

      totalTax: number;

      totalPaid: number;

      rows: { date: string; invoiceCount: number; totalPurchases: number; taxTotal: number; paidTotal: number }[];

      topSuppliers: { supplierId: number; supplierName: string; totalPurchases: number }[];

    }>("/purchases/reports", { params }).then((r) => r.data),

  orders: {
    list: (params: Record<string, unknown> = {}) =>
      api.get<ApiPagedResponse<PurchaseOrderListItem>>("/purchases/orders", { params }).then((r) => r.data as unknown as PagedResult<PurchaseOrderListItem>),
    get: (id: number) => api.get<PurchaseOrderDetail>(`/purchases/orders/${id}`).then((r) => r.data),
    saveDraft: (body: Record<string, unknown>, branchId?: number, orderId?: number) =>
      api.post<PurchaseOrderDetail>("/purchases/orders/draft", body, { params: { branchId, orderId } }).then((r) => r.data),
    approve: (id: number) => api.post<PurchaseOrderDetail>(`/purchases/orders/${id}/approve`).then((r) => r.data),
    cancel: (id: number) => api.post(`/purchases/orders/${id}/cancel`),
  },

  receipts: {
    list: (params: Record<string, unknown> = {}) =>
      api.get<ApiPagedResponse<GoodsReceiptListItem>>("/purchases/receipts", { params }).then((r) => r.data as unknown as PagedResult<GoodsReceiptListItem>),
    get: (id: number) => api.get<GoodsReceiptDetail>(`/purchases/receipts/${id}`).then((r) => r.data),
    create: (body: { purchaseOrderId: number; receiptDate?: string; notes?: string; lines: { poLineId: number; quantity: number }[] }) =>
      api.post<GoodsReceiptDetail>("/purchases/receipts", body).then((r) => r.data),
    post: (id: number) => api.post<GoodsReceiptDetail>(`/purchases/receipts/${id}/post`).then((r) => r.data),
    createInvoice: (id: number) => api.post<PurchaseInvoiceDetail>(`/purchases/receipts/${id}/invoice`).then((r) => r.data),
  },

  match: (params: { invoiceId?: number; orderId?: number }) =>
    api.get<ThreeWayMatchReport>("/purchases/match", { params }).then((r) => r.data),

};


