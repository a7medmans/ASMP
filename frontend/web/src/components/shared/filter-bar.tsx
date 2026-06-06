"use client";

import { cn } from "@/lib/utils";

type FilterBarProps = {
  children: React.ReactNode;
  className?: string;
};

export function FilterBar({ children, className }: FilterBarProps) {
  return (
    <div
      className={cn(
        "flex flex-col gap-3 sm:flex-row sm:flex-wrap sm:items-center sm:justify-between",
        className,
      )}
      role="search"
    >
      {children}
    </div>
  );
}

type FilterGroupProps = {
  children: React.ReactNode;
  className?: string;
};

export function FilterGroup({ children, className }: FilterGroupProps) {
  return (
    <div className={cn("flex flex-col gap-2 sm:flex-row sm:items-center sm:gap-3", className)}>
      {children}
    </div>
  );
}
