"use client";

import type { PermissionMatrix, PermissionMatrixRow } from "@/lib/api/roles";
import {
  getRoleTheme,
  moduleStripeClass,
  roleCheckIcon,
  roleIconWrap,
} from "@/lib/settings/role-theme";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Checkbox } from "@/components/ui/checkbox";
import { cn } from "@/lib/utils";
import { Check, ChevronDown, X } from "lucide-react";

type Group = [string, PermissionMatrixRow[]];

type PermissionsMatrixMobileProps = {
  groupedRows: Group[];
  visibleRoles: PermissionMatrix["roles"];
  focusedRole: string | null;
  expandedModules: Set<string>;
  onToggleModule: (moduleKey: string) => void;
  onPickRole: () => void;
  editingRole?: string | null;
  draftAccess?: Record<string, boolean>;
  onTogglePermission?: (code: string) => void;
};

export function PermissionsMatrixMobile({
  groupedRows,
  visibleRoles,
  focusedRole,
  expandedModules,
  onToggleModule,
  onPickRole,
  editingRole = null,
  draftAccess,
  onTogglePermission,
}: PermissionsMatrixMobileProps) {
  if (visibleRoles.length === 1 && focusedRole) {
    const role = visibleRoles[0]!;
    const theme = getRoleTheme(role.name);
    const { icon: Icon, accent } = theme;

    return (
      <div className="md:hidden space-y-3">
        <div
          className={cn(
            "flex items-center gap-3 rounded-lg border p-3",
            roleIconWrap[accent],
          )}
        >
          <Icon className="size-5 shrink-0" />
          <div className="min-w-0">
            <p className="font-medium text-sm">{role.nameAr ?? theme.labelAr}</p>
            <p className="text-xs opacity-80 font-mono" dir="ltr">
              {role.name}
            </p>
          </div>
        </div>

        {groupedRows.map(([moduleKey, rows]) => (
          <MobileModuleBlock
            key={moduleKey}
            moduleKey={moduleKey}
            moduleLabel={rows[0]?.moduleLabelAr ?? moduleKey}
            rows={rows}
            role={role}
            expanded={expandedModules.has(moduleKey)}
            onToggle={() => onToggleModule(moduleKey)}
            isEditing={editingRole === role.name}
            draftAccess={draftAccess}
            onTogglePermission={onTogglePermission}
          />
        ))}
      </div>
    );
  }

  if (!focusedRole) {
    return (
      <div className="md:hidden rounded-lg border border-dashed p-6 text-center space-y-3">
        <p className="text-sm text-muted-foreground">
          على الشاشات الصغيرة، اختر دوراً من البطاقات أعلاه أو من فلتر «الدور» لعرض الصلاحيات بشكل
          أوضح.
        </p>
        <Button type="button" variant="secondary" size="sm" onClick={onPickRole}>
          الانتقال لبطاقات الأدوار
        </Button>
      </div>
    );
  }

  return null;
}

function MobileModuleBlock({
  moduleKey,
  moduleLabel,
  rows,
  role,
  expanded,
  onToggle,
  isEditing,
  draftAccess,
  onTogglePermission,
}: {
  moduleKey: string;
  moduleLabel: string;
  rows: PermissionMatrixRow[];
  role: PermissionMatrix["roles"][number];
  expanded: boolean;
  onToggle: () => void;
  isEditing: boolean;
  draftAccess?: Record<string, boolean>;
  onTogglePermission?: (code: string) => void;
}) {
  const { accent } = getRoleTheme(role.name);
  const allowedCount = rows.filter((r) => {
    const allowed = isEditing && draftAccess ? (draftAccess[r.code] ?? false) : r.roleAccess[role.name];
    return allowed;
  }).length;

  return (
    <div className="rounded-lg border overflow-hidden">
      <Button
        type="button"
        variant="ghost"
        className={cn(
          "w-full h-auto rounded-none px-3 py-2.5 justify-between border-r-4",
          moduleStripeClass(moduleKey),
        )}
        onClick={onToggle}
        aria-expanded={expanded}
      >
        <span className="flex items-center gap-2 font-semibold text-sm">
          <ChevronDown className={cn("size-4 transition-transform", expanded && "rotate-180")} />
          {moduleLabel}
        </span>
        <Badge variant="secondary" className="text-[10px]">
          {allowedCount}/{rows.length}
        </Badge>
      </Button>
      {expanded && (
        <ul className="divide-y">
          {rows.map((row) => {
            const allowed =
              isEditing && draftAccess
                ? (draftAccess[row.code] ?? false)
                : row.roleAccess[role.name];
            return (
              <li key={row.code} className="px-3 py-2.5 flex items-start justify-between gap-2">
                <div className="min-w-0">
                  <p className="text-sm">{row.labelAr}</p>
                  <p className="text-[11px] text-muted-foreground font-mono" dir="ltr">
                    {row.code}
                  </p>
                </div>
                {isEditing && onTogglePermission ? (
                  <Checkbox
                    checked={allowed}
                    onCheckedChange={() => onTogglePermission(row.code)}
                    aria-label={row.labelAr}
                    className="shrink-0 mt-0.5"
                  />
                ) : allowed ? (
                  <Check className={cn("size-4 shrink-0 mt-0.5", roleCheckIcon[accent])} />
                ) : (
                  <X className="size-4 shrink-0 mt-0.5 text-muted-foreground/35" />
                )}
              </li>
            );
          })}
        </ul>
      )}
    </div>
  );
}
