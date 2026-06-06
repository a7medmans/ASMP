import { cn } from "@/lib/utils";

type FormSectionProps = {
  title?: string;
  description?: string;
  children: React.ReactNode;
  className?: string;
  columns?: 1 | 2;
};

export function FormSection({
  title,
  description,
  children,
  className,
  columns = 1,
}: FormSectionProps) {
  return (
    <fieldset className={cn("space-y-4", className)}>
      {(title || description) && (
        <legend className="contents">
          <div className="mb-4">
            {title && <h3 className="text-sm font-semibold">{title}</h3>}
            {description && <p className="text-xs text-muted-foreground mt-0.5">{description}</p>}
          </div>
        </legend>
      )}
      <div
        className={cn(
          "grid gap-4",
          columns === 2 && "sm:grid-cols-2",
        )}
      >
        {children}
      </div>
    </fieldset>
  );
}
