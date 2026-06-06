"use client";

import { useMemo, useState } from "react";
import { MousePointerClick } from "lucide-react";
import { cn, formatCurrency } from "@/lib/utils";
import {
  TREND_CHART_HEIGHT,
  TREND_CHART_PADDING,
  TREND_CHART_WIDTH,
  buildTrendAreaPath,
  buildTrendLinePath,
  formatTrendAxisDate,
  formatTrendFullDate,
  trendLabelStep,
  trendPointCoords,
} from "@/lib/charts/trend-chart-geometry";
import { estimateSalesGrossProfit, salesRevenueExTax } from "@/lib/sales/sales-profit-display";

export type SalesTrendPoint = {
  date: string;
  grossSales: number;
  netSales: number;
  taxTotal: number;
  returnsTotal: number;
  invoiceCount: number;
  posCount: number;
  cogsTotal: number;
};

type MetricMode = "net" | "gross";

type Props = {
  data: SalesTrendPoint[];
  onDayClick?: (date: string) => void;
};

function primaryValue(row: SalesTrendPoint, mode: MetricMode): number {
  return mode === "net" ? row.netSales : row.grossSales;
}

function returnRate(net: number, returns: number): number {
  if (net <= 0) return returns > 0 ? 100 : 0;
  return Math.min(100, (returns / net) * 100);
}

export function SalesTrendChart({ data, onDayClick }: Props) {
  const [activeIndex, setActiveIndex] = useState<number | null>(null);
  const [showReturns, setShowReturns] = useState(true);
  const [metricMode, setMetricMode] = useState<MetricMode>("net");

  const width = TREND_CHART_WIDTH;

  const seriesValues = useMemo(
    () => data.map((d) => primaryValue(d, metricMode)),
    [data, metricMode],
  );

  const maxValue = useMemo(
    () => Math.max(...data.flatMap((d, i) => [seriesValues[i]!, showReturns ? d.returnsTotal : 0]), 1),
    [data, seriesValues, showReturns],
  );

  const areaPath = useMemo(
    () => buildTrendAreaPath(seriesValues, width, TREND_CHART_HEIGHT, maxValue),
    [seriesValues, maxValue],
  );

  const returnsPath = useMemo(
    () => buildTrendLinePath(
      data.map((d) => d.returnsTotal),
      width,
      TREND_CHART_HEIGHT,
      maxValue,
    ),
    [data, maxValue],
  );

  const summary = useMemo(() => {
    if (!data.length) return null;
    const peak = data.reduce(
      (best, row) => (primaryValue(row, metricMode) > primaryValue(best, metricMode) ? row : best),
      data[0]!,
    );
    const total = data.reduce((s, d) => s + primaryValue(d, metricMode), 0);
    const transactions = data.reduce((s, d) => s + d.invoiceCount + d.posCount, 0);
    return { peak, avg: total / data.length, transactions };
  }, [data, metricMode]);

  const labelStep = trendLabelStep(data.length);
  const active = activeIndex != null ? data[activeIndex] : null;
  const activePrimary = active ? primaryValue(active, metricMode) : 0;
  const activeCoords =
    activeIndex != null && active
      ? trendPointCoords(activeIndex, data.length, width, TREND_CHART_HEIGHT, activePrimary, maxValue)
      : null;

  const metricLabel = metricMode === "net" ? "صافي المبيعات" : "إجمالي المبيعات";

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex flex-wrap items-center gap-2">
          <div className="inline-flex rounded-full border p-0.5 bg-muted/30">
            <button
              type="button"
              onClick={() => setMetricMode("net")}
              className={cn(
                "rounded-full px-3 py-1 text-xs font-medium transition-colors",
                metricMode === "net"
                  ? "bg-emerald-600 text-white shadow-sm"
                  : "text-muted-foreground hover:text-foreground",
              )}
            >
              صافي
            </button>
            <button
              type="button"
              onClick={() => setMetricMode("gross")}
              className={cn(
                "rounded-full px-3 py-1 text-xs font-medium transition-colors",
                metricMode === "gross"
                  ? "bg-emerald-600 text-white shadow-sm"
                  : "text-muted-foreground hover:text-foreground",
              )}
            >
              إجمالي
            </button>
          </div>

          <button
            type="button"
            className={cn(
              "inline-flex items-center gap-2 rounded-full border px-3 py-1 text-xs font-medium",
              "border-emerald-200 bg-emerald-50 text-emerald-700 dark:border-emerald-900 dark:bg-emerald-950/40 dark:text-emerald-300",
            )}
          >
            <span className="size-2.5 rounded-full bg-emerald-500" />
            {metricLabel}
          </button>

          <button
            type="button"
            onClick={() => setShowReturns((v) => !v)}
            className={cn(
              "inline-flex items-center gap-2 rounded-full border px-3 py-1 text-xs font-medium transition-colors",
              showReturns
                ? "border-amber-200 bg-amber-50 text-amber-800 dark:border-amber-900 dark:bg-amber-950/40 dark:text-amber-300"
                : "border-muted bg-muted/40 text-muted-foreground",
            )}
          >
            <span className={cn("size-2.5 rounded-full", showReturns ? "bg-amber-500" : "bg-muted-foreground/40")} />
            المرتجعات
          </button>
        </div>

        {summary && (
          <div className="flex flex-wrap gap-x-4 gap-y-1 text-xs text-muted-foreground">
            <span>
              أعلى يوم:{" "}
              <strong className="text-foreground">{formatTrendFullDate(summary.peak.date)}</strong>{" "}
              ({formatCurrency(primaryValue(summary.peak, metricMode))})
            </span>
            <span>
              متوسط يومي: <strong className="text-foreground">{formatCurrency(summary.avg)}</strong>
            </span>
            <span>
              عمليات: <strong className="text-foreground">{summary.transactions.toLocaleString()}</strong>
            </span>
          </div>
        )}
      </div>

      <div className="relative rounded-xl border bg-gradient-to-b from-emerald-500/[0.04] to-transparent p-3 sm:p-4">
        {active && activeCoords && (
          <div
            className="pointer-events-none absolute z-20 min-w-[200px] rounded-lg border bg-popover px-3 py-2 text-xs shadow-lg"
            style={{
              left: `clamp(0.5rem, ${(activeCoords.x / width) * 100}%, calc(100% - 13rem))`,
              top: "0.5rem",
            }}
          >
            <p className="font-semibold text-sm mb-1.5">{formatTrendFullDate(active.date)}</p>
            <div className="space-y-1">
              <div className="flex justify-between gap-4">
                <span className="text-muted-foreground">إجمالي</span>
                <span className="font-medium tabular-nums">{formatCurrency(active.grossSales)}</span>
              </div>
              <div className="flex justify-between gap-4">
                <span className="text-muted-foreground">صافي</span>
                <span className="font-medium tabular-nums text-emerald-600 dark:text-emerald-400">
                  {formatCurrency(active.netSales)}
                </span>
              </div>
              <div className="flex justify-between gap-4">
                <span className="text-muted-foreground">مرتجعات</span>
                <span className="font-medium tabular-nums text-amber-600 dark:text-amber-400">
                  {formatCurrency(active.returnsTotal)}
                </span>
              </div>
              <div className="flex justify-between gap-4">
                <span className="text-muted-foreground">نسبة المرتجع</span>
                <span className="font-medium tabular-nums">
                  {returnRate(active.netSales, active.returnsTotal).toFixed(1)}%
                </span>
              </div>
              <div className="flex justify-between gap-4">
                <span className="text-muted-foreground">إيراد (بدون ضريبة)</span>
                <span className="font-medium tabular-nums">{formatCurrency(salesRevenueExTax(active))}</span>
              </div>
              <div className="flex justify-between gap-4">
                <span className="text-muted-foreground">الضريبة</span>
                <span className="font-medium tabular-nums">{formatCurrency(active.taxTotal)}</span>
              </div>
              <div className="flex justify-between gap-4">
                <span className="text-muted-foreground">تكلفة البضاعة</span>
                <span className="font-medium tabular-nums">{formatCurrency(active.cogsTotal)}</span>
              </div>
              <div className="flex justify-between gap-4 pt-1 border-t">
                <span className="text-muted-foreground">ربح تقديري</span>
                <span className="font-medium tabular-nums text-emerald-600 dark:text-emerald-400">
                  {formatCurrency(estimateSalesGrossProfit(active))}
                </span>
              </div>
              <div className="flex justify-between gap-4">
                <span className="text-muted-foreground">فواتير / POS</span>
                <span className="font-medium tabular-nums">
                  {active.invoiceCount} / {active.posCount}
                </span>
              </div>
            </div>
          </div>
        )}

        <svg
          viewBox={`0 0 ${width} ${TREND_CHART_HEIGHT}`}
          className="w-full h-auto select-none"
          role="img"
          aria-label="رسم اتجاه المبيعات اليومي"
        >
          <defs>
            <linearGradient id="salesAreaFill" x1="0" y1="0" x2="0" y2="1">
              <stop offset="0%" stopColor="rgb(16 185 129)" stopOpacity="0.4" />
              <stop offset="100%" stopColor="rgb(16 185 129)" stopOpacity="0.04" />
            </linearGradient>
          </defs>

          {[0.25, 0.5, 0.75, 1].map((ratio) => {
            const y = TREND_CHART_PADDING.top + (TREND_CHART_HEIGHT - TREND_CHART_PADDING.top - TREND_CHART_PADDING.bottom) * (1 - ratio);
            return (
              <line
                key={ratio}
                x1={TREND_CHART_PADDING.left}
                x2={width - TREND_CHART_PADDING.right}
                y1={y}
                y2={y}
                className="stroke-border/60"
                strokeWidth={1}
                strokeDasharray="4 4"
              />
            );
          })}

          <path d={areaPath} fill="url(#salesAreaFill)" />
          <path
            d={buildTrendLinePath(seriesValues, width, TREND_CHART_HEIGHT, maxValue)}
            fill="none"
            className="stroke-emerald-500"
            strokeWidth={2.5}
            strokeLinejoin="round"
            strokeLinecap="round"
          />

          {showReturns && (
            <path
              d={returnsPath}
              fill="none"
              className="stroke-amber-500"
              strokeWidth={2}
              strokeDasharray="6 4"
              strokeLinejoin="round"
              strokeLinecap="round"
            />
          )}

          {activeCoords && active && (
            <>
              <line
                x1={activeCoords.x}
                x2={activeCoords.x}
                y1={TREND_CHART_PADDING.top}
                y2={TREND_CHART_HEIGHT - TREND_CHART_PADDING.bottom}
                className="stroke-emerald-400/50"
                strokeWidth={1}
              />
              <circle cx={activeCoords.x} cy={activeCoords.y} r={5} className="fill-emerald-500 stroke-background" strokeWidth={2} />
              {showReturns && (
                <circle
                  cx={activeCoords.x}
                  cy={trendPointCoords(activeIndex!, data.length, width, TREND_CHART_HEIGHT, active.returnsTotal, maxValue).y}
                  r={4}
                  className="fill-amber-500 stroke-background"
                  strokeWidth={2}
                />
              )}
            </>
          )}

          {data.map((row, i) => {
            const value = seriesValues[i]!;
            const coords = trendPointCoords(i, data.length, width, TREND_CHART_HEIGHT, value, maxValue);
            const hitW = Math.max(16, (width - TREND_CHART_PADDING.left - TREND_CHART_PADDING.right) / Math.max(data.length, 1));
            return (
              <rect
                key={row.date}
                x={coords.x - hitW / 2}
                y={TREND_CHART_PADDING.top}
                width={hitW}
                height={TREND_CHART_HEIGHT - TREND_CHART_PADDING.top - TREND_CHART_PADDING.bottom}
                fill="transparent"
                className={cn(onDayClick && "cursor-pointer")}
                onMouseEnter={() => setActiveIndex(i)}
                onMouseLeave={() => setActiveIndex(null)}
                onClick={() => onDayClick?.(row.date)}
              />
            );
          })}

          {data.map((row, i) => {
            if (i % labelStep !== 0 && i !== data.length - 1) return null;
            const coords = trendPointCoords(i, data.length, width, TREND_CHART_HEIGHT, seriesValues[i]!, maxValue);
            return (
              <text
                key={`label-${row.date}`}
                x={coords.x}
                y={TREND_CHART_HEIGHT - 10}
                textAnchor="middle"
                className="fill-muted-foreground text-[11px]"
              >
                {formatTrendAxisDate(row.date)}
              </text>
            );
          })}
        </svg>

        {onDayClick && (
          <p className="mt-2 flex items-center justify-center gap-1.5 text-[11px] text-muted-foreground">
            <MousePointerClick className="size-3.5" />
            مرّر على الرسم أو اضغط يوماً لعرض فواتير ذلك اليوم
          </p>
        )}
      </div>
    </div>
  );
}
