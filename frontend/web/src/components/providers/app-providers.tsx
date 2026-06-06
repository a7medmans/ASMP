"use client";

import { QueryClientProvider } from "@tanstack/react-query";
import { ReactQueryDevtools } from "@tanstack/react-query-devtools";
import { useState } from "react";
import { createQueryClient } from "@/lib/query/client";
import { ThemeProvider } from "./theme-provider";
import { PwaProvider } from "@/components/pwa/pwa-provider";
import { PwaUpdateReload } from "@/components/pwa/pwa-update-reload";

export function AppProviders({ children }: { children: React.ReactNode }) {
  const [queryClient] = useState(() => createQueryClient());

  return (
    <ThemeProvider>
      <PwaProvider>
        <PwaUpdateReload />
        <QueryClientProvider client={queryClient}>
          {children}
        {process.env.NODE_ENV === "development" && (
          <ReactQueryDevtools initialIsOpen={false} buttonPosition="bottom-left" />
        )}
        </QueryClientProvider>
      </PwaProvider>
    </ThemeProvider>
  );
}
