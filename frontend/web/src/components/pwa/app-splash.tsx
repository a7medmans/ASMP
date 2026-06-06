"use client";

import { siteConfig } from "@/config/site";

export function AppSplash() {
  return (
    <div
      className="fixed inset-0 z-[100] flex flex-col items-center justify-center bg-[#2563eb] text-white pwa-splash"
      role="status"
      aria-label="جاري التحميل"
    >
      <div className="relative size-24 mb-6 rounded-3xl bg-white/15 p-4 shadow-lg flex items-center justify-center">
        {/* eslint-disable-next-line @next/next/no-img-element */}
        <img src="/icons/icon.svg" alt="" width={80} height={80} className="size-20" />
      </div>
      <h1 className="text-2xl font-bold">{siteConfig.name}</h1>
      <p className="text-sm text-white/80 mt-1">{siteConfig.nameAr}</p>
      <div className="mt-8 h-1 w-32 rounded-full bg-white/20 overflow-hidden">
        <div className="h-full w-1/2 rounded-full bg-white animate-pulse" />
      </div>
    </div>
  );
}
