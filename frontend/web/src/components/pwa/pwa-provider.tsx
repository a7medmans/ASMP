"use client";

import { useEffect, useState } from "react";
import { AppSplash } from "./app-splash";
import { OfflineBanner } from "./offline-banner";
import { InstallPrompt } from "./install-prompt";

export function PwaProvider({ children }: { children: React.ReactNode }) {
  const [splashDone, setSplashDone] = useState(false);

  useEffect(() => {
    if (typeof window === "undefined" || !("serviceWorker" in navigator)) {
      setSplashDone(true);
      return;
    }

    navigator.serviceWorker
      .register("/sw.js", { scope: "/", updateViaCache: "none" })
      .then((reg) => {
        reg.addEventListener("updatefound", () => {
          const worker = reg.installing;
          if (!worker) return;
          worker.addEventListener("statechange", () => {
            if (worker.state === "installed" && navigator.serviceWorker.controller) {
              window.dispatchEvent(new CustomEvent("pwa-update-available"));
            }
          });
        });
      })
      .catch(() => {});

    const t = window.setTimeout(() => setSplashDone(true), 600);
    return () => window.clearTimeout(t);
  }, []);

  return (
    <>
      {!splashDone && <AppSplash />}
      <OfflineBanner />
      <InstallPrompt />
      {children}
    </>
  );
}
