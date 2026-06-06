"use client";

import { create } from "zustand";
import { persist } from "zustand/middleware";
import { clearSessionCookie, setSessionCookie } from "@/lib/auth/session-cookie";

export type BranchSummary = {
  id: number;
  publicId: string;
  code: string;
  name: string;
  isDefault: boolean;
};

export type AuthUser = {
  id: number;
  publicId: string;
  username: string;
  email: string;
  fullName: string;
  fullNameAr?: string | null;
  roles: string[];
  permissions: string[];
  branchId?: number | null;
  branches: BranchSummary[];
  isGlobalAdmin: boolean;
  lastLoginAt?: string | null;
};

type AuthState = {
  accessToken: string | null;
  refreshToken: string | null;
  user: AuthUser | null;
  accessTokenExpiresAt: string | null;
  refreshTokenExpiresAt: string | null;
  setSession: (
    accessToken: string,
    refreshToken: string,
    user: AuthUser,
    accessTokenExpiresAt: string,
    refreshTokenExpiresAt: string,
  ) => void;
  updateAccessToken: (accessToken: string, accessTokenExpiresAt: string) => void;
  updateUser: (user: AuthUser) => void;
  logout: () => void;
  isAuthenticated: () => boolean;
  hasPermission: (permission: string) => boolean;
};

export const useAuthStore = create<AuthState>()(
  persist(
    (set, get) => ({
      accessToken: null,
      refreshToken: null,
      user: null,
      accessTokenExpiresAt: null,
      refreshTokenExpiresAt: null,
      setSession: (accessToken, refreshToken, user, accessTokenExpiresAt, refreshTokenExpiresAt) => {
        setSessionCookie();
        set({ accessToken, refreshToken, user, accessTokenExpiresAt, refreshTokenExpiresAt });
      },
      updateAccessToken: (accessToken, accessTokenExpiresAt) =>
        set({ accessToken, accessTokenExpiresAt }),
      updateUser: (user) => set({ user }),
      logout: () => {
        clearSessionCookie();
        set({
          accessToken: null,
          refreshToken: null,
          user: null,
          accessTokenExpiresAt: null,
          refreshTokenExpiresAt: null,
        });
      },
      isAuthenticated: () => {
        const s = get();
        if (!s.accessToken || !s.accessTokenExpiresAt) return false;
        return new Date(s.accessTokenExpiresAt).getTime() > Date.now();
      },
      hasPermission: (permission) => {
        const s = get();
        if (!s.user) return false;
        if (s.user.isGlobalAdmin) return true;
        return s.user.permissions.includes(permission);
      },
    }),
    { name: "asmp-auth" },
  ),
);

export const roleNames: Record<string, string> = {
  Admin: "مدير النظام",
  Manager: "مدير",
  Cashier: "أمين صندوق",
  Technician: "فني",
  Viewer: "مشاهد",
};

export function formatUserRoles(roles: string[]): string {
  if (!roles.length) return "—";
  return roles.map((r) => roleNames[r] ?? r).join("، ");
}
