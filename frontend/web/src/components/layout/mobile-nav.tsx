"use client";

import { Sheet, SheetContent, SheetTitle } from "@/components/ui/sheet";
import { NavContent } from "./nav-content";
import { useUiStore } from "@/store/ui-store";

export function MobileNav() {
  const open = useUiStore((s) => s.mobileNavOpen);
  const setOpen = useUiStore((s) => s.setMobileNavOpen);

  return (
    <Sheet open={open} onOpenChange={setOpen}>
      <SheetContent side="left" className="w-72 p-0">
        <SheetTitle className="sr-only">القائمة الرئيسية</SheetTitle>
        <NavContent onNavigate={() => setOpen(false)} />
      </SheetContent>
    </Sheet>
  );
}
