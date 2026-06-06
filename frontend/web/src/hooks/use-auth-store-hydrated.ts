"use client";

import { useEffect, useState } from "react";
import { useAuthStore } from "@/store/auth-store";

/** Waits for zustand persist rehydration (client-only; safe for SSR). */
export function useAuthStoreHydrated() {
  const [hydrated, setHydrated] = useState(false);

  useEffect(() => {
    const persistApi = useAuthStore.persist;
    if (!persistApi) {
      setHydrated(true);
      return;
    }
    if (persistApi.hasHydrated()) {
      setHydrated(true);
      return;
    }
    return persistApi.onFinishHydration(() => setHydrated(true));
  }, []);

  return hydrated;
}
