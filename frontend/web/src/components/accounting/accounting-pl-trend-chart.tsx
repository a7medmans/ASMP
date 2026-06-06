"use client";

import { useMemo, useState } from "react";
import type { DailyProfitTrendPoint } from "@/lib/api/accounting";
import {
  TREND_CHART_HEIGHT,
  TREND_CHART_PADDING,
  TREND_CHART_WIDTH,
  buildTrendAreaPath,
  formatTrendAxisDate,
  formatTrendFullDate,
  trendLabelStep,
  trendPointCoords,
} from "@/lib/charts/trend-chart-geometry";
import { cn, formatCurrency } from "@/lib/utils";

type Props = {
  points: DailyProfitTrendPoint[];
  loading?: boolean;
  errorMessage?: string | null;
  hasActivity?: boolean;
};

export function AccountingPlTrendChart({ points, loading, errorMessage, hasActivity = true }: Props) {
  const [activeIndex, setActiveIndex] = useState<number | null>(null);
  const width = TREND_CHART_WIDTH;

  const values = useMemo(() => points.map((p) => p.netProfit), [points]);
  const chartMax = useMemo(() => {
    const min = Math.min(...values, 0);
    const max = Math.max(...values, 0);
    if (min < 0) return Math.max(Math.abs(min), max, 1);
    return Math.max(max, 1);
  }, [values]);

  const areaPath = useMemo(
    () => buildTrendAreaPath(values.map((v) => Math.max(0, v)), width, TREND_CHART_HEIGHT, chartMax),
    [values, chartMax],
  );

  const active = activeIndex !== null ? points[activeIndex] : points[points.length - 1];

  if (loading) {
    return <p className="text-sm text-muted-foreground py-6 text-center">جاري تحميل اتجاه الأرباح اليومي…</p>;
  }

  if (errorMessage) {
    return (
      <p className="text-sm text-rose-600 py-6 text-center">
        {errorMessage}
      </p>
    );
  }

  if (!points.length) {
    return <p className="text-sm text-muted-foreground py-6 text-center">لا توجد حركة يومية في الفترة المحددة</p>;
  }

  const labelStep = trendLabelStep(points.length);

  return (
    <div className="space-y-3">
      {active && (
        <div className="flex flex-wrap gap-4 text-sm rounded-lg border bg-muted/30 px-3 py-2">
          <span className="font-medium">{formatTrendFullDate(active.date)}</span>
          <span className="text-emerald-600 tabular-nums">إيراد: {formatCurrency(active.revenue)}</span>
          <span className="text-rose-600 tabular-nums">مصروف: {formatCurrency(active.expenses)}</span>
          <span
            className={cn(
              "font-semibold tabular-nums",
              active.netProfit >= 0 ? "text-emerald-700" : "text-rose-700",
            )}
          >
            صافي: {formatCurrency(active.netProfit)}
          </span>
        </div>
      )}

      <div className="overflow-x-auto">
        <svg
          viewBox={`0 0 ${width} ${TREND_CHART_HEIGHT}`}
          className="w-full min-w-[480px] max-h-[240px]"
          role="img"
          aria-label="اتجاه صافي الربح اليومي"
        >
          <path d={areaPath} className="fill-emerald-500/15" />
          {points.map((p, i) => {
            const { x, y } = trendPointCoords(i, points.length, width, TREND_CHART_HEIGHT, Math.max(0, p.netProfit), chartMax);
            const isActive = activeIndex === i;
            return (
              <g key={p.date}>
                <circle
                  cx={x}
                  cy={y}
                  r={isActive ? 5 : 3}
                  className={cn("fill-emerald-600 cursor-pointer", isActive && "stroke-2 stroke-emerald-800")}
                  onMouseEnter={() => setActiveIndex(i)}
                  onFocus={() => setActiveIndex(i)}
                  tabIndex={0}
                />
                {i % labelStep === 0 || i === points.length - 1 ? (
                  <text
                    x={x}
                    y={TREND_CHART_HEIGHT - 6}
                    textAnchor="middle"
                    className="fill-muted-foreground text-[10px]"
                  >
                    {formatTrendAxisDate(p.date)}
                  </text>
                ) : null}
              </g>
            );
          })}
          <line
            x1={TREND_CHART_PADDING.left}
            x2={width - TREND_CHART_PADDING.right}
            y1={TREND_CHART_PADDING.top + (TREND_CHART_HEIGHT - TREND_CHART_PADDING.top - TREND_CHART_PADDING.bottom)}
            y2={TREND_CHART_PADDING.top + (TREND_CHART_HEIGHT - TREND_CHART_PADDING.top - TREND_CHART_PADDING.bottom)}
            className="stroke-border"
            strokeWidth={1}
          />
        </svg>
      </div>
      <p className="text-xs text-muted-foreground text-center">
        صافي الربح اليومي من القيود المرحّلة (إيرادات − مصروفات وتكلفة)
        {!hasActivity ? " · لا حركة مرحّلة في هذه الفترة" : ""}
      </p>
    </div>
  );
}
