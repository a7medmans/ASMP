import { formatCurrency } from "@/lib/utils";
import type { AuditEvent } from "@/lib/api/sales";

const actionLabels: Record<string, string> = {
  Posted: "ترحيل الفاتورة",
  PaymentRecorded: "تسجيل دفعة",
  Voided: "إلغاء الفاتورة",
};

export function formatAuditAction(action: string): string {
  return actionLabels[action] ?? action;
}

export function formatAuditDetail(action: string, newValues?: string | null): string | null {
  if (!newValues?.trim()) return null;

  try {
    const data = JSON.parse(newValues) as Record<string, unknown>;

    if (action === "PaymentRecorded") {
      const num = data.PaymentNumber ?? data.paymentNumber;
      const amount = data.Amount ?? data.amount;
      const parts: string[] = [];
      if (num) parts.push(String(num));
      if (typeof amount === "number") parts.push(formatCurrency(amount));
      return parts.length > 0 ? parts.join(" · ") : null;
    }

    if (action === "Posted") {
      const total = data.GrandTotal ?? data.grandTotal;
      const lines = data.LineCount ?? data.lineCount;
      const parts: string[] = [];
      if (typeof total === "number") parts.push(`إجمالي ${formatCurrency(total)}`);
      if (lines != null) parts.push(`${lines} بند`);
      return parts.length > 0 ? parts.join(" · ") : null;
    }

    if (action === "Voided") {
      const reason = data.Reason ?? data.reason;
      return reason ? String(reason) : "بدون سبب";
    }

    return Object.entries(data)
      .filter(([, v]) => v != null && v !== "")
      .map(([k, v]) => `${k}: ${v}`)
      .join(" · ")
      .slice(0, 200);
  } catch {
    return newValues.length > 160 ? `${newValues.slice(0, 160)}…` : newValues;
  }
}

export type FormattedAuditEvent = AuditEvent & {
  actionLabel: string;
  detail: string | null;
};

export function formatAuditEvents(events: AuditEvent[]): FormattedAuditEvent[] {
  return events.map((e) => ({
    ...e,
    actionLabel: formatAuditAction(e.action),
    detail: formatAuditDetail(e.action, e.newValues),
  }));
}
