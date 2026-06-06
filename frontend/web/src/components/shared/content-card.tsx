import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { cn } from "@/lib/utils";

type ContentCardProps = {
  title?: string;
  description?: string;
  toolbar?: React.ReactNode;
  children: React.ReactNode;
  className?: string;
  contentClassName?: string;
  noPadding?: boolean;
};

export function ContentCard({
  title,
  description,
  toolbar,
  children,
  className,
  contentClassName,
  noPadding,
}: ContentCardProps) {
  return (
    <Card className={className}>
      {(title || toolbar) && (
        <CardHeader className="pb-4">
          <div className="flex flex-col gap-4 lg:flex-row lg:items-center lg:justify-between">
            {(title || description) && (
              <div>
                {title && <CardTitle>{title}</CardTitle>}
                {description && <CardDescription className="mt-1">{description}</CardDescription>}
              </div>
            )}
            {toolbar && <div className="w-full lg:w-auto lg:min-w-[240px]">{toolbar}</div>}
          </div>
        </CardHeader>
      )}
      <CardContent className={cn(noPadding && "p-0", contentClassName)}>{children}</CardContent>
    </Card>
  );
}
