import { api, type ApiPagedResponse } from "./client";

export type ProductType = 1 | 2 | 3;
export type InventoryTransactionType = 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9;
export type AdjustmentReason = 1 | 2 | 3 | 4;
export type AdjustmentStatus = 1 | 2;

export type Category = { id: number; code: string; name: string; nameAr?: string | null; parentId?: number | null; isActive: boolean; sortOrder: number };

export type ProductBrand = { id: number; code: string; name: string; nameAr?: string | null; isActive: boolean; sortOrder: number };

export type ProductListItem = {
  id: number;
  publicId: string;
  sku: string;
  barcode?: string | null;
  name: string;
  nameAr?: string | null;
  categoryId?: number | null;
  categoryName?: string | null;
  brand?: string | null;
  productType: ProductType;
  sellPrice: number;
  minStockLevel: number;
  isActive: boolean;
  isStockTracked: boolean;
  quantityOnHand?: number | null;
  isBelowMin: boolean;
};

export type ProductDetail = {
  id: number;
  publicId: string;
  sku: string;
  barcode?: string | null;
  name: string;
  nameAr?: string | null;
  categoryId?: number | null;
  categoryName?: string | null;
  productType: ProductType;
  unitOfMeasure: string;
  costPrice: number;
  sellPrice: number;
  taxRate: number;
  minStockLevel: number;
  maxStockLevel?: number | null;
  isActive: boolean;
  isStockTracked: boolean;
  brand?: string | null;
  notes?: string | null;
  barcodes: { id: number; barcode: string; barcodeType: number; isPrimary: boolean }[];
  createdAt: string;
  updatedAt?: string | null;
};

export type StockListItem = {
  productId: number;
  sku: string;
  name: string;
  barcode?: string | null;
  brand?: string | null;
  categoryName?: string | null;
  productType: ProductType;
  quantityOnHand: number;
  availableQuantity: number;
  weightedAvgCost: number;
  minStockLevel: number;
  isBelowMin: boolean;
  stockValue: number;
};

export type LedgerListItem = {
  id: number;
  productId: number;
  productName: string;
  sku: string;
  transactionType: InventoryTransactionType;
  referenceType: string;
  referenceId: number;
  quantityDelta: number;
  unitCost: number;
  quantityAfter: number;
  wacAfter: number;
  occurredAt: string;
  notes?: string | null;
};

export type LowStockAlert = {
  productId: number;
  sku: string;
  name: string;
  quantityOnHand: number;
  minStockLevel: number;
  shortage: number;
};

export type AdjustmentLine = {
  id: number;
  productId: number;
  productName: string;
  systemQuantity: number;
  countedQuantity: number;
  quantityDelta: number;
};

export type AdjustmentListItem = {
  id: number;
  publicId: string;
  adjustmentNumber: string;
  reason: AdjustmentReason;
  status: AdjustmentStatus;
  notes?: string | null;
  createdAt: string;
  postedAt?: string | null;
  lineCount: number;
  totalDelta: number;
};

export type AdjustmentDetail = {
  id: number;
  publicId: string;
  adjustmentNumber: string;
  reason: AdjustmentReason;
  status: AdjustmentStatus;
  notes?: string | null;
  createdAt: string;
  postedAt?: string | null;
  lines: AdjustmentLine[];
};

export type InventoryOverview = {
  totalSkus: number;
  totalQuantity: number;
  totalValue: number;
  lowStockCount: number;
  outOfStockCount: number;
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

export const productTypeLabels: Record<ProductType, string> = {
  1: "قطعة غيار",
  2: "مستهلكات",
  3: "خدمة",
};

export const transactionTypeLabels: Record<InventoryTransactionType, string> = {
  1: "استلام شراء",
  2: "صرف مبيعات",
  3: "استهلاك مركز الخدمة",
  4: "تسوية +",
  5: "تسوية -",
  6: "تحويل صادر",
  7: "تحويل وارد",
  8: "مرتجع مورد",
  9: "مرتجع عميل",
};

export const adjustmentReasonLabels: Record<AdjustmentReason, string> = {
  1: "جرد فعلي",
  2: "تلف",
  3: "انتهاء صلاحية",
  4: "أخرى",
};

export const productsApi = {
  categories: () => api.get<Category[]>("/products/categories").then((r) => r.data),
  brands: (q?: string) => api.get<ProductBrand[]>("/products/brands", { params: q ? { q } : {} }).then((r) => r.data),
  createBrand: (req: { name: string; nameAr?: string | null }) =>
    api.post<ProductBrand>("/products/brands", req).then((r) => r.data),
  list: (params: Record<string, unknown> = {}) =>
    api.get<ApiPagedResponse<ProductListItem>>("/products", { params }).then((r) => r.data as unknown as PagedResult<ProductListItem>),
  lookup: (q: string) => api.get<ProductListItem[]>("/products/lookup", { params: { q } }).then((r) => r.data),
  byBarcode: (barcode: string) => api.get<ProductDetail>("/products/by-barcode", { params: { barcode } }).then((r) => r.data),
  get: (id: number) => api.get<ProductDetail>(`/products/${id}`).then((r) => r.data),
  stats: (branchId?: number) => api.get<{ totalProducts: number; activeProducts: number; lowStockCount: number; totalBalance: number }>("/products/stats", { params: { branchId } }).then((r) => r.data),
  create: (req: Record<string, unknown>) => api.post<ProductDetail>("/products", req).then((r) => r.data),
  update: (id: number, req: Record<string, unknown>) => api.put<ProductDetail>(`/products/${id}`, req).then((r) => r.data),
  delete: (id: number) => api.delete(`/products/${id}`),
  createCategory: (req: Record<string, unknown>) => api.post<Category>("/products/categories", req).then((r) => r.data),
};

const API_BASE = process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5050";

function buildExportQuery(params: Record<string, unknown>): string {
  const q = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== null && value !== "") {
      q.set(key, String(value));
    }
  }
  return q.toString();
}

export const inventoryApi = {
  stock: (params: Record<string, unknown> = {}) =>
    api.get<ApiPagedResponse<StockListItem>>("/inventory/stock", { params }).then((r) => r.data as unknown as PagedResult<StockListItem>),
  ledger: (params: Record<string, unknown> = {}) =>
    api.get<ApiPagedResponse<LedgerListItem>>("/inventory/ledger", { params }).then((r) => r.data as unknown as PagedResult<LedgerListItem>),
  lowStock: (branchId?: number) =>
    api.get<LowStockAlert[]>("/inventory/alerts/low-stock", { params: { branchId } }).then((r) => r.data),
  overview: (branchId?: number) =>
    api.get<InventoryOverview>("/inventory/overview", { params: { branchId } }).then((r) => r.data),
  purchase: (req: { productId: number; quantity: number; unitCost: number; notes?: string }, branchId?: number) =>
    api.post("/inventory/movements/purchase", req, { params: { branchId } }),
  sale: (req: { productId: number; quantity: number; notes?: string }, branchId?: number) =>
    api.post("/inventory/movements/sale", req, { params: { branchId } }),
  createAdjustment: (req: { reason: AdjustmentReason; notes?: string; lines: { productId: number; countedQuantity: number }[] }, branchId?: number) =>
    api.post<AdjustmentDetail>("/inventory/adjustments", req, { params: { branchId } }).then((r) => r.data),
  listAdjustments: (params: Record<string, unknown> = {}) =>
    api.get<ApiPagedResponse<AdjustmentListItem>>("/inventory/adjustments", { params }).then((r) => r.data as unknown as PagedResult<AdjustmentListItem>),
  getAdjustment: (id: number) =>
    api.get<AdjustmentDetail>(`/inventory/adjustments/${id}`).then((r) => r.data),
  postAdjustment: (id: number) => api.post<AdjustmentDetail>(`/inventory/adjustments/${id}/post`).then((r) => r.data),
  cancelAdjustment: (id: number) => api.post<void>(`/inventory/adjustments/${id}/cancel`),
  exportStockUrl: (params: Record<string, unknown> = {}) =>
    `${API_BASE}/api/v1/inventory/stock/export?${buildExportQuery(params)}`,
  exportLedgerUrl: (params: Record<string, unknown> = {}) =>
    `${API_BASE}/api/v1/inventory/ledger/export?${buildExportQuery(params)}`,
};
