"use client";

import type { ReactNode } from "react";
import { FileSpreadsheet } from "lucide-react";
import { ContentCard } from "@/components/shared";
import { Button } from "@/components/ui/button";

type Props = {
  title: string;
  description?: string;
  children: ReactNode;
  onExportCsv?: () => void;
  exportLabel?: string;
  className?: string;
};

/** لوحة تقرير موحّدة: عنوان + محتوى + تصدير اختياري */
export function ReportPanel({
  title,
  description,
  children,
  onExportCsv,
  exportLabel = "تصدير CSV",
  className,
}: Props) {
  return (
    <ContentCard className={className ?? "p-4"}>
      <div className="flex flex-wrap justify-between items-start gap-2 mb-4">
        <div>
          <h3 className="font-semibold">{title}</h3>
          {description && <p className="text-sm text-muted-foreground mt-1">{description}</p>}
        </div>
        {onExportCsv && (
          <Button variant="outline" size="sm" onClick={onExportCsv}>
            <FileSpreadsheet className="h-4 w-4 ml-1" />
            {exportLabel}
          </Button>
        )}
      </div>
      {children}
    </ContentCard>
  );
}
