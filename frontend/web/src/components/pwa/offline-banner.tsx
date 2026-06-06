"use client";

import { useEffect, useState } from "react";
import { WifiOff } from "lucide-react";

export function OfflineBanner() {
  const [offline, setOffline] = useState(false);

  useEffect(() => {
    setOffline(!navigator.onLine);
    const on = () => setOffline(false);
    const off = () => setOffline(true);
    window.addEventListener("online", on);
    window.addEventListener("offline", off);
    return () => {
      window.removeEventListener("online", on);
      window.removeEventListener("offline", off);
    };
  }, []);

  if (!offline) return null;

  return (
    <div
      className="fixed top-0 inset-x-0 z-[90] bg-amber-600 text-white text-sm py-2 px-4 text-center safe-top flex items-center justify-center gap-2"
      role="alert"
    >
      <WifiOff className="size-4 shrink-0" />
      <span>وضع عدم الاتصال — بعض الميزات غير متاحة</span>
    </div>
  );
}
