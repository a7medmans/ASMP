import { ContentCard } from "@/components/shared";

export function RolesTabSkeleton() {
  return (
    <div className="space-y-4">
      <ContentCard title="الأدوار في النظام" description="جارٍ التحميل…">
        <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-5">
          {Array.from({ length: 5 }).map((_, i) => (
            <div key={i} className="h-36 rounded-lg border bg-muted/30 animate-pulse" />
          ))}
        </div>
      </ContentCard>
      <ContentCard title="مصفوفة الصلاحيات">
        <div className="flex flex-wrap gap-3 mb-4">
          <div className="h-9 w-48 rounded-md bg-muted/50 animate-pulse" />
          <div className="h-9 w-36 rounded-md bg-muted/50 animate-pulse" />
          <div className="h-9 w-36 rounded-md bg-muted/50 animate-pulse" />
        </div>
        <div className="rounded-md border divide-y">
          {Array.from({ length: 6 }).map((_, i) => (
            <div key={i} className="h-12 bg-muted/20 animate-pulse" />
          ))}
        </div>
      </ContentCard>
    </div>
  );
}
