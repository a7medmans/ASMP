"use client";

import type { ReactNode } from "react";
import { StatsGrid } from "@/components/shared";

type Props = {
  children: ReactNode;
  columns?: 2 | 3 | 4;
};

/** شريط KPIs موحّد لكل تقرير */
export function ReportKpiStrip({ children, columns = 4 }: Props) {
  return <StatsGrid columns={columns}>{children}</StatsGrid>;
}
