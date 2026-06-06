"use client";

import Link from "next/link";
import { formatJournalReference } from "@/lib/accounting/labels";
import { getJournalReferenceRoute } from "@/lib/accounting/reference-routes";

type Props = {
  referenceType?: string | null;
  referenceId?: number | null;
  className?: string;
};

export function JournalReferenceLink({ referenceType, referenceId, className }: Props) {
  const label = formatJournalReference(referenceType, referenceId);
  const route = getJournalReferenceRoute(referenceType, referenceId);

  if (route) {
    return (
      <Link href={route.href} className={className ?? "text-primary hover:underline text-sm"}>
        {label}
      </Link>
    );
  }

  return <span className={className ?? "text-sm"}>{label}</span>;
}
