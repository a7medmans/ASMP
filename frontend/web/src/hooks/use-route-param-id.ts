"use client";

import { useMemo } from "react";
import { useParams, usePathname } from "next/navigation";
import { parseRouteNumericId } from "@/lib/routing/parse-route-id";

/** Resolves a numeric entity id from dynamic route params (with pathname fallback). */
export function useRouteParamId(paramName = "id", segment?: string): number {
  const params = useParams();
  const pathname = usePathname();

  return useMemo(() => {
    const fromParams = params[paramName];
    const raw =
      fromParams != null
        ? Array.isArray(fromParams)
          ? fromParams[0]
          : String(fromParams)
        : undefined;
    return segment ? parseRouteNumericId(raw, pathname, segment) : parseRouteNumericId(raw, null, "");
  }, [params, paramName, pathname, segment]);
}
