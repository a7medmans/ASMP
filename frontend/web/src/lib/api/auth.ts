import { api, unwrapApiData } from "./client";
import type { AuthUser } from "@/store/auth-store";

export type LoginRequest = {
  usernameOrEmail: string;
  password: string;
  branchId?: number | null;
};

export type LoginBranchesPreviewRequest = {
  usernameOrEmail: string;
  password: string;
};

export type LoginBranchesPreview = {
  fullName: string;
  isGlobalAdmin: boolean;
  requiresBranchSelection: boolean;
  branches: AuthUser["branches"];
};

export type AuthResponse = {
  accessToken: string;
  accessTokenExpiresAt: string;
  refreshToken: string;
  refreshTokenExpiresAt: string;
  user: AuthUser;
};

export type RefreshTokenRequest = {
  refreshToken: string;
  branchId?: number | null;
};

export const authApi = {
  login: (req: LoginRequest) =>
    api.post<AuthResponse>("/auth/login", req).then((r) => r.data),

  loginBranchesPreview: (req: LoginBranchesPreviewRequest) =>
    unwrapApiData<LoginBranchesPreview>(api.post("/auth/login-branches-preview", req)),

  switchBranch: (branchId: number | null) =>
    unwrapApiData<AuthResponse>(api.post("/auth/switch-branch", { branchId })),

  refresh: (req: RefreshTokenRequest) =>
    api.post<AuthResponse>("/auth/refresh", req).then((r) => r.data),

  logout: (refreshToken?: string | null) =>
    api.post<void>("/auth/logout", { refreshToken: refreshToken ?? null }),

  me: () => api.get<AuthUser>("/auth/me").then((r) => r.data),
};
