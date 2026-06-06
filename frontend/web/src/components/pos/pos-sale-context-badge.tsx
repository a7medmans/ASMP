"use client";

import { User, Car } from "lucide-react";
import { usePosCartStore } from "@/stores/pos-cart-store";
import { cn } from "@/lib/utils";

type Props = {
  className?: string;
  compact?: boolean;
};

export function PosSaleContextBadge({ className, compact }: Props) {
  const customerName = usePosCartStore((s) => s.customerName);
  const customerPhone = usePosCartStore((s) => s.customerPhone);
  const vehiclePlate = usePosCartStore((s) => s.vehiclePlate);
  const vehicleLabel = usePosCartStore((s) => s.vehicleLabel);

  if (!customerName && !vehiclePlate) return null;

  return (
    <div
      className={cn(
        "rounded-lg border bg-primary/5 px-3 py-2 text-sm space-y-1",
        className,
      )}
    >
      {customerName && (
        <div className="flex items-center gap-2 min-w-0">
          <User className="h-4 w-4 text-primary shrink-0" />
          <span className="font-medium truncate">{customerName}</span>
          {!compact && customerPhone && (
            <span className="text-muted-foreground text-xs shrink-0" dir="ltr">
              {customerPhone}
            </span>
          )}
        </div>
      )}
      {vehiclePlate && (
        <div className="flex items-center gap-2 min-w-0">
          <Car className="h-4 w-4 text-primary shrink-0" />
          <span className="font-medium">{vehiclePlate}</span>
          {vehicleLabel && (
            <span className="text-muted-foreground text-xs truncate">{vehicleLabel}</span>
          )}
        </div>
      )}
    </div>
  );
}
