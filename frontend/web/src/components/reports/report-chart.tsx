"use client";

type BarItem = { label: string; value: number };

export function ReportBarChart({ data, valueLabel = "القيمة" }: { data: BarItem[]; valueLabel?: string }) {
  const max = Math.max(...data.map((d) => d.value), 1);
  return (
    <div className="space-y-3" role="img" aria-label={valueLabel}>
      {data.map((d) => (
        <div key={d.label} className="space-y-1">
          <div className="flex justify-between text-xs text-muted-foreground">
            <span className="truncate max-w-[60%]">{d.label}</span>
            <span>{d.value.toLocaleString("ar-SA")}</span>
          </div>
          <div className="h-3 bg-muted rounded-full overflow-hidden">
            <div
              className="h-full bg-primary rounded-full transition-all"
              style={{ width: `${(d.value / max) * 100}%` }}
            />
          </div>
        </div>
      ))}
    </div>
  );
}

export function ReportLineChart({
  data,
  label1 = "المبيعات",
  label2,
}: {
  data: { date: string; value: number; value2?: number }[];
  label1?: string;
  label2?: string;
}) {
  const max = Math.max(...data.flatMap((d) => [d.value, d.value2 ?? 0]), 1);
  const w = Math.max(data.length, 1);
  const barW = Math.min(24, Math.floor(600 / w));

  return (
    <div>
      <div className="flex gap-4 text-xs mb-2">
        <span className="flex items-center gap-1"><span className="w-3 h-3 bg-primary rounded-sm" />{label1}</span>
        {label2 && <span className="flex items-center gap-1"><span className="w-3 h-3 bg-red-500 rounded-sm" />{label2}</span>}
      </div>
      <div className="flex items-end gap-1 h-48 border-b border-muted overflow-x-auto pb-1">
        {data.map((d) => (
          <div key={d.date} className="flex flex-col items-center gap-0.5 shrink-0" style={{ width: barW }}>
            <div className="flex items-end gap-0.5 h-40">
              <div
                className="bg-primary rounded-t w-2"
                style={{ height: `${(d.value / max) * 100}%`, minHeight: d.value > 0 ? 2 : 0 }}
                title={`${label1}: ${d.value}`}
              />
              {label2 && (
                <div
                  className="bg-red-500 rounded-t w-2"
                  style={{ height: `${((d.value2 ?? 0) / max) * 100}%`, minHeight: (d.value2 ?? 0) > 0 ? 2 : 0 }}
                  title={`${label2}: ${d.value2}`}
                />
              )}
            </div>
            <span className="text-[10px] text-muted-foreground rotate-0">{d.date.slice(5)}</span>
          </div>
        ))}
      </div>
    </div>
  );
}

export function ReportPieChart({ data }: { data: { name: string; value: number }[] }) {
  const total = data.reduce((s, d) => s + d.value, 0) || 1;
  const colors = ["#2563eb", "#16a34a", "#f59e0b", "#ef4444", "#8b5cf6", "#06b6d4"];
  let acc = 0;
  const gradient = data
    .map((d, i) => {
      const pct = (d.value / total) * 100;
      const start = acc;
      acc += pct;
      return `${colors[i % colors.length]} ${start}% ${acc}%`;
    })
    .join(", ");

  return (
    <div className="flex flex-col sm:flex-row items-center gap-6">
      <div
        className="w-36 h-36 rounded-full shrink-0"
        style={{ background: `conic-gradient(${gradient})` }}
      />
      <ul className="space-y-2 text-sm flex-1">
        {data.map((d, i) => (
          <li key={d.name} className="flex justify-between gap-2">
            <span className="flex items-center gap-2">
              <span className="w-3 h-3 rounded-full shrink-0" style={{ background: colors[i % colors.length] }} />
              {d.name}
            </span>
            <span className="text-muted-foreground">{((d.value / total) * 100).toFixed(0)}%</span>
          </li>
        ))}
      </ul>
    </div>
  );
}
