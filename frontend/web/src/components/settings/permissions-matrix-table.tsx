"use client";

import type { PermissionMatrix, PermissionMatrixRow } from "@/lib/api/roles";
import {
  getRoleTheme,
  moduleStripeClass,
  roleCheckBadge,
  roleCheckIcon,
  roleMatrixCellAllowed,
  roleMatrixColumnHighlight,
  roleMatrixHeader,
} from "@/lib/settings/role-theme";
import { Button } from "@/components/ui/button";
import { Checkbox } from "@/components/ui/checkbox";
import { cn } from "@/lib/utils";
import { Check, ChevronDown, X } from "lucide-react";

type Group = [string, PermissionMatrixRow[]];

const thBase =
  "px-3 py-3 text-center align-middle font-semibold text-sm border-b border-border/80";
const tdPermission =
  "px-4 py-3 text-right align-middle bg-background/95 sticky right-0 z-[1] border-l border-border/60 shadow-[-4px_0_8px_-4px_rgba(0,0,0,0.06)] min-w-[220px] max-w-[280px]";
const tdRole = "px-2 py-3 text-center align-middle border-l border-border/40 w-[100px]";

type PermissionsMatrixTableProps = {
  matrix: PermissionMatrix;
  groupedRows: Group[];
  visibleRoles: PermissionMatrix["roles"];
  highlightRole: string | null;
  expandedModules: Set<string>;
  onToggleModule: (moduleKey: string) => void;
  editingRole?: string | null;
  draftAccess?: Record<string, boolean>;
  onTogglePermission?: (permissionCode: string) => void;
};

export function PermissionsMatrixTable({
  matrix,
  groupedRows,
  visibleRoles,
  highlightRole,
  expandedModules,
  onToggleModule,
  editingRole = null,
  draftAccess,
  onTogglePermission,
}: PermissionsMatrixTableProps) {
  const showHighlightOnly = highlightRole !== null && visibleRoles.length === matrix.roles.length;
  const singleRole = visibleRoles.length === 1;

  return (
    <div className="hidden md:block overflow-x-auto rounded-lg border border-border/80 bg-card shadow-sm max-h-[min(70vh,640px)] overflow-y-auto">
      <table className="w-full text-sm border-collapse min-w-max">
        <thead className="sticky top-0 z-20">
          <tr className="bg-muted/90 backdrop-blur-sm">
            <th
              className={cn(
                thBase,
                "sticky right-0 z-30 bg-muted/95 text-foreground border-l border-border/60 shadow-[-4px_0_8px_-4px_rgba(0,0,0,0.06)] min-w-[220px]",
              )}
            >
              <span className="block w-full text-center">الصلاحية</span>
            </th>
            {visibleRoles.map((role) => {
              const { accent } = getRoleTheme(role.name);
              const isHighlighted = highlightRole === role.name || singleRole;
              const isDimmed = showHighlightOnly && !isHighlighted;
              return (
                <th
                  key={role.name}
                  className={cn(
                    thBase,
                    "min-w-[100px] transition-opacity",
                    roleMatrixHeader[accent],
                    isHighlighted && roleMatrixColumnHighlight[accent],
                    isDimmed && "opacity-45",
                  )}
                >
                  <div className="flex flex-col items-center justify-center gap-0.5 w-full">
                    <span className="leading-tight">{role.nameAr ?? role.name}</span>
                    <span
                      className="text-[11px] font-normal opacity-75 font-mono tracking-tight"
                      dir="ltr"
                    >
                      {role.name}
                    </span>
                  </div>
                </th>
              );
            })}
          </tr>
        </thead>
        <tbody className="divide-y divide-border/50">
          {groupedRows.map(([moduleKey, rows]) => {
            const expanded = expandedModules.has(moduleKey);
            const moduleLabel = rows[0]?.moduleLabelAr ?? moduleKey;
            const allowedInModule = rows.filter((r) =>
              visibleRoles.some((role) => r.roleAccess[role.name]),
            ).length;

            return (
              <ModuleTableGroup
                key={moduleKey}
                moduleKey={moduleKey}
                moduleLabel={moduleLabel}
                rows={rows}
                expanded={expanded}
                colSpan={visibleRoles.length + 1}
                allowedInModule={allowedInModule}
                totalInModule={rows.length}
                onToggle={() => onToggleModule(moduleKey)}
                visibleRoles={visibleRoles}
                highlightRole={highlightRole}
                showHighlightOnly={showHighlightOnly}
                singleRole={singleRole}
                editingRole={editingRole}
                draftAccess={draftAccess}
                onTogglePermission={onTogglePermission}
              />
            );
          })}
        </tbody>
      </table>
    </div>
  );
}

function PermissionCell({
  allowed,
  roleName,
  roleLabel,
  isHighlighted,
  isDimmed,
  isEditing,
  permissionCode,
  onTogglePermission,
}: {
  allowed: boolean;
  roleName: string;
  roleLabel: string;
  isHighlighted: boolean;
  isDimmed: boolean;
  isEditing: boolean;
  permissionCode: string;
  onTogglePermission?: (code: string) => void;
}) {
  const { accent } = getRoleTheme(roleName);

  return (
    <td
      className={cn(
        tdRole,
        "transition-colors",
        isHighlighted && roleMatrixColumnHighlight[accent],
        !isHighlighted && isDimmed && "opacity-40",
        allowed ? roleMatrixCellAllowed[accent] : "bg-transparent",
        isEditing && "ring-1 ring-inset ring-primary/20",
      )}
    >
      <div className="flex items-center justify-center w-full">
        {isEditing && onTogglePermission ? (
          <Checkbox
            checked={allowed}
            onCheckedChange={() => onTogglePermission(permissionCode)}
            aria-label={`${allowed ? "إلغاء" : "منح"} ${permissionCode} لـ ${roleLabel}`}
            className="size-5"
          />
        ) : allowed ? (
          <span
            className={cn(
              "inline-flex size-7 items-center justify-center rounded-full",
              roleCheckBadge[accent],
            )}
          >
            <Check className={cn("size-4", roleCheckIcon[accent])} aria-hidden />
            <span className="sr-only">مسموح لـ {roleLabel}</span>
          </span>
        ) : (
          <span className="inline-flex size-7 items-center justify-center rounded-full bg-muted/40">
            <X className="size-3.5 text-muted-foreground/40" aria-hidden />
            <span className="sr-only">غير مسموح لـ {roleLabel}</span>
          </span>
        )}
      </div>
    </td>
  );
}

function ModuleTableGroup({
  moduleKey,
  moduleLabel,
  rows,
  expanded,
  colSpan,
  allowedInModule,
  totalInModule,
  onToggle,
  visibleRoles,
  highlightRole,
  showHighlightOnly,
  singleRole,
  editingRole,
  draftAccess,
  onTogglePermission,
}: {
  moduleKey: string;
  moduleLabel: string;
  rows: PermissionMatrixRow[];
  expanded: boolean;
  colSpan: number;
  allowedInModule: number;
  totalInModule: number;
  onToggle: () => void;
  visibleRoles: PermissionMatrix["roles"];
  highlightRole: string | null;
  showHighlightOnly: boolean;
  singleRole: boolean;
  editingRole: string | null;
  draftAccess?: Record<string, boolean>;
  onTogglePermission?: (code: string) => void;
}) {
  const stripe = moduleStripeClass(moduleKey);

  return (
    <>
      <tr className="bg-muted/50">
        <td colSpan={colSpan} className="p-0 border-y border-border/60">
          <Button
            type="button"
            variant="ghost"
            className={cn(
              "w-full h-auto rounded-none px-4 py-3 justify-between gap-3 font-semibold text-sm hover:bg-muted/70",
              "border-r-4",
              stripe,
            )}
            onClick={onToggle}
            aria-expanded={expanded}
          >
            <span className="flex items-center justify-center gap-2 flex-1 text-center sm:text-right sm:justify-start">
              <ChevronDown
                className={cn("size-4 shrink-0 transition-transform text-muted-foreground", expanded && "rotate-180")}
              />
              {moduleLabel}
            </span>
            <span className="text-xs font-medium tabular-nums px-2 py-0.5 rounded-md shrink-0 bg-background/80 text-muted-foreground border border-border/60">
              {allowedInModule}/{totalInModule}
            </span>
          </Button>
        </td>
      </tr>
      {expanded &&
        rows.map((row, rowIndex) => (
          <tr
            key={row.code}
            className={cn(
              "hover:bg-muted/25 transition-colors",
              rowIndex % 2 === 0 ? "bg-card" : "bg-muted/15",
            )}
          >
            <td className={tdPermission}>
              <div className="font-medium text-foreground/95">{row.labelAr}</div>
              <div className="text-[11px] text-muted-foreground font-mono mt-0.5" dir="ltr">
                {row.code}
              </div>
            </td>
            {visibleRoles.map((role) => {
              const isEditingCol = editingRole === role.name;
              const allowed = isEditingCol && draftAccess
                ? (draftAccess[row.code] ?? false)
                : row.roleAccess[role.name];
              const isHighlighted = highlightRole === role.name || singleRole || isEditingCol;
              const isDimmed = showHighlightOnly && !isHighlighted;
              return (
                <PermissionCell
                  key={role.name}
                  allowed={allowed}
                  roleName={role.name}
                  roleLabel={role.nameAr ?? role.name}
                  isHighlighted={isHighlighted}
                  isDimmed={isDimmed}
                  isEditing={isEditingCol}
                  permissionCode={row.code}
                  onTogglePermission={onTogglePermission}
                />
              );
            })}
          </tr>
        ))}
    </>
  );
}
