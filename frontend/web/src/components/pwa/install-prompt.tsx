"use client";

import { useEffect, useState } from "react";
import { Download, X } from "lucide-react";
import { Button } from "@/components/ui/button";
import { siteConfig } from "@/config/site";

type BeforeInstallPromptEvent = Event & {
  prompt: () => Promise<void>;
  userChoice: Promise<{ outcome: "accepted" | "dismissed" }>;
};

const DISMISS_KEY = "asmp-pwa-install-dismissed";

export function InstallPrompt() {
  const [deferred, setDeferred] = useState<BeforeInstallPromptEvent | null>(null);
  const [visible, setVisible] = useState(false);
  const [updateAvailable, setUpdateAvailable] = useState(false);

  useEffect(() => {
    if (typeof window === "undefined") return;
    if (window.matchMedia("(display-mode: standalone)").matches) return;
    if (localStorage.getItem(DISMISS_KEY)) return;

    const onBip = (e: Event) => {
      e.preventDefault();
      setDeferred(e as BeforeInstallPromptEvent);
      setVisible(true);
    };

    const onUpdate = () => setUpdateAvailable(true);

    window.addEventListener("beforeinstallprompt", onBip);
    window.addEventListener("pwa-update-available", onUpdate);
    return () => {
      window.removeEventListener("beforeinstallprompt", onBip);
      window.removeEventListener("pwa-update-available", onUpdate);
    };
  }, []);

  const install = async () => {
    if (!deferred) return;
    await deferred.prompt();
    const { outcome } = await deferred.userChoice;
    if (outcome === "accepted") setVisible(false);
    setDeferred(null);
  };

  const dismiss = () => {
    localStorage.setItem(DISMISS_KEY, "1");
    setVisible(false);
  };

  const reload = () => {
    navigator.serviceWorker?.getRegistration().then((r) => r?.waiting?.postMessage({ type: "SKIP_WAITING" }));
    window.location.reload();
  };

  if (updateAvailable) {
    return (
      <div className="fixed bottom-20 lg:bottom-4 inset-x-4 z-[85] mx-auto max-w-md rounded-lg border bg-card p-4 shadow-lg safe-bottom">
        <p className="text-sm font-medium mb-2">تحديث جديد متاح</p>
        <Button size="sm" onClick={reload} className="w-full">
          تحديث التطبيق
        </Button>
      </div>
    );
  }

  if (!visible || !deferred) return null;

  return (
    <div className="fixed bottom-20 lg:bottom-4 inset-x-4 z-[85] mx-auto max-w-md rounded-lg border bg-card p-4 shadow-lg safe-bottom">
      <div className="flex items-start justify-between gap-2 mb-3">
        <div>
          <p className="font-semibold">تثبيت {siteConfig.name}</p>
          <p className="text-xs text-muted-foreground mt-1">وصول أسرع من الشاشة الرئيسية مع دعم عدم الاتصال</p>
        </div>
        <button type="button" onClick={dismiss} className="p-1 text-muted-foreground" aria-label="إغلاق">
          <X className="size-4" />
        </button>
      </div>
      <Button size="sm" onClick={install} className="w-full">
        <Download className="size-4 ml-2" />
        تثبيت التطبيق
      </Button>
    </div>
  );
}
