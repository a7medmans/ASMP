"use client";

import { usePathname } from "next/navigation";
import { AppSidebar } from "@/components/layout/app-sidebar";
import { AppHeader } from "@/components/layout/app-header";
import { AuthGate } from "@/components/layout/auth-gate";
import { MobileNav } from "@/components/layout/mobile-nav";

export default function AppLayout({ children }: { children: React.ReactNode }) {
  const pathname = usePathname();
  const isPos = pathname.startsWith("/pos");

  if (isPos) {
    return <AuthGate>{children}</AuthGate>;
  }

  return (
    <AuthGate>
      <div className="min-h-screen flex bg-muted/30">
        <AppSidebar />
        <MobileNav />
        <div className="flex-1 flex flex-col min-w-0">
          <AppHeader />
          <main className="flex-1 overflow-y-auto overflow-x-hidden p-4 pb-20 lg:p-6 lg:pb-6 max-w-[100vw]">{children}</main>
        </div>
      </div>
    </AuthGate>
  );
}
