"use client";

import { Badge } from "@/components/ui/badge";
import type { AuditEvent } from "@/lib/api/sales";
import { formatDate } from "@/lib/utils";
import { formatAuditEvents } from "@/lib/sales/invoice-audit";

type Props = {
  events: AuditEvent[];
};

export function SalesInvoiceAuditList({ events }: Props) {
  if (events.length === 0) {
    return <p className="py-3 text-sm text-muted-foreground">لا توجد أحداث</p>;
  }

  const formatted = formatAuditEvents(events);

  return (
    <ul className="divide-y">
      {formatted.map((e) => (
        <li key={e.id} className="py-3 first:pt-1 last:pb-1">
          <div className="flex flex-wrap items-start justify-between gap-2">
            <Badge variant="outline">{e.actionLabel}</Badge>
            <time className="text-xs text-muted-foreground tabular-nums">{formatDate(e.occurredAt)}</time>
          </div>
          {e.detail && <p className="mt-2 text-sm text-muted-foreground">{e.detail}</p>}
        </li>
      ))}
    </ul>
  );
}
