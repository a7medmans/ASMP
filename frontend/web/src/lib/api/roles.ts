import { api, unwrapApiData } from "./client";

export type RoleItem = {
  name: string;
  nameAr?: string | null;
  description?: string | null;
  permissionCount: number;
};

export type PermissionMatrixRow = {
  code: string;
  labelAr: string;
  module: string;
  moduleLabelAr: string;
  roleAccess: Record<string, boolean>;
};

export type PermissionMatrix = {
  roles: RoleItem[];
  rows: PermissionMatrixRow[];
};

export const rolesApi = {
  list: () => unwrapApiData<RoleItem[]>(api.get("/roles")),

  permissionsMatrix: () => unwrapApiData<PermissionMatrix>(api.get("/roles/permissions-matrix")),

  updateRolePermissions: (roleName: string, permissionCodes: string[]) =>
    unwrapApiData<void>(
      api.put(`/roles/${encodeURIComponent(roleName)}/permissions`, {
        permissionCodes,
      }),
    ),
};
