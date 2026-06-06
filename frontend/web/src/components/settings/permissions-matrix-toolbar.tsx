"use client";

import type { RoleItem } from "@/lib/api/roles";
import { getRoleTheme } from "@/lib/settings/role-theme";
import { Button } from "@/components/ui/button";
import { FilterBar, FilterGroup, SearchInput, SelectFilter } from "@/components/shared";
import type { FilterOption } from "@/components/shared";

type PermissionsMatrixToolbarProps = {
  search: string;
  onSearchChange: (v: string) => void;
  roleFilter: string;
  onRoleFilterChange: (v: string) => void;
  roles: RoleItem[];
  moduleFilter: string;
  onModuleFilterChange: (v: string) => void;
  moduleOptions: FilterOption[];
  onExpandAll: () => void;
  onCollapseAll: () => void;
  hasActiveFilters: boolean;
  onClearFilters: () => void;
  resultCount: number;
};

export function PermissionsMatrixToolbar({
  search,
  onSearchChange,
  roleFilter,
  onRoleFilterChange,
  roles,
  moduleFilter,
  onModuleFilterChange,
  moduleOptions,
  onExpandAll,
  onCollapseAll,
  hasActiveFilters,
  onClearFilters,
  resultCount,
}: PermissionsMatrixToolbarProps) {
  const roleOptions: FilterOption[] = roles.map((r) => ({
    value: r.name,
    label: r.nameAr ?? getRoleTheme(r.name).labelAr,
  }));

  return (
    <div className="space-y-3 mb-4">
      <FilterBar>
        <FilterGroup className="flex-1">
          <SearchInput
            value={search}
            onChange={onSearchChange}
            placeholder="بحث في الصلاحيات…"
            className="min-w-[200px] max-w-sm flex-1"
          />
          <SelectFilter
            label="الدور"
            value={roleFilter}
            allLabel="كل الأدوار"
            onChange={onRoleFilterChange}
            options={roleOptions}
          />
          <SelectFilter
            label="الوحدة"
            value={moduleFilter}
            allLabel="كل الوحدات"
            onChange={onModuleFilterChange}
            options={moduleOptions}
          />
        </FilterGroup>
        <FilterGroup>
          <Button type="button" variant="outline" size="sm" onClick={onExpandAll}>
            فتح الكل
          </Button>
          <Button type="button" variant="outline" size="sm" onClick={onCollapseAll}>
            طي الكل
          </Button>
          {hasActiveFilters && (
            <Button type="button" variant="ghost" size="sm" onClick={onClearFilters}>
              مسح الفلاتر
            </Button>
          )}
        </FilterGroup>
      </FilterBar>
      <p className="text-xs text-muted-foreground">
        {resultCount} صلاحية معروضة
        {roleFilter !== "all" && (
          <>
            {" "}
            · عمود: <span className="font-medium text-foreground">{getRoleTheme(roleFilter).labelAr}</span>
          </>
        )}
      </p>
    </div>
  );
}
