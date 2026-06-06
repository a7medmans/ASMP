import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";

type FormActionsProps = {
  onCancel?: () => void;
  cancelLabel?: string;
  submitLabel?: string;
  isSubmitting?: boolean;
  submitDisabled?: boolean;
  className?: string;
  children?: React.ReactNode;
};

export function FormActions({
  onCancel,
  cancelLabel = "إلغاء",
  submitLabel = "حفظ",
  isSubmitting,
  submitDisabled,
  className,
  children,
}: FormActionsProps) {
  return (
    <div className={cn("flex flex-col-reverse sm:flex-row sm:justify-end gap-2 pt-2", className)}>
      {onCancel && (
        <Button type="button" variant="outline" onClick={onCancel} disabled={isSubmitting}>
          {cancelLabel}
        </Button>
      )}
      {children ?? (
        <Button type="submit" disabled={isSubmitting || submitDisabled}>
          {isSubmitting ? "جارٍ الحفظ..." : submitLabel}
        </Button>
      )}
    </div>
  );
}
