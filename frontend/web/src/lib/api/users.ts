import { api, type ApiPagedResponse, unwrapApiData } from "./client";

export type UserRole = 1 | 2 | 3 | 4 | 5;

export type UserListItem = {
  id: number;
  publicId: string;
  username: string;
  email: string;
  fullName: string;
  roles: string[];
  isActive: boolean;
  isGlobalAdmin: boolean;
  defaultBranchId?: number | null;
  lastLoginAt?: string | null;
  createdAt: string;
};

export type BranchSummary = {
  id: number;
  publicId: string;
  code: string;
  name: string;
  isDefault: boolean;
};

export type UserDetail = {
  id: number;
  publicId: string;
  username: string;
  email: string;
  fullName: string;
  fullNameAr?: string | null;
  phone?: string | null;
  roles: string[];
  permissions: string[];
  branches: BranchSummary[];
  isActive: boolean;
  isGlobalAdmin: boolean;
  defaultBranchId?: number | null;
  lastLoginAt?: string | null;
  createdAt: string;
  updatedAt?: string | null;
};

export type PagedResult<T> = {
  items: T[];
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
  hasNext: boolean;
  hasPrevious: boolean;
};

export type UsersListParams = {
  page?: number;
  pageSize?: number;
  search?: string;
};

export type CreateUserRequest = {
  username: string;
  email: string;
  fullName: string;
  password: string;
  fullNameAr?: string | null;
  phone?: string | null;
  role: UserRole;
  defaultBranchId?: number | null;
  branchIds?: number[] | null;
  isGlobalAdmin?: boolean;
};

export type UpdateUserRequest = {
  email: string;
  fullName: string;
  fullNameAr?: string | null;
  phone?: string | null;
  role: UserRole;
  defaultBranchId?: number | null;
  branchIds?: number[] | null;
  isActive: boolean;
  isGlobalAdmin: boolean;
};

export const usersApi = {
  list: (params: UsersListParams = {}) =>
    api
      .get<ApiPagedResponse<UserListItem>>("/users", { params })
      .then((r) => r.data as unknown as PagedResult<UserListItem>),

  get: (id: number) => unwrapApiData<UserDetail>(api.get(`/users/${id}`)),

  create: (body: CreateUserRequest) => unwrapApiData<UserDetail>(api.post("/users", body)),

  update: (id: number, body: UpdateUserRequest) => unwrapApiData<UserDetail>(api.put(`/users/${id}`, body)),

  deactivate: (id: number) => unwrapApiData<void>(api.post(`/users/${id}/deactivate`)),

  reactivate: (id: number) => unwrapApiData<void>(api.post(`/users/${id}/reactivate`)),

  resetPassword: (id: number, newPassword: string) =>
    unwrapApiData<void>(api.post(`/users/${id}/reset-password`, { newPassword })),

  assignBranches: (id: number, branchIds: number[], defaultBranchId?: number | null) =>
    unwrapApiData<void>(api.put(`/users/${id}/branches`, { branchIds, defaultBranchId })),
};
