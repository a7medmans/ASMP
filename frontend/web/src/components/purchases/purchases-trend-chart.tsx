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

export type PurchasesTrendPoint = {
  date: string;
  purchases: number;
  paid: number;
  invoiceCount: number;
};

type Props = {
  data: PurchasesTrendPoint[];
  onDayClick?: (date: string) => void;
};

export function PurchasesTrendChart({ data, onDayClick }: Props) {
  const [activeIndex, setActiveIndex] = useState<number | null>(null);
  const [showPaid, setShowPaid] = useState(true);

  const width = TREND_CHART_WIDTH;

  const maxValue = useMemo(
    () => Math.max(...data.flatMap((d) => [d.purchases, showPaid ? d.paid : 0]), 1),
    [data, showPaid],
  );

  const purchasesPath = useMemo(
    () => buildTrendAreaPath(
      data.map((d) => d.purchases),
      width,
      TREND_CHART_HEIGHT,
      maxValue,
    ),
    [data, maxValue],
  );

  const paidPath = useMemo(
    () => buildTrendLinePath(
      data.map((d) => d.paid),
      width,
      TREND_CHART_HEIGHT,
      maxValue,
    ),
    [data, maxValue],
  );

  const summary = useMemo(() => {
    if (!data.length) return null;
    const peak = data.reduce((best, row) => (row.purchases > best.purchases ? row : best), data[0]!);
    const totalPurchases = data.reduce((s, d) => s + d.purchases, 0);
    return { peak, avg: totalPurchases / data.length };
  }, [data]);

  const labelStep = trendLabelStep(data.length);
  const active = activeIndex != null ? data[activeIndex] : null;
  const activeCoords =
    activeIndex != null && active
      ? trendPointCoords(activeIndex, data.length, width, TREND_CHART_HEIGHT, active.purchases, maxValue)
      : null;

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            className={cn(
              "inline-flex items-center gap-2 rounded-full border px-3 py-1 text-xs font-medium transition-colors",
              "border-blue-200 bg-blue-50 text-blue-700 dark:border-blue-900 dark:bg-blue-950/40 dark:text-blue-300",
            )}
          >
            <span className="size-2.5 rounded-full bg-blue-500" />
            المشتريات
          </button>
          <button
            type="button"
            onClick={() => setShowPaid((v) => !v)}
            className={cn(
              "inline-flex items-center gap-2 rounded-full border px-3 py-1 text-xs font-medium transition-colors",
              showPaid
                ? "border-emerald-200 bg-emerald-50 text-emerald-700 dark:border-emerald-900 dark:bg-emerald-950/40 dark:text-emerald-300"
                : "border-muted bg-muted/40 text-muted-foreground",
            )}
          >
            <span className={cn("size-2.5 rounded-full", showPaid ? "bg-emerald-500" : "bg-muted-foreground/40")} />
            المدفوع
          </button>
        </div>

        {summary && (
          <div className="flex flex-wrap gap-4 text-xs text-muted-foreground">
            <span>
              أعلى يوم:{" "}
              <strong className="text-foreground">{formatTrendFullDate(summary.peak.date)}</strong>{" "}
              ({formatCurrency(summary.peak.purchases)})
            </span>
            <span>
              متوسط يومي: <strong className="text-foreground">{formatCurrency(summary.avg)}</strong>
            </span>
          </div>
        )}
      </div>

      <div className="relative rounded-xl border bg-gradient-to-b from-muted/20 to-transparent p-3 sm:p-4">
        {active && activeCoords && (
          <div
            className="pointer-events-none absolute z-20 min-w-[180px] rounded-lg border bg-popover px-3 py-2 text-xs shadow-lg"
            style={{
              left: `clamp(0.5rem, ${(activeCoords.x / width) * 100}%, calc(100% - 12rem))`,
              top: "0.5rem",
            }}
          >
            <p className="font-semibold text-sm mb-1.5">{formatTrendFullDate(active.date)}</p>
            <div className="space-y-1">
              <div className="flex justify-between gap-4">
                <span className="text-muted-foreground">المشتريات</span>
                <span className="font-medium tabular-nums">{formatCurrency(active.purchases)}</span>
              </div>
              <div className="flex justify-between gap-4">
                <span className="text-muted-foreground">المدفوع</span>
                <span className="font-medium tabular-nums text-emerald-600 dark:text-emerald-400">
                  {formatCurrency(active.paid)}
                </span>
              </div>
              <div className="flex justify-between gap-4">
                <span className="text-muted-foreground">متبقي</span>
                <span className="font-medium tabular-nums">{formatCurrency(active.purchases - active.paid)}</span>
              </div>
              <div className="flex justify-between gap-4 pt-1 border-t">
                <span className="text-muted-foreground">فواتير</span>
                <span className="font-medium tabular-nums">{active.invoiceCount}</span>
              </div>
            </div>
          </div>
        )}

        <svg
          viewBox={`0 0 ${width} ${TREND_CHART_HEIGHT}`}
          className="w-full h-auto select-none"
          role="img"
          aria-label="رسم اتجاه المشتريات اليومي"
        >
          <defs>
            <linearGradient id="purchasesAreaFill" x1="0" y1="0" x2="0" y2="1">
              <stop offset="0%" stopColor="rgb(59 130 246)" stopOpacity="0.35" />
              <stop offset="100%" stopColor="rgb(59 130 246)" stopOpacity="0.03" />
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

          <path d={purchasesPath} fill="url(#purchasesAreaFill)" />
          <path
            d={buildTrendLinePath(
              data.map((d) => d.purchases),
              width,
              TREND_CHART_HEIGHT,
              maxValue,
            )}
            fill="none"
            className="stroke-blue-500"
            strokeWidth={2.5}
            strokeLinejoin="round"
            strokeLinecap="round"
          />

          {showPaid && (
            <path
              d={paidPath}
              fill="none"
              className="stroke-emerald-500"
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
                className="stroke-blue-400/50"
                strokeWidth={1}
              />
              <circle cx={activeCoords.x} cy={activeCoords.y} r={5} className="fill-blue-500 stroke-background" strokeWidth={2} />
              {showPaid && (
                <circle
                  cx={activeCoords.x}
                  cy={trendPointCoords(activeIndex!, data.length, width, TREND_CHART_HEIGHT, active.paid, maxValue).y}
                  r={4}
                  className="fill-emerald-500 stroke-background"
                  strokeWidth={2}
                />
              )}
            </>
          )}

          {data.map((row, i) => {
            const coords = trendPointCoords(i, data.length, width, TREND_CHART_HEIGHT, row.purchases, maxValue);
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
            const coords = trendPointCoords(i, data.length, width, TREND_CHART_HEIGHT, row.purchases, maxValue);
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
