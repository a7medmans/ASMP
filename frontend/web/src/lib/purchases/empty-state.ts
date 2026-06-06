import type { SalesDatePreset } from "@/lib/sales/date-presets";
import type { PurchaseCollectionFilter } from "./collection-filter";
import { purchaseAgingBucketLabel } from "./purchase-aging-bucket";

export type PurchasesEmptyStateContext = {
  datePreset: SalesDatePreset;
  collectionFilter: PurchaseCollectionFilter;
  searchActive: boolean;
  statusFilter: string;
  supplierFilter: string;
  agingBucket?: string | null;
  payablesOnly?: boolean;
};

export type PurchasesEmptyStateContent = {
  title: string;
  description: string;
  action?: { label: string; onClick: () => void };
};

export function getPurchasesEmptyState(
  ctx: PurchasesEmptyStateContext,
  handlers: {
    newInvoice: () => void;
    showToday: () => void;
    clearSearch: () => void;
    clearCollection: () => void;
    clearDraftFilter: () => void;
  },
): PurchasesEmptyStateContent {
  if (ctx.searchActive) {
    return {
      title: "لا نتائج للبحث",
      description: "جرّب كلمات مختلفة أو امسح البحث",
      action: { label: "مسح البحث", onClick: handlers.clearSearch },
    };
  }
  if (ctx.statusFilter === "1") {
    return {
      title: "لا توجد مسودات",
      description: "جميع فواتير الشراء مُرحّلة أو أنشئ مسودة جديدة",
      action: { label: "فاتورة جديدة", onClick: handlers.newInvoice },
    };
  }
  if (ctx.agingBucket) {
    return {
      title: "لا فواتير في هذه الفترة",
      description: `لا توجد فواتير في فئة «${purchaseAgingBucketLabel(ctx.agingBucket)}»`,
      action: { label: "إلغاء الفلتر", onClick: handlers.clearCollection },
    };
  }
  if (ctx.collectionFilter === "follow-up" || ctx.payablesOnly) {
    return {
      title: "لا فواتير مستحقّة",
      description: "جميع مستحقات الموردين مسددة — أو غيّر الفلتر",
      action: { label: "عرض فواتير اليوم", onClick: handlers.showToday },
    };
  }
  if (ctx.collectionFilter === "overdue") {
    return {
      title: "لا فواتير متأخرة",
      description: "لا توجد فواتير تجاوزت تاريخ الاستحقاق",
      action: { label: "إلغاء الفلتر", onClick: handlers.clearCollection },
    };
  }
  if (ctx.collectionFilter === "due-today" || ctx.collectionFilter === "due-soon") {
    return {
      title: ctx.collectionFilter === "due-today" ? "لا فواتير مستحقة اليوم" : "لا فواتير مستحقة قريباً",
      description: "لا توجد فواتير في هذه الفئة",
      action: { label: "إلغاء الفلتر", onClick: handlers.clearCollection },
    };
  }
  if (ctx.datePreset === "today") {
    return {
      title: "لا فواتير شراء اليوم",
      description: "لم تُسجّل أي فاتورة شراء اليوم بعد",
      action: { label: "فاتورة جديدة", onClick: handlers.newInvoice },
    };
  }
  return {
    title: "لا توجد فواتير شراء",
    description: "جرّب تغيير الفترة أو أنشئ فاتورة جديدة",
    action: { label: "فاتورة جديدة", onClick: handlers.newInvoice },
  };
}
