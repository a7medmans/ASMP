"use client";

import { Badge } from "@/components/ui/badge";
import { journalStatusLabels } from "@/lib/accounting/labels";
import { cn } from "@/lib/utils";

const variantByStatus: Record<number, "default" | "secondary" | "outline" | "destructive"> = {
  1: "secondary",
  2: "default",
  3: "destructive",
};

type Props = {
  status: number;
  className?: string;
};

export function JournalStatusChip({ status, className }: Props) {
  const label = journalStatusLabels[status] ?? `حالة ${status}`;
  return (
    <Badge variant={variantByStatus[status] ?? "outline"} className={cn(className)}>
      {label}
    </Badge>
  );
}
