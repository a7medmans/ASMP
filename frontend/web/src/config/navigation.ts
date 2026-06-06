import {
  LayoutDashboard,
  Users,
  Car,
  Package,
  ShoppingCart,
  Receipt,
  Truck,
  Calculator,
  BarChart3,
  Wrench,
  Bell,
  Settings,
  type LucideIcon,
} from "lucide-react";

export type NavItem = {
  href: string;
  label: string;
  icon: LucideIcon;
  disabled?: boolean;
  permission?: string;
};

export type NavGroup = {
  group: string;
  items: NavItem[];
};

export const navigation: NavGroup[] = [
  {
    group: "الرئيسية",
    items: [{ href: "/dashboard", label: "لوحة التحكم", icon: LayoutDashboard }],
  },
  {
    group: "إدارة العملاء",
    items: [
      { href: "/customers", label: "العملاء", icon: Users, permission: "customers:read" },
      { href: "/vehicles", label: "المركبات", icon: Car, permission: "vehicles:read" },
    ],
  },
  {
    group: "العمليات",
    items: [
      { href: "/pos", label: "نقطة البيع", icon: ShoppingCart, permission: "sales:read" },
      { href: "/sales", label: "المبيعات", icon: Receipt, permission: "sales:read" },
      { href: "/purchases", label: "المشتريات", icon: Truck, permission: "purchases:read" },
      { href: "/workshop", label: "مركز الخدمة", icon: Wrench, permission: "workshop:read" },
    ],
  },
  {
    group: "المخزون والمحاسبة",
    items: [
      { href: "/inventory", label: "المخزون", icon: Package, permission: "inventory:read" },
      { href: "/accounting", label: "المحاسبة", icon: Calculator, permission: "accounting:read" },
      { href: "/reports", label: "التقارير", icon: BarChart3, permission: "reports:read" },
    ],
  },
  {
    group: "النظام",
    items: [
      { href: "/settings", label: "الإعدادات", icon: Settings, permission: "users:read" },
      { href: "/notifications", label: "الإشعارات", icon: Bell, permission: "notifications:read" },
    ],
  },
];

export function filterNavigation(
  groups: NavGroup[],
  hasPermission: (p: string) => boolean,
): NavGroup[] {
  return groups
    .map((g) => ({
      ...g,
      items: g.items.filter((item) => !item.permission || hasPermission(item.permission)),
    }))
    .filter((g) => g.items.length > 0);
}
