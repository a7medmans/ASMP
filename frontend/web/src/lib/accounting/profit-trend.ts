import type { DailyProfitTrendPoint } from "@/lib/api/accounting";

/** يملأ كل أيام الفترة (يوم بصفر إن لم يُرجعها الخادم) */
export function normalizeProfitTrendPoints(
  points: DailyProfitTrendPoint[] | undefined,
  from: string,
  to: string,
): DailyProfitTrendPoint[] {
  const start = parseIso(from);
  const end = parseIso(to);
  if (!start || !end || end < start) return points ?? [];

  const map = new Map<string, DailyProfitTrendPoint>();
  for (const p of points ?? []) {
    map.set(p.date, p);
  }

  const out: DailyProfitTrendPoint[] = [];
  for (let d = start; d <= end; d = addDays(d, 1)) {
    const iso = formatIso(d);
    const hit = map.get(iso);
    out.push(
      hit ?? {
        date: iso,
        revenue: 0,
        expenses: 0,
        netProfit: 0,
      },
    );
  }
  return out;
}

export function profitTrendHasActivity(points: DailyProfitTrendPoint[]): boolean {
  return points.some((p) => p.revenue !== 0 || p.expenses !== 0 || p.netProfit !== 0);
}

function parseIso(iso: string): Date | null {
  const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(iso);
  if (!m) return null;
  return new Date(Number(m[1]), Number(m[2]) - 1, Number(m[3]));
}

function formatIso(d: Date): string {
  const y = d.getFullYear();
  const mo = String(d.getMonth() + 1).padStart(2, "0");
  const day = String(d.getDate()).padStart(2, "0");
  return `${y}-${mo}-${day}`;
}

function addDays(d: Date, delta: number): Date {
  const next = new Date(d);
  next.setDate(next.getDate() + delta);
  return next;
}
