import { cn } from "@/lib/utils";

type StatsGridProps = {
  children: React.ReactNode;
  columns?: 2 | 3 | 4 | 5;
  className?: string;
};

const colClasses = {
  2: "sm:grid-cols-2",
  3: "sm:grid-cols-2 lg:grid-cols-3",
  4: "sm:grid-cols-2 lg:grid-cols-4",
  5: "sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-5",
};

export function StatsGrid({ children, columns = 4, className }: StatsGridProps) {
  return (
    <div className={cn("grid grid-cols-1 gap-4", colClasses[columns], className)}>
      {children}
    </div>
  );
}

type WidgetGridProps = {
  children: React.ReactNode;
  className?: string;
};

export function WidgetGrid({ children, className }: WidgetGridProps) {
  return (
    <div className={cn("grid grid-cols-1 lg:grid-cols-2 gap-4", className)}>
      {children}
    </div>
  );
}
