"use client";

import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Pencil, Save, X } from "lucide-react";

import { authApi } from "@/lib/api/auth";
import { rolesApi } from "@/lib/api/roles";
import { queryKeys } from "@/lib/query/keys";
import { useDebounce } from "@/hooks/use-debounce";
import { usePermissions } from "@/hooks/use-permissions";
import { useAuthStore } from "@/store/auth-store";
import { getRoleTheme } from "@/lib/settings/role-theme";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { ContentCard, EmptyState, toast } from "@/components/shared";
import { PermissionsMatrixMobile } from "./permissions-matrix-mobile";
import { PermissionsMatrixTable } from "./permissions-matrix-table";
import { PermissionsMatrixToolbar } from "./permissions-matrix-toolbar";
import { RoleSummaryCard } from "./role-summary-card";
import { RolesTabSkeleton } from "./roles-tab-skeleton";

function buildDraftFromMatrix(
  rows: { code: string; roleAccess: Record<string, boolean> }[],
  roleName: string,
): Record<string, boolean> {
  const draft: Record<string, boolean> = {};
  for (const row of rows) {
    draft[row.code] = row.roleAccess[roleName] ?? false;
  }
  return draft;
}

export function SettingsRolesTab() {
  const queryClient = useQueryClient();
  const { canManageUsers } = usePermissions();
  const currentUser = useAuthStore((s) => s.user);
  const updateUser = useAuthStore((s) => s.updateUser);

  const [search, setSearch] = useState("");
  const [roleFilter, setRoleFilter] = useState("all");
  const [moduleFilter, setModuleFilter] = useState("all");
  const [expandedModules, setExpandedModules] = useState<Set<string>>(new Set());
  const [editMode, setEditMode] = useState(false);
  const [editingRole, setEditingRole] = useState<string | null>(null);
  const [draftAccess, setDraftAccess] = useState<Record<string, boolean>>({});

  const debouncedSearch = useDebounce(search);
  const rolesGridRef = useRef<HTMLDivElement>(null);
  const matrixSectionRef = useRef<HTMLDivElement>(null);

  const { data: roles } = useQuery({
    queryKey: [...queryKeys.settings.permissionsMatrix, "roles"],
    queryFn: rolesApi.list,
  });

  const { data: matrix, isLoading } = useQuery({
    queryKey: queryKeys.settings.permissionsMatrix,
    queryFn: rolesApi.permissionsMatrix,
  });

  const totalPermissions = matrix?.rows.length ?? 0;
  const isAdmin = currentUser?.roles.includes("Admin") ?? false;

  const moduleOptions = useMemo(() => {
    if (!matrix) return [];
    const seen = new Map<string, string>();
    for (const row of matrix.rows) {
      if (!seen.has(row.module)) seen.set(row.module, row.moduleLabelAr);
    }
    return [...seen.entries()]
      .map(([value, label]) => ({ value, label }))
      .sort((a, b) => a.label.localeCompare(b.label, "ar"));
  }, [matrix]);

  const searchFilteredRows = useMemo(() => {
    if (!matrix) return [];
    const q = debouncedSearch.trim().toLowerCase();
    if (!q) return matrix.rows;
    return matrix.rows.filter(
      (r) =>
        r.code.toLowerCase().includes(q) ||
        r.labelAr.includes(q) ||
        r.moduleLabelAr.includes(q),
    );
  }, [matrix, debouncedSearch]);

  const filteredRows = useMemo(() => {
    if (moduleFilter === "all") return searchFilteredRows;
    return searchFilteredRows.filter((r) => r.module === moduleFilter);
  }, [searchFilteredRows, moduleFilter]);

  const groupedRows = useMemo(() => {
    const groups = new Map<string, typeof filteredRows>();
    for (const row of filteredRows) {
      const list = groups.get(row.module) ?? [];
      list.push(row);
      groups.set(row.module, list);
    }
    return [...groups.entries()].sort((a, b) =>
      (a[1][0]?.moduleLabelAr ?? a[0]).localeCompare(b[1][0]?.moduleLabelAr ?? b[0], "ar"),
    );
  }, [filteredRows]);

  const allModuleKeys = useMemo(() => groupedRows.map(([key]) => key), [groupedRows]);

  useEffect(() => {
    if (allModuleKeys.length === 0) return;
    setExpandedModules((prev) => {
      const next = new Set(prev);
      for (const key of allModuleKeys) {
        if (!next.has(key)) next.add(key);
      }
      return next;
    });
  }, [allModuleKeys]);

  const displayRoles = matrix?.roles ?? roles ?? [];

  const visibleRoles = useMemo(() => {
    if (!matrix) return [];
    if (roleFilter === "all") return matrix.roles;
    return matrix.roles.filter((r) => r.name === roleFilter);
  }, [matrix, roleFilter]);

  const selectedRoleForEdit = roleFilter !== "all" ? roleFilter : null;

  const canEditSelectedRole =
    canManageUsers &&
    selectedRoleForEdit !== null &&
    (selectedRoleForEdit !== "Admin" || isAdmin);

  const isDirty = useMemo(() => {
    if (!matrix || !editingRole) return false;
    return matrix.rows.some((row) => (draftAccess[row.code] ?? false) !== row.roleAccess[editingRole]);
  }, [matrix, editingRole, draftAccess]);

  const startEditing = useCallback(() => {
    if (!matrix || !selectedRoleForEdit || !canEditSelectedRole) return;
    setEditingRole(selectedRoleForEdit);
    setDraftAccess(buildDraftFromMatrix(matrix.rows, selectedRoleForEdit));
    setEditMode(true);
    if (roleFilter === "all") {
      setRoleFilter(selectedRoleForEdit);
    }
  }, [matrix, selectedRoleForEdit, canEditSelectedRole, roleFilter]);

  const cancelEditing = useCallback(() => {
    setEditMode(false);
    setEditingRole(null);
    setDraftAccess({});
  }, []);

  useEffect(() => {
    if (editMode && roleFilter !== editingRole) {
      cancelEditing();
    }
  }, [roleFilter, editMode, editingRole, cancelEditing]);

  const saveMutation = useMutation({
    mutationFn: async () => {
      if (!editingRole) throw new Error("لم يُحدد دور");
      const codes = Object.entries(draftAccess)
        .filter(([, allowed]) => allowed)
        .map(([code]) => code);
      await rolesApi.updateRolePermissions(editingRole, codes);
    },
    onSuccess: async () => {
      toast.success("تم حفظ صلاحيات الدور");
      await queryClient.invalidateQueries({ queryKey: queryKeys.settings.permissionsMatrix });
      cancelEditing();

      if (currentUser?.roles.includes(editingRole!)) {
        try {
          const me = await authApi.me();
          updateUser(me);
        } catch {
          toast.error("تم الحفظ — أعد تسجيل الدخول لتطبيق صلاحياتك الجديدة");
        }
      }
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const togglePermission = useCallback((code: string) => {
    setDraftAccess((prev) => ({ ...prev, [code]: !prev[code] }));
  }, []);

  const toggleRoleCard = useCallback((name: string) => {
    setRoleFilter((prev) => {
      const next = prev === name ? "all" : name;
      if (next !== "all") {
        requestAnimationFrame(() => {
          matrixSectionRef.current?.scrollIntoView({ behavior: "smooth", block: "start" });
        });
      }
      return next;
    });
  }, []);

  const onToggleModule = useCallback((moduleKey: string) => {
    setExpandedModules((prev) => {
      const next = new Set(prev);
      if (next.has(moduleKey)) next.delete(moduleKey);
      else next.add(moduleKey);
      return next;
    });
  }, []);

  const expandAllModules = () => setExpandedModules(new Set(allModuleKeys));
  const collapseAllModules = () => setExpandedModules(new Set());

  const hasActiveFilters =
    debouncedSearch.trim().length > 0 || roleFilter !== "all" || moduleFilter !== "all";

  const clearFilters = () => {
    setSearch("");
    setRoleFilter("all");
    setModuleFilter("all");
    expandAllModules();
  };

  if (isLoading) return <RolesTabSkeleton />;

  if (!matrix) {
    return (
      <ContentCard title="الأدوار والصلاحيات">
        <EmptyState title="لا بيانات" description="تعذّر تحميل مصفوفة الصلاحيات" />
      </ContentCard>
    );
  }

  const matrixHighlight = roleFilter === "all" ? null : roleFilter;

  return (
    <div className="space-y-4">
      <ContentCard
        title="الأدوار في النظام"
        description={
          canManageUsers
            ? "اختر دوراً ثم عدّل صلاحياته من المصفوفة"
            : "عرض صلاحيات الأدوار المعرفة في النظام"
        }
      >
        <div
          ref={rolesGridRef}
          id="roles-summary-grid"
          className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-5"
        >
          {displayRoles.map((role) => (
            <RoleSummaryCard
              key={role.name}
              role={role}
              totalPermissions={totalPermissions}
              selected={roleFilter === role.name}
              isCurrentUserRole={currentUser?.roles.includes(role.name)}
              onSelect={() => toggleRoleCard(role.name)}
            />
          ))}
        </div>
      </ContentCard>

      <ContentCard
        title="مصفوفة الصلاحيات"
        description={
          editMode && editingRole
            ? `وضع التعديل — ${getRoleTheme(editingRole).labelAr}`
            : "✓ مسموح · انقر عنوان الوحدة للطي"
        }
      >
        <div ref={matrixSectionRef}>
          <PermissionsMatrixToolbar
            search={search}
            onSearchChange={setSearch}
            roleFilter={roleFilter}
            onRoleFilterChange={(v) => setRoleFilter(v)}
            roles={displayRoles}
            moduleFilter={moduleFilter}
            onModuleFilterChange={setModuleFilter}
            moduleOptions={moduleOptions}
            onExpandAll={expandAllModules}
            onCollapseAll={collapseAllModules}
            hasActiveFilters={hasActiveFilters}
            onClearFilters={clearFilters}
            resultCount={filteredRows.length}
          />

          {canManageUsers && (
            <div className="mb-4 flex flex-wrap items-center gap-2">
              {!editMode ? (
                <>
                  <Button
                    type="button"
                    size="sm"
                    variant="default"
                    disabled={!canEditSelectedRole}
                    onClick={startEditing}
                  >
                    <Pencil className="size-4 ml-1" />
                    تعديل صلاحيات الدور
                  </Button>
                  {!selectedRoleForEdit && (
                    <span className="text-xs text-muted-foreground">
                      اختر دوراً من البطاقات أو فلتر «الدور» أولاً
                    </span>
                  )}
                  {selectedRoleForEdit === "Admin" && !isAdmin && (
                    <span className="text-xs text-amber-600 dark:text-amber-500">
                      تعديل مدير النظام متاح لحساب مدير النظام فقط
                    </span>
                  )}
                </>
              ) : (
                <>
                  <Button
                    type="button"
                    size="sm"
                    disabled={!isDirty || saveMutation.isPending}
                    onClick={() => saveMutation.mutate()}
                  >
                    <Save className="size-4 ml-1" />
                    {saveMutation.isPending ? "جاري الحفظ…" : "حفظ التغييرات"}
                  </Button>
                  <Button
                    type="button"
                    size="sm"
                    variant="outline"
                    disabled={saveMutation.isPending}
                    onClick={cancelEditing}
                  >
                    <X className="size-4 ml-1" />
                    إلغاء
                  </Button>
                  {isDirty && (
                    <Badge variant="secondary" className="text-xs">
                      تغييرات غير محفوظة
                    </Badge>
                  )}
                </>
              )}
            </div>
          )}

          {currentUser && (
            <div className="text-xs text-muted-foreground mb-4 flex flex-wrap items-center gap-2">
              <span>
                دورك الحالي:{" "}
                <span className="font-medium text-foreground">
                  {currentUser.roles.map((r) => getRoleTheme(r).labelAr).join("، ")}
                </span>
              </span>
              {currentUser.isGlobalAdmin && <Badge variant="outline">مدير عام</Badge>}
            </div>
          )}

          {filteredRows.length === 0 ? (
            <EmptyState
              title="لا نتائج"
              description={
                hasActiveFilters
                  ? "جرّب تغيير البحث أو الفلاتر"
                  : "لا توجد صلاحيات لعرضها"
              }
            />
          ) : (
            <>
              <PermissionsMatrixTable
                matrix={matrix}
                groupedRows={groupedRows}
                visibleRoles={visibleRoles}
                highlightRole={matrixHighlight}
                expandedModules={expandedModules}
                onToggleModule={onToggleModule}
                editingRole={editMode ? editingRole : null}
                draftAccess={draftAccess}
                onTogglePermission={editMode ? togglePermission : undefined}
              />
              <PermissionsMatrixMobile
                groupedRows={groupedRows}
                visibleRoles={visibleRoles}
                focusedRole={roleFilter === "all" ? null : roleFilter}
                expandedModules={expandedModules}
                onToggleModule={onToggleModule}
                onPickRole={() =>
                  rolesGridRef.current?.scrollIntoView({ behavior: "smooth", block: "start" })
                }
                editingRole={editMode ? editingRole : null}
                draftAccess={draftAccess}
                onTogglePermission={editMode ? togglePermission : undefined}
              />
            </>
          )}
        </div>

        {canManageUsers && (
          <p className="text-xs text-muted-foreground mt-4">
            يتطلب التعديل صلاحية «إدارة المستخدمين». التغييرات تُطبَّق فور الحفظ على المستخدمين
            الجدد؛ قد يحتاج المستخدم الحالي تحديث الجلسة أو إعادة الدخول.
          </p>
        )}
      </ContentCard>
    </div>
  );
}
