import type { SalesDatePreset } from "./date-presets";
import type { SalesCollectionFilter } from "./collection-filter";

export type SalesEmptyStateContext = {
  datePreset: SalesDatePreset;
  collectionFilter: SalesCollectionFilter;
  searchActive: boolean;
  typeFilter: string;
  customerId?: number;
  vehicleId?: number;
};

export type SalesEmptyStateContent = {
  title: string;
  description: string;
  action?: { label: string; onClick: () => void };
};

export function getSalesEmptyState(
  ctx: SalesEmptyStateContext,
  handlers: {
    openPos: () => void;
    openWorkshop: () => void;
    showToday: () => void;
    clearSearch: () => void;
    clearCollection: () => void;
    clearEntityFilter: () => void;
  },
): SalesEmptyStateContent {
  if (ctx.customerId) {
    return {
      title: "لا فواتير لهذا العميل",
      description: "لم تُسجّل فواتير مبيعات مرتبطة بهذا العميل",
      action: { label: "إزالة فلتر العميل", onClick: handlers.clearEntityFilter },
    };
  }
  if (ctx.vehicleId) {
    return {
      title: "لا فواتير لهذه المركبة",
      description: "لم تُسجّل فواتير مبيعات مرتبطة بهذه المركبة",
      action: { label: "إزالة فلتر المركبة", onClick: handlers.clearEntityFilter },
    };
  }
  if (ctx.searchActive) {
    return {
      title: "لا نتائج للبحث",
      description: "جرّب كلمات مختلفة أو امسح البحث",
      action: { label: "مسح البحث", onClick: handlers.clearSearch },
    };
  }
  if (ctx.collectionFilter === "follow-up") {
    return {
      title: "لا فواتير مستحقّة",
      description: "جميع الفواتير المفتوحة مسددة — أو غيّر الفلتر",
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
  if (ctx.collectionFilter === "due-today") {
    return {
      title: "لا فواتير مستحقة اليوم",
      description: "لا توجد فواتير مستحقّة الدفع اليوم",
      action: { label: "إلغاء الفلتر", onClick: handlers.clearCollection },
    };
  }
  if (ctx.typeFilter === "2") {
    return {
      title: "لا فواتير نقطة بيع",
      description: "لا توجد فواتير POS في الفترة المحددة",
      action: { label: "فتح نقطة البيع", onClick: handlers.openPos },
    };
  }
  if (ctx.typeFilter === "3") {
    return {
      title: "لا فواتير خدمة",
      description: "لا توجد فواتير أمر خدمة في الفترة المحددة",
      action: { label: "فتح مركز الخدمة", onClick: handlers.openWorkshop },
    };
  }
  if (ctx.datePreset === "today") {
    return {
      title: "لا فواتير اليوم",
      description: "لم تُسجّل أي فاتورة اليوم بعد",
      action: { label: "فتح نقطة البيع", onClick: handlers.openPos },
    };
  }
  return {
    title: "لا توجد فواتير",
    description: "جرّب تغيير الفترة أو أنشئ بيعاً من نقطة البيع",
    action: { label: "فتح نقطة البيع", onClick: handlers.openPos },
  };
}
