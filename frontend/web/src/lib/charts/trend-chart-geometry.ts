export const TREND_CHART_HEIGHT = 220;
export const TREND_CHART_PADDING = { top: 20, right: 8, bottom: 36, left: 8 };
export const TREND_CHART_WIDTH = 720;

export function formatTrendAxisDate(iso: string): string {
  const [, month, day] = iso.split("-");
  return `${Number(day)}/${Number(month)}`;
}

export function formatTrendFullDate(iso: string): string {
  try {
    return new Date(iso + "T12:00:00").toLocaleDateString("ar-SA", {
      weekday: "short",
      day: "numeric",
      month: "short",
    });
  } catch {
    return iso;
  }
}

export function buildTrendAreaPath(
  values: number[],
  width: number,
  height: number,
  max: number,
): string {
  if (values.length === 0) return "";
  const innerW = width - TREND_CHART_PADDING.left - TREND_CHART_PADDING.right;
  const innerH = height - TREND_CHART_PADDING.top - TREND_CHART_PADDING.bottom;
  const step = values.length > 1 ? innerW / (values.length - 1) : 0;

  const points = values.map((v, i) => {
    const x = TREND_CHART_PADDING.left + (values.length > 1 ? i * step : innerW / 2);
    const y = TREND_CHART_PADDING.top + innerH - (v / max) * innerH;
    return { x, y };
  });

  const line = points.map((p, i) => `${i === 0 ? "M" : "L"} ${p.x} ${p.y}`).join(" ");
  const baseY = TREND_CHART_PADDING.top + innerH;
  const first = points[0]!;
  const last = points[points.length - 1]!;
  return `${line} L ${last.x} ${baseY} L ${first.x} ${baseY} Z`;
}

export function buildTrendLinePath(values: number[], width: number, height: number, max: number): string {
  if (values.length === 0) return "";
  const innerW = width - TREND_CHART_PADDING.left - TREND_CHART_PADDING.right;
  const innerH = height - TREND_CHART_PADDING.top - TREND_CHART_PADDING.bottom;
  const step = values.length > 1 ? innerW / (values.length - 1) : 0;

  return values
    .map((v, i) => {
      const x = TREND_CHART_PADDING.left + (values.length > 1 ? i * step : innerW / 2);
      const y = TREND_CHART_PADDING.top + innerH - (v / max) * innerH;
      return `${i === 0 ? "M" : "L"} ${x} ${y}`;
    })
    .join(" ");
}

export function trendPointCoords(
  index: number,
  count: number,
  width: number,
  height: number,
  value: number,
  max: number,
) {
  const innerW = width - TREND_CHART_PADDING.left - TREND_CHART_PADDING.right;
  const innerH = height - TREND_CHART_PADDING.top - TREND_CHART_PADDING.bottom;
  const step = count > 1 ? innerW / (count - 1) : 0;
  const x = TREND_CHART_PADDING.left + (count > 1 ? index * step : innerW / 2);
  const y = TREND_CHART_PADDING.top + innerH - (value / max) * innerH;
  return { x, y };
}

export function trendLabelStep(count: number): number {
  if (count <= 7) return 1;
  if (count <= 14) return 2;
  return Math.ceil(count / 6);
}
