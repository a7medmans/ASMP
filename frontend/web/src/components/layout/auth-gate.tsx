"use client";

import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { authApi } from "@/lib/api/auth";
import { clearSessionCookie, setSessionCookie } from "@/lib/auth/session-cookie";
import { useAuthStoreHydrated } from "@/hooks/use-auth-store-hydrated";
import { useAuthStore } from "@/store/auth-store";
import { PageLoader } from "@/components/common/page-loader";

type GateStatus = "loading" | "ready" | "redirecting";

function hasValidRefreshToken(): boolean {
  const { refreshToken, refreshTokenExpiresAt } = useAuthStore.getState();
  if (!refreshToken) return false;
  if (!refreshTokenExpiresAt) return true;
  return new Date(refreshTokenExpiresAt).getTime() > Date.now();
}

export function AuthGate({ children }: { children: React.ReactNode }) {
  const router = useRouter();
  const storeHydrated = useAuthStoreHydrated();
  const [status, setStatus] = useState<GateStatus>("loading");

  useEffect(() => {
    if (!storeHydrated) return;

    let cancelled = false;

    async function resolveSession() {
      if (useAuthStore.getState().isAuthenticated()) {
        setSessionCookie();
        if (!cancelled) setStatus("ready");
        return;
      }

      if (hasValidRefreshToken()) {
        try {
          const { refreshToken, setSession } = useAuthStore.getState();
          const data = await authApi.refresh({ refreshToken: refreshToken! });
          setSession(
            data.accessToken,
            data.refreshToken,
            data.user,
            data.accessTokenExpiresAt,
            data.refreshTokenExpiresAt,
          );
          if (!cancelled) setStatus("ready");
          return;
        } catch {
          useAuthStore.getState().logout();
        }
      } else {
        useAuthStore.getState().logout();
      }

      clearSessionCookie();
      if (!cancelled) {
        setStatus("redirecting");
        router.replace("/login");
      }
    }

    void resolveSession();

    return () => {
      cancelled = true;
    };
  }, [storeHydrated, router]);

  if (!storeHydrated || status === "loading" || status === "redirecting") {
    return <PageLoader label="جارٍ التحقق من الجلسة..." />;
  }

  return <>{children}</>;
}
