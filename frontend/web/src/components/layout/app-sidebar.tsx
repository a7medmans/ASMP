"use client";

import { NavContent } from "./nav-content";

export function AppSidebar() {
  return (
    <aside className="hidden lg:flex flex-col w-64 border-s bg-card shrink-0">
      <NavContent />
    </aside>
  );
}
