"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { Wrench } from "lucide-react";
import { cn } from "@/lib/utils";
import { filterNavigation, navigation } from "@/config/navigation";
import { siteConfig } from "@/config/site";
import { usePermissions } from "@/hooks/use-permissions";

type NavContentProps = {
  onNavigate?: () => void;
  className?: string;
};

export function NavContent({ onNavigate, className }: NavContentProps) {
  const pathname = usePathname();
  const { hasPermission } = usePermissions();
  const groups = filterNavigation(navigation, hasPermission);

  return (
    <div className={cn("flex flex-col h-full", className)}>
      <div className="h-16 flex items-center gap-3 px-6 border-b shrink-0">
        <div className="p-2 rounded-lg bg-primary text-primary-foreground">
          <Wrench className="size-5" />
        </div>
        <div>
          <p className="font-bold leading-tight">{siteConfig.name}</p>
          <p className="text-xs text-muted-foreground leading-tight">إدارة مراكز الخدمة</p>
        </div>
      </div>

      <nav className="flex-1 overflow-y-auto px-3 py-4 space-y-6">
        {groups.map((group) => (
          <div key={group.group}>
            <h3 className="px-3 mb-2 text-xs font-semibold text-muted-foreground uppercase tracking-wider">
              {group.group}
            </h3>
            <ul className="space-y-1">
              {group.items.map((item) => {
                const active = pathname === item.href || pathname.startsWith(`${item.href}/`);
                const Icon = item.icon;

                if (item.disabled) {
                  return (
                    <li key={item.href}>
                      <span className="flex items-center gap-3 rounded-lg px-3 py-2 text-sm text-muted-foreground/60 cursor-not-allowed">
                        <Icon className="size-4" />
                        {item.label}
                        <span className="ms-auto text-[10px] bg-muted px-1.5 py-0.5 rounded">قريباً</span>
                      </span>
                    </li>
                  );
                }

                return (
                  <li key={item.href}>
                    <Link
                      href={item.href}
                      onClick={onNavigate}
                      className={cn(
                        "flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors",
                        active
                          ? "bg-primary text-primary-foreground"
                          : "text-foreground/80 hover:bg-accent hover:text-foreground",
                      )}
                    >
                      <Icon className="size-4" />
                      {item.label}
                    </Link>
                  </li>
                );
              })}
            </ul>
          </div>
        ))}
      </nav>

      <div className="p-4 border-t text-xs text-muted-foreground shrink-0">
        <p>الإصدار {siteConfig.version}</p>
      </div>
    </div>
  );
}
