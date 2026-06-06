import { api, ApiError, unwrapApiData } from "./client";
import type { Category } from "./inventory";
import { normalizeDashboardKpis } from "./reports-normalize";

const API_BASE = process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5050";

export type DashboardKpis = {
  branchId?: number | null;
  branchName?: string | null;
  periodFrom: string;
  periodTo: string;
  todaySales: number;
  periodSales: number;
  periodInvoiceCount: number;
  periodPurchases: number;
  inventoryValue: number;
  lowStockCount: number;
  customerCount: number;
  periodReturns: number;
  periodGrossProfitEstimate: number;
  accountsReceivable: number;
  accountsPayable: number;
};

export type SalesTrendPoint = {
  date: string;
  netSales: number;
  returns: number;
  invoiceCount: number;
  posCount: number;
};

export type SalesAnalytics = {
  from: string;
  to: string;
  branchId: number;
  trend: SalesTrendPoint[];
  topProducts: { productId?: number | null; name: string; quantity: number; revenue: number }[];
  paymentMethods: { methodId: number; methodName: string; amount: number; count: number }[];
  paymentGroups?: { kind: number; name: string; nameAr: string; amount: number; count: number }[] | null;
  salesByCategory?: CategorySalesBreakdown[] | null;
  appliedCategoryId?: number | null;
  appliedUncategorizedOnly?: boolean;
  totalNet: number;
  totalReturns: number;
  totalInvoices: number;
};

export type InventoryMovementSummary = {
  transactionTypeId: number;
  transactionTypeLabel: string;
  count: number;
  quantityDelta: number;
};

export type InventoryMovementTrendPoint = {
  date: string;
  netQuantity: number;
  inbound: number;
  outbound: number;
  movementCount: number;
};

export type InventoryStockRow = {
  productId: number;
  sku: string;
  productName: string;
  categoryName?: string | null;
  unitOfMeasure: string;
  quantityOnHand: number;
  weightedAvgCost: number;
  stockValue: number;
  minStockLevel: number;
  shortageQuantity: number;
  statusLabel: string;
};

export type CategoryInventoryValuation = {
  categoryId?: number | null;
  categoryCode: string;
  categoryName: string;
  totalQuantity: number;
  totalValue: number;
  productCount: number;
};

export type InventoryAnalytics = {
  movementPeriodFrom: string;
  movementPeriodTo: string;
  branchId: number;
  productCount: number;
  totalQuantity: number;
  totalValue: number;
  lowStockCount: number;
  outOfStockCount: number;
  periodMovementCount: number;
  periodNetQuantity: number;
  periodInboundQuantity: number;
  periodOutboundQuantity: number;
  movements: InventoryMovementSummary[];
  movementTrend: InventoryMovementTrendPoint[];
  stockRows: InventoryStockRow[];
  lowStockRows: InventoryStockRow[];
  valuationByCategory: CategoryInventoryValuation[];
  topByValue: { productId: number; sku: string; name: string; quantity: number; value: number }[];
  appliedCategoryId?: number | null;
  appliedUncategorizedOnly?: boolean;
};

export type FinancialAnalytics = {
  from: string;
  to: string;
  branchId: number;
  salesRevenue: number;
  salesReturns: number;
  purchaseSpend: number;
  operatingExpenses: number;
  grossProfit: number;
  netProfit: number;
  costOfGoodsSold: number;
  cashRevenue: number;
  networkRevenue: number;
  transferRevenue: number;
  creditRevenue: number;
  bnplRevenue: number;
  accountsReceivable: number;
  accountsPayable: number;
  paymentGroups?: { kind: number; name: string; nameAr: string; amount: number; count: number }[] | null;
  trend: { date: string; revenue: number; purchases: number; expenses: number }[];
};

export type TechnicianRow = {
  userId: number;
  name: string;
  invoiceCount: number;
  salesTotal: number;
  averageTicket: number;
  rank: number;
};

export type BranchComparison = {
  branchId: number;
  branchName: string;
  sales: number;
  purchases: number;
  inventoryValue: number;
  invoiceCount: number;
};

export type CategorySalesBreakdown = {
  categoryId?: number | null;
  categoryCode: string;
  categoryName: string;
  revenue: number;
  quantity: number;
  lineCount: number;
};

export type ProductCategoryCoverage = {
  totalActiveProducts: number;
  uncategorizedProducts: number;
  categorizedProducts: number;
};

export type ReportGroupBy = "day" | "month";

export type PurchaseTrendPoint = {
  date: string;
  netPurchases: number;
  returns: number;
  invoiceCount: number;
};

export type CategoryPurchaseBreakdown = {
  categoryId?: number | null;
  categoryCode: string;
  categoryName: string;
  spend: number;
  quantity: number;
  lineCount: number;
};

export type PurchaseAnalytics = {
  from: string;
  to: string;
  branchId: number;
  trend: PurchaseTrendPoint[];
  topProducts: { productId?: number | null; name: string; quantity: number; spend: number }[];
  topSuppliers: { supplierId: number; name: string; spend: number; invoiceCount: number }[];
  paymentMethods: { methodId: number; methodName: string; amount: number; count: number }[];
  purchasesByCategory?: CategoryPurchaseBreakdown[] | null;
  appliedSupplierId?: number | null;
  appliedCategoryId?: number | null;
  appliedUncategorizedOnly?: boolean;
  totalNet: number;
  totalReturns: number;
  totalInvoices: number;
};

export type ReportFilters = {
  branchId?: number;
  from?: string;
  to?: string;
  categoryId?: number;
  onlyUncategorized?: boolean;
  supplierId?: number;
  groupBy?: ReportGroupBy;
  productId?: number;
};

export type ProductSalesSummary = {
  quantity: number;
  grossRevenue: number;
  discount: number;
  tax: number;
  netRevenue: number;
  costOfGoodsSold: number;
  grossProfit: number;
  returnsAmount: number;
  returnsQuantity: number;
  lineCount: number;
  invoiceCount: number;
};

export type ProductTrendPoint = {
  date: string;
  revenue: number;
  quantity: number;
  returns: number;
  invoiceCount: number;
  posCount: number;
};

export type ProductChannelBreakdown = {
  posRevenue: number;
  posQuantity: number;
  posLineCount: number;
  serviceOrderRevenue: number;
  serviceOrderQuantity: number;
  serviceOrderLineCount: number;
  standardRevenue: number;
  standardQuantity: number;
  standardLineCount: number;
};

export type ProductPurchaseSummary = {
  quantity: number;
  grossSpend: number;
  tax: number;
  netSpend: number;
  returnsAmount: number;
  returnsQuantity: number;
  lineCount: number;
  invoiceCount: number;
};

export type ProductStockSnapshot = {
  quantityOnHand: number;
  weightedAvgCost: number;
  stockValue: number;
  minStockLevel: number;
  shortageQuantity: number;
  statusLabel: string;
};

export type ProductMovementSummary = {
  transactionTypeId: number;
  transactionTypeLabel: string;
  count: number;
  quantityDelta: number;
};

export type ProductMovementDetail = {
  ledgerEntryId?: number;
  date: string;
  time: string;
  transactionTypeId: number;
  transactionTypeLabel: string;
  referenceLabel: string;
  inbound: number;
  outbound: number;
  quantityAfter: number;
  unitCost: number;
  totalCost: number;
  notes?: string | null;
};

export type ProductSalesLineDetail = {
  invoiceDate: string;
  invoiceNumber: string;
  customerName?: string | null;
  channelLabel: string;
  lineNumber: number;
  quantity: number;
  unitPrice: number;
  discountAmount: number;
  lineTotal: number;
};

export type ProductPurchaseLineDetail = {
  invoiceDate: string;
  invoiceNumber: string;
  supplierName: string;
  lineNumber: number;
  quantity: number;
  unitCost: number;
  taxAmount: number;
  lineTotal: number;
};

export type ProductTopCustomer = {
  customerId?: number | null;
  customerName: string;
  revenue: number;
  quantity: number;
  invoiceCount: number;
};

export type ProductTopSupplier = {
  supplierId: number;
  supplierName: string;
  spend: number;
  quantity: number;
  invoiceCount: number;
};

/** تقرير منتج — مبيعات ومشتريات ومخزون */
export type ProductReport = {
  productId: number;
  sku: string;
  name: string;
  nameAr?: string | null;
  categoryId?: number | null;
  categoryName?: string | null;
  unitOfMeasure: string;
  barcode?: string | null;
  minStockLevel: number;
  isActive: boolean;
  isStockTracked: boolean;
  branchName?: string | null;
  from: string;
  to: string;
  branchId: number;
  summary: ProductSalesSummary;
  purchaseSummary: ProductPurchaseSummary;
  stock: ProductStockSnapshot;
  trend: ProductTrendPoint[];
  purchaseTrend: PurchaseTrendPoint[];
  paymentGroups: { kind: number; name: string; nameAr: string; amount: number; count: number }[];
  channels: ProductChannelBreakdown;
  movementSummary: ProductMovementSummary[];
  movementDetails: ProductMovementDetail[];
  salesLines: ProductSalesLineDetail[];
  purchaseLines: ProductPurchaseLineDetail[];
  topCustomers: ProductTopCustomer[];
  topSuppliers: ProductTopSupplier[];
};

/** @deprecated استخدم ProductReport */
export type ProductSalesReport = ProductReport;

async function fetchProductReport(productId: number, params?: ReportFilters): Promise<ProductReport> {
  const query = { productId, ...params };
  try {
    return await unwrapApiData(api.get<ProductReport>("/reports/product-report", { params: query }));
  } catch (err) {
    if (err instanceof ApiError && err.status === 404) {
      return unwrapApiData(
        api.get<ProductReport>(`/reports/products/${productId}`, { params }),
      );
    }
    throw err;
  }
}

export const reportsApi = {
  dashboard: async (params?: ReportFilters) => {
    const raw = await unwrapApiData(
      api.get<Record<string, unknown>>("/reports/dashboard", { params }),
    );
    return normalizeDashboardKpis(raw);
  },

  sales: (params?: ReportFilters) =>
    unwrapApiData(api.get<SalesAnalytics>("/reports/sales", { params })),

  purchases: (params?: ReportFilters) =>
    unwrapApiData(api.get<PurchaseAnalytics>("/reports/purchases", { params })),

  productCategories: () =>
    unwrapApiData(api.get<Category[]>("/reports/product-categories")),

  productCategoryCoverage: () =>
    unwrapApiData(api.get<ProductCategoryCoverage>("/reports/product-category-coverage")),

  inventory: (params?: ReportFilters) =>
    unwrapApiData(api.get<InventoryAnalytics>("/reports/inventory", { params })),

  financial: (params?: ReportFilters) =>
    unwrapApiData(api.get<FinancialAnalytics>("/reports/financial", { params })),

  technicians: (params?: ReportFilters) =>
    unwrapApiData(
      api.get<{ from: string; to: string; technicians: TechnicianRow[] }>(
        "/reports/technicians",
        { params },
      ),
    ),

  branches: (params?: Pick<ReportFilters, "from" | "to">) =>
    unwrapApiData(
      api.get<{ from: string; to: string; branches: BranchComparison[] }>("/reports/branches", {
        params,
      }),
    ),

  product: fetchProductReport,

  exportSalesUrl: (params: ReportFilters & { format?: "csv" | "pdf" | "xlsx" }) => {
    const q = new URLSearchParams();
    if (params.from) q.set("from", params.from);
    if (params.to) q.set("to", params.to);
    if (params.branchId) q.set("branchId", String(params.branchId));
    if (params.categoryId) q.set("categoryId", String(params.categoryId));
    if (params.onlyUncategorized) q.set("onlyUncategorized", "true");
    if (params.groupBy) q.set("groupBy", params.groupBy);
    if (params.format) q.set("format", params.format);
    return `${API_BASE}/api/v1/reports/export/sales?${q}`;
  },

  exportInventoryUrl: (params: ReportFilters & { format?: "csv" | "pdf" | "xlsx" }) => {
    const q = new URLSearchParams();
    if (params.from) q.set("from", params.from);
    if (params.to) q.set("to", params.to);
    if (params.branchId) q.set("branchId", String(params.branchId));
    if (params.categoryId) q.set("categoryId", String(params.categoryId));
    if (params.onlyUncategorized) q.set("onlyUncategorized", "true");
    if (params.groupBy) q.set("groupBy", params.groupBy);
    if (params.format) q.set("format", params.format);
    return `${API_BASE}/api/v1/reports/export/inventory?${q}`;
  },

  exportPurchasesUrl: (params: ReportFilters & { format?: "csv" | "pdf" | "xlsx" }) => {
    const q = new URLSearchParams();
    if (params.from) q.set("from", params.from);
    if (params.to) q.set("to", params.to);
    if (params.branchId) q.set("branchId", String(params.branchId));
    if (params.supplierId) q.set("supplierId", String(params.supplierId));
    if (params.categoryId) q.set("categoryId", String(params.categoryId));
    if (params.onlyUncategorized) q.set("onlyUncategorized", "true");
    if (params.groupBy) q.set("groupBy", params.groupBy);
    if (params.format) q.set("format", params.format);
    return `${API_BASE}/api/v1/reports/export/purchases?${q}`;
  },

  exportFinancialUrl: (params: ReportFilters & { format?: "pdf" | "xlsx" }) => {
    const q = new URLSearchParams();
    if (params.from) q.set("from", params.from);
    if (params.to) q.set("to", params.to);
    if (params.branchId) q.set("branchId", String(params.branchId));
    if (params.groupBy) q.set("groupBy", params.groupBy);
    if (params.format) q.set("format", params.format);
    return `${API_BASE}/api/v1/reports/export/financial?${q}`;
  },

  exportProductUrl: (
    productId: number,
    params?: ReportFilters & { format?: "pdf" | "xlsx" },
  ) => {
    const q = new URLSearchParams();
    q.set("productId", String(productId));
    if (params?.from) q.set("from", params.from);
    if (params?.to) q.set("to", params.to);
    if (params?.branchId) q.set("branchId", String(params.branchId));
    if (params?.groupBy) q.set("groupBy", params.groupBy);
    if (params?.format) q.set("format", params.format);
    return `${API_BASE}/api/v1/reports/export/product-report?${q}`;
  },
};
