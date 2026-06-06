/** عدد أيام التأخير عن تاريخ الاستحقاق — null إذا لم يتأخر أو لا يوجد تاريخ */
export function purchaseDaysOverdue(dueDate?: string | null, today = new Date()): number | null {
  if (!dueDate) return null;
  const due = new Date(`${dueDate}T00:00:00`);
  const t = new Date(today);
  t.setHours(0, 0, 0, 0);
  const diff = Math.floor((t.getTime() - due.getTime()) / 86_400_000);
  return diff > 0 ? diff : null;
}

export function purchaseOverdueLabel(dueDate?: string | null): string {
  const days = purchaseDaysOverdue(dueDate);
  if (days == null) return "—";
  if (days === 1) return "يوم واحد";
  if (days === 2) return "يومان";
  if (days <= 10) return `${days} أيام`;
  return `${days} يوم`;
}
