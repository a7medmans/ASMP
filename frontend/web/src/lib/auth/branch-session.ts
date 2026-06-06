import type { AuthUser, BranchSummary } from "@/store/auth-store";

/** Value for «كل الفروع» in selects (global admin). */
export const ALL_BRANCHES_VALUE = "all";

export function resolveSessionBranchLabel(user: AuthUser | null): string {
  if (!user) return "—";
  if (user.isGlobalAdmin && (user.branchId == null || user.branchId === undefined)) {
    return "كل الفروع";
  }
  const match = user.branches.find((b) => b.id === user.branchId);
  return match?.name ?? "الفرع الافتراضي";
}

export function shouldShowBranchSwitcher(user: AuthUser | null): boolean {
  if (!user) return false;
  if (user.isGlobalAdmin) return (user.branches?.length ?? 0) > 0;
  return (user.branches?.length ?? 0) > 1;
}

export function branchSelectOptions(
  branches: BranchSummary[],
  isGlobalAdmin: boolean,
): { value: string; label: string }[] {
  const items: { value: string; label: string }[] = [];
  if (isGlobalAdmin) {
    items.push({ value: ALL_BRANCHES_VALUE, label: "كل الفروع" });
  }
  for (const b of branches) {
    items.push({
      value: String(b.id),
      label: b.name + (b.isDefault ? " (افتراضي)" : ""),
    });
  }
  return items;
}

export function parseBranchSelectValue(value: string): number | null {
  if (!value || value === ALL_BRANCHES_VALUE) return null;
  const id = Number(value);
  return Number.isFinite(id) ? id : null;
}

export function currentBranchSelectValue(user: AuthUser | null): string {
  if (!user) return ALL_BRANCHES_VALUE;
  if (user.branchId == null || user.branchId === undefined) {
    return user.isGlobalAdmin ? ALL_BRANCHES_VALUE : "";
  }
  return String(user.branchId);
}
