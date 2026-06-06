import type { UserRole } from "@/lib/api/users";

export const userRoleLabels: Record<UserRole, string> = {
  1: "مدير النظام",
  2: "مدير",
  3: "أمين صندوق",
  4: "فني",
  5: "مشاهد",
};

export const userRoleOptions: { value: UserRole; label: string }[] = [
  { value: 1, label: userRoleLabels[1] },
  { value: 2, label: userRoleLabels[2] },
  { value: 3, label: userRoleLabels[3] },
  { value: 4, label: userRoleLabels[4] },
  { value: 5, label: userRoleLabels[5] },
];

export function roleNameToUserRole(roleName: string): UserRole {
  switch (roleName) {
    case "Admin":
      return 1;
    case "Manager":
      return 2;
    case "Cashier":
      return 3;
    case "Technician":
      return 4;
    default:
      return 5;
  }
}

export function userRoleToRoleName(role: UserRole): string {
  switch (role) {
    case 1:
      return "Admin";
    case 2:
      return "Manager";
    case 3:
      return "Cashier";
    case 4:
      return "Technician";
    default:
      return "Viewer";
  }
}

export type SettingsTab = "users" | "branches" | "roles";

export const settingsTabLabels: Record<SettingsTab, string> = {
  users: "المستخدمون",
  branches: "الفروع",
  roles: "الأدوار والصلاحيات",
};
