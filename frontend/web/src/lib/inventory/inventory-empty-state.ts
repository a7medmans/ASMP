import type { SalesDatePreset } from "@/lib/sales/date-presets";
import type { InventoryStockFilter } from "./stock-filter";
import { inventoryStockFilterLabels } from "./stock-filter";
import { ledgerTransactionLabel } from "./ledger-display";
import type { InventoryTransactionType } from "@/lib/api/inventory";

export type InventoryEmptyContext = {
  tab: "stock" | "products" | "ledger" | "alerts" | "adjustments";
  searchActive?: boolean;
  stockFilter?: InventoryStockFilter;
  brandFilter?: string;
  ledgerProductName?: string | null;
  ledgerType?: InventoryTransactionType | null;
  datePreset?: SalesDatePreset;
};

export type InventoryEmptyContent = {
  title: string;
  description: string;
  action?: { label: string; onClick: () => void };
};

export function getInventoryEmptyState(
  ctx: InventoryEmptyContext,
  handlers: {
    clearSearch: () => void;
    clearStockFilter: () => void;
    clearLedgerFilters: () => void;
    newProduct: () => void;
  },
): InventoryEmptyContent {
  if (ctx.searchActive) {
    return {
      title: "لا نتائج للبحث",
      description: "جرّب كلمات مختلفة أو امسح البحث",
      action: { label: "مسح البحث", onClick: handlers.clearSearch },
    };
  }

  if (ctx.tab === "stock" && ctx.stockFilter && ctx.stockFilter !== "all") {
    return {
      title: ctx.stockFilter === "out" ? "لا أصناف نافدة" : "لا أصناف منخفضة",
      description:
        ctx.stockFilter === "out"
          ? "جميع الأصناف المتتبعة لها رصيد — أو غيّر الفلتر"
          : "لا توجد أصناف فوق صفر وتحت الحد الأدنى",
      action: { label: "إلغاء الفلتر", onClick: handlers.clearStockFilter },
    };
  }

  if (ctx.tab === "ledger") {
    if (ctx.ledgerProductName) {
      return {
        title: "لا حركات لهذا المنتج",
        description: `لم تُسجَّل حركات لـ «${ctx.ledgerProductName}» في الفترة المحددة`,
        action: { label: "إلغاء فلاتر الحركات", onClick: handlers.clearLedgerFilters },
      };
    }
    if (ctx.ledgerType) {
      return {
        title: "لا حركات من هذا النوع",
        description: `لا توجد حركات من نوع «${ledgerTransactionLabel(ctx.ledgerType)}» في الفترة المحددة`,
        action: { label: "إلغاء فلاتر الحركات", onClick: handlers.clearLedgerFilters },
      };
    }
    if (ctx.datePreset && ctx.datePreset !== "month") {
      return {
        title: "لا حركات في هذه الفترة",
        description: "جرّب توسيع الفترة الزمنية أو إلغاء الفلتر",
        action: { label: "إلغاء فلاتر الحركات", onClick: handlers.clearLedgerFilters },
      };
    }
    return {
      title: "لا توجد حركات مخزون",
      description: "ستظهر هنا حركات الشراء والمبيعات والتسويات عند ترحيلها",
    };
  }

  if (ctx.tab === "products") {
    if (ctx.brandFilter) {
      return {
        title: "لا منتجات لهذه العلامة",
        description: `لا توجد منتجات للعلامة «${ctx.brandFilter}»`,
        action: { label: "مسح البحث", onClick: handlers.clearSearch },
      };
    }
    return {
      title: "لا توجد منتجات",
      description: "ابدأ بإضافة أول منتج",
      action: { label: "منتج جديد", onClick: handlers.newProduct },
    };
  }

  if (ctx.tab === "alerts") {
    return {
      title: "لا توجد تنبيهات",
      description: "جميع الأصناف فوق الحد الأدنى — الوضع جيد",
    };
  }

  if (ctx.stockFilter && ctx.stockFilter !== "all") {
    return {
      title: `لا أصناف — ${inventoryStockFilterLabels[ctx.stockFilter]}`,
      description: "غيّر الفلتر أو أضف مخزوناً",
      action: { label: "إلغاء الفلتر", onClick: handlers.clearStockFilter },
    };
  }

  return {
    title: "لا يوجد مخزون",
    description: "أضف منتجات متتبعة للمخزون أو استلم بضاعة",
    action: { label: "منتج جديد", onClick: handlers.newProduct },
  };
}
