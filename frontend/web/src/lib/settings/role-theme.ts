import type { LucideIcon } from "lucide-react";
import {
  Briefcase,
  Eye,
  ShieldCheck,
  Wallet,
  Wrench,
} from "lucide-react";

export type RoleAccent = "violet" | "blue" | "emerald" | "amber" | "slate";

export type RoleTheme = {
  accent: RoleAccent;
  icon: LucideIcon;
  labelAr: string;
};

const themes: Record<string, RoleTheme> = {
  Admin: { accent: "violet", icon: ShieldCheck, labelAr: "مدير النظام" },
  Manager: { accent: "blue", icon: Briefcase, labelAr: "مدير" },
  Cashier: { accent: "emerald", icon: Wallet, labelAr: "أمين صندوق" },
  Technician: { accent: "amber", icon: Wrench, labelAr: "فني" },
  Viewer: { accent: "slate", icon: Eye, labelAr: "مشاهد" },
};

const defaultTheme: RoleTheme = themes.Viewer;

export function getRoleTheme(roleName: string): RoleTheme {
  return themes[roleName] ?? defaultTheme;
}

/** بطاقة الدور */
export const roleCardSurface: Record<RoleAccent, string> = {
  violet:
    "border-violet-500/30 bg-gradient-to-br from-violet-500/10 to-transparent hover:from-violet-500/15",
  blue: "border-blue-500/30 bg-gradient-to-br from-blue-500/10 to-transparent hover:from-blue-500/15",
  emerald:
    "border-emerald-500/30 bg-gradient-to-br from-emerald-500/10 to-transparent hover:from-emerald-500/15",
  amber:
    "border-amber-500/30 bg-gradient-to-br from-amber-500/10 to-transparent hover:from-amber-500/15",
  slate: "border-border bg-card hover:bg-muted/50",
};

export const roleCardSelected: Record<RoleAccent, string> = {
  violet: "ring-2 ring-violet-500/50 border-violet-500/50 shadow-sm",
  blue: "ring-2 ring-blue-500/50 border-blue-500/50 shadow-sm",
  emerald: "ring-2 ring-emerald-500/50 border-emerald-500/50 shadow-sm",
  amber: "ring-2 ring-amber-500/50 border-amber-500/50 shadow-sm",
  slate: "ring-2 ring-foreground/20 border-foreground/30 shadow-sm",
};

export const roleIconWrap: Record<RoleAccent, string> = {
  violet: "bg-violet-500/15 text-violet-700 dark:text-violet-300",
  blue: "bg-blue-500/15 text-blue-700 dark:text-blue-300",
  emerald: "bg-emerald-500/15 text-emerald-700 dark:text-emerald-300",
  amber: "bg-amber-500/15 text-amber-800 dark:text-amber-300",
  slate: "bg-muted text-muted-foreground",
};

export const roleProgressBar: Record<RoleAccent, string> = {
  violet: "bg-violet-500",
  blue: "bg-blue-500",
  emerald: "bg-emerald-500",
  amber: "bg-amber-500",
  slate: "bg-muted-foreground/50",
};

/** رأس عمود المصفوفة */
export const roleMatrixHeader: Record<RoleAccent, string> = {
  violet:
    "bg-violet-500/15 text-violet-950 dark:text-violet-50 border-b-2 border-violet-500/40",
  blue: "bg-blue-500/15 text-blue-950 dark:text-blue-50 border-b-2 border-blue-500/40",
  emerald:
    "bg-emerald-500/15 text-emerald-950 dark:text-emerald-50 border-b-2 border-emerald-500/40",
  amber: "bg-amber-500/15 text-amber-950 dark:text-amber-50 border-b-2 border-amber-500/40",
  slate: "bg-muted text-foreground border-b-2 border-border",
};

export const roleMatrixColumn: Record<RoleAccent, string> = {
  violet: "bg-violet-500/[0.06]",
  blue: "bg-blue-500/[0.06]",
  emerald: "bg-emerald-500/[0.06]",
  amber: "bg-amber-500/[0.06]",
  slate: "bg-muted/20",
};

export const roleMatrixColumnHighlight: Record<RoleAccent, string> = {
  violet: "bg-violet-500/12 ring-1 ring-inset ring-violet-500/25",
  blue: "bg-blue-500/12 ring-1 ring-inset ring-blue-500/25",
  emerald: "bg-emerald-500/12 ring-1 ring-inset ring-emerald-500/25",
  amber: "bg-amber-500/12 ring-1 ring-inset ring-amber-500/25",
  slate: "bg-muted/50 ring-1 ring-inset ring-border",
};

export const roleMatrixCellAllowed: Record<RoleAccent, string> = {
  violet: "bg-violet-500/[0.08]",
  blue: "bg-blue-500/[0.08]",
  emerald: "bg-emerald-500/[0.08]",
  amber: "bg-amber-500/[0.08]",
  slate: "bg-muted/25",
};

export const roleCheckIcon: Record<RoleAccent, string> = {
  violet: "text-violet-700 dark:text-violet-300",
  blue: "text-blue-700 dark:text-blue-300",
  emerald: "text-emerald-700 dark:text-emerald-300",
  amber: "text-amber-800 dark:text-amber-300",
  slate: "text-foreground/80",
};

export const roleCheckBadge: Record<RoleAccent, string> = {
  violet: "bg-violet-500/15 ring-1 ring-violet-500/30",
  blue: "bg-blue-500/15 ring-1 ring-blue-500/30",
  emerald: "bg-emerald-500/15 ring-1 ring-emerald-500/30",
  amber: "bg-amber-500/15 ring-1 ring-amber-500/30",
  slate: "bg-muted ring-1 ring-border",
};

export const roleModuleStripe: Record<string, string> = {
  sales: "border-r-violet-500",
  purchases: "border-r-blue-500",
  inventory: "border-r-emerald-500",
  accounting: "border-r-amber-500",
  workshop: "border-r-orange-500",
  customers: "border-r-cyan-500",
  vehicles: "border-r-sky-500",
  reports: "border-r-indigo-500",
  users: "border-r-rose-500",
  branches: "border-r-teal-500",
  notifications: "border-r-pink-500",
};

export function moduleStripeClass(moduleKey: string): string {
  return roleModuleStripe[moduleKey.toLowerCase()] ?? "border-r-muted-foreground/40";
}
