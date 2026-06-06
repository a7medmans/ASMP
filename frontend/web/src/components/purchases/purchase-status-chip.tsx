import { Badge } from "@/components/ui/badge";
import { purchaseStatusLabels } from "@/lib/api/purchases";

type Props = {
  status: number;
  balanceDue?: number;
  className?: string;
};

export function PurchaseStatusChip({ status, balanceDue, className }: Props) {
  const label = purchaseStatusLabels[status] ?? "غير معروف";

  const variant =
    status === 1
      ? "secondary"
      : status === 2
        ? "outline"
        : status === 3
          ? "default"
          : status === 4
            ? "default"
            : status === 5
              ? "destructive"
              : status === 6
                ? "secondary"
                : "outline";

  const overdue = (status === 2 || status === 3) && balanceDue !== undefined && balanceDue > 0.01;

  return (
    <div className={className}>
      <div className="flex flex-wrap gap-1">
        <Badge
          variant={variant}
          className={
            status === 4
              ? "bg-emerald-600 hover:bg-emerald-600"
              : status === 3
                ? "bg-amber-600 hover:bg-amber-600"
                : status === 6
                  ? "bg-violet-600 hover:bg-violet-600 text-white"
                  : undefined
          }
        >
          {label}
        </Badge>
        {overdue && status === 2 && (
          <Badge variant="destructive" className="text-[10px] px-1.5">
            غير مسددة
          </Badge>
        )}
      </div>
    </div>
  );
}
