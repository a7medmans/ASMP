import type { LucideIcon } from "lucide-react";
import { TrendingDown, TrendingUp } from "lucide-react";
import { Card, CardContent } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { cn } from "@/lib/utils";

type KpiCardProps = {
  title: string;
  value: string | number;
  icon: LucideIcon;
  loading?: boolean;
  subtitle?: string;
  trend?: {
    value: number;
    label?: string;
  };
  accent?: "blue" | "emerald" | "amber" | "violet" | "rose" | "slate";
  className?: string;
};

const accentStyles = {
  blue: "bg-blue-500/10 text-blue-600 dark:text-blue-400",
  emerald: "bg-emerald-500/10 text-emerald-600 dark:text-emerald-400",
  amber: "bg-amber-500/10 text-amber-600 dark:text-amber-400",
  violet: "bg-violet-500/10 text-violet-600 dark:text-violet-400",
  rose: "bg-rose-500/10 text-rose-600 dark:text-rose-400",
  slate: "bg-muted text-muted-foreground",
};

export function KpiCard({
  title,
  value,
  icon: Icon,
  loading,
  subtitle,
  trend,
  accent = "blue",
  className,
}: KpiCardProps) {
  const isPositive = trend && trend.value >= 0;

  return (
    <Card className={cn("overflow-hidden", className)}>
      <CardContent className="p-5">
        <div className="flex items-start justify-between gap-3">
          <div className="flex-1 min-w-0 space-y-2">
            <p className="text-sm font-medium text-muted-foreground truncate">{title}</p>
            {loading ? (
              <Skeleton className="h-8 w-24" />
            ) : (
              <p className="text-2xl font-bold tracking-tight truncate tabular-nums">{value}</p>
            )}
            {subtitle && !loading && (
              <p className="text-xs text-muted-foreground truncate">{subtitle}</p>
            )}
            {trend && !loading && (
              <div
                className={cn(
                  "flex items-center gap-1 text-xs font-medium",
                  isPositive ? "text-emerald-600" : "text-rose-600",
                )}
              >
                {isPositive ? (
                  <TrendingUp className="size-3.5" aria-hidden />
                ) : (
                  <TrendingDown className="size-3.5" aria-hidden />
                )}
                <span>{Math.abs(trend.value)}%</span>
                {trend.label && <span className="text-muted-foreground font-normal">{trend.label}</span>}
              </div>
            )}
          </div>
          <div className={cn("p-2.5 rounded-xl shrink-0", accentStyles[accent])}>
            <Icon className="size-5" aria-hidden />
          </div>
        </div>
      </CardContent>
    </Card>
  );
}
