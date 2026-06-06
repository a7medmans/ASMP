"use client";

import { useAuthStore } from "@/store/auth-store";

export function useAuth() {
  const accessToken = useAuthStore((s) => s.accessToken);
  const user = useAuthStore((s) => s.user);
  const setSession = useAuthStore((s) => s.setSession);
  const logout = useAuthStore((s) => s.logout);
  const isAuthenticated = useAuthStore((s) => s.isAuthenticated);
  const hasPermission = useAuthStore((s) => s.hasPermission);

  return {
    accessToken,
    user,
    setSession,
    logout,
    isAuthenticated: isAuthenticated(),
    hasPermission,
    isGlobalAdmin: user?.isGlobalAdmin ?? false,
  };
}
