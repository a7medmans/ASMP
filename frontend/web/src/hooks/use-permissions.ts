"use client";

import { useAuthStore } from "@/store/auth-store";

export function usePermissions() {
  const hasPermission = useAuthStore((s) => s.hasPermission);
  const user = useAuthStore((s) => s.user);

  return {
    permissions: user?.permissions ?? [],
    hasPermission,
    isGlobalAdmin: user?.isGlobalAdmin ?? false,
    canReadCustomers: hasPermission("customers:read"),
    canWriteCustomers: hasPermission("customers:write"),
    canReadVehicles: hasPermission("vehicles:read"),
    canWriteVehicles: hasPermission("vehicles:write"),
    canReadInventory: hasPermission("inventory:read"),
    canWriteInventory: hasPermission("inventory:write"),
    canReadSales: hasPermission("sales:read"),
    canWriteSales: hasPermission("sales:write"),
    canReadPurchases: hasPermission("purchases:read"),
    canWritePurchases: hasPermission("purchases:write"),
    canReadReports: hasPermission("reports:read"),
    canReadWorkshop: hasPermission("workshop:read"),
    canWriteWorkshop: hasPermission("workshop:write"),
    canReadNotifications: hasPermission("notifications:read"),
    canManageNotifications: hasPermission("notifications:manage"),
    canReadAccounting: hasPermission("accounting:read"),
    canWriteAccounting: hasPermission("accounting:write"),
    canReadUsers: hasPermission("users:read"),
    canWriteUsers: hasPermission("users:write"),
    canManageUsers: hasPermission("users:manage"),
    canReadBranches: hasPermission("branches:read"),
    canWriteBranches: hasPermission("branches:write"),
  };
}
