"use client";

import type { RoleItem } from "@/lib/api/roles";
import {
  getRoleTheme,
  roleCardSelected,
  roleCardSurface,
  roleIconWrap,
  roleProgressBar,
} from "@/lib/settings/role-theme";
import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

type RoleSummaryCardProps = {
  role: RoleItem;
  totalPermissions: number;
  selected: boolean;
  isCurrentUserRole?: boolean;
  onSelect: () => void;
};

export function RoleSummaryCard({
  role,
  totalPermissions,
  selected,
  isCurrentUserRole,
  onSelect,
}: RoleSummaryCardProps) {
  const theme = getRoleTheme(role.name);
  const { accent, icon: Icon } = theme;
  const pct =
    totalPermissions > 0
      ? Math.round((role.permissionCount / totalPermissions) * 100)
      : 0;

  return (
    <button
      type="button"
      onClick={onSelect}
      aria-pressed={selected}
      aria-label={`${role.nameAr ?? role.name} — ${role.permissionCount} صلاحية`}
      className={cn(
        "rounded-lg border p-4 space-y-3 text-right w-full transition-all",
        roleCardSurface[accent],
        selected && roleCardSelected[accent],
      )}
    >
      <div className="flex items-start gap-2">
        <span
          className={cn(
            "flex size-9 shrink-0 items-center justify-center rounded-lg",
            roleIconWrap[accent],
          )}
        >
          <Icon className="size-4" aria-hidden />
        </span>
        <div className="min-w-0 flex-1">
          <div className="flex flex-wrap items-center gap-1.5">
            <p className="font-medium leading-snug">{role.nameAr ?? theme.labelAr}</p>
            {isCurrentUserRole && (
              <Badge variant="outline" className="text-[10px] px-1.5 py-0">
                دورك
              </Badge>
            )}
          </div>
          <p className="text-xs text-muted-foreground font-mono mt-0.5" dir="ltr">
            {role.name}
          </p>
        </div>
      </div>

      {role.description && (
        <p className="text-xs text-muted-foreground leading-relaxed text-start">
          {role.description}
        </p>
      )}

      <div className="space-y-1.5">
        <div className="flex justify-between text-xs text-muted-foreground">
          <span>
            {role.permissionCount} / {totalPermissions} صلاحية
          </span>
          <span>{pct}%</span>
        </div>
        <div
          className="h-1.5 rounded-full bg-muted overflow-hidden"
          role="progressbar"
          aria-valuenow={role.permissionCount}
          aria-valuemin={0}
          aria-valuemax={totalPermissions}
        >
          <div
            className={cn("h-full rounded-full transition-all", roleProgressBar[accent])}
            style={{ width: `${pct}%` }}
          />
        </div>
      </div>

      {selected && (
        <p className="text-[11px] font-medium text-foreground/80">محدّد في المصفوفة أدناه</p>
      )}
    </button>
  );
}
