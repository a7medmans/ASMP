"use client";

import { useEffect, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { User, Car, X, Plus, Phone, Wallet } from "lucide-react";
import { CustomerLookup } from "@/components/customers/customer-lookup";
import { QuickCustomerAdd } from "@/components/vehicles/quick-customer-add";
import { PosVehicleQuickAdd } from "@/components/pos/pos-vehicle-quick-add";
import { PosVehicleServiceHistory } from "@/components/pos/pos-vehicle-service-history";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { customersApi, type CustomerLookupItem } from "@/lib/api/customers";
import { posApi } from "@/lib/api/pos";
import { vehiclesApi, type VehicleListItem, type VehicleLookupItem } from "@/lib/api/vehicles";
import { formatCurrency } from "@/lib/utils";
import { guessCustomerSearchFields } from "@/lib/customers/guess-search-fields";
import { queryKeys } from "@/lib/query/keys";
import { usePosCartStore } from "@/stores/pos-cart-store";
import { cn } from "@/lib/utils";

function vehicleSubtitle(v: { makeName?: string | null; modelName?: string | null; modelYear?: number | null }) {
  const parts = [v.makeName, v.modelName, v.modelYear ? String(v.modelYear) : null].filter(Boolean);
  return parts.join(" · ") || "—";
}

function pickVehicle(
  v: VehicleListItem | VehicleLookupItem,
  setVehicle: ReturnType<typeof usePosCartStore.getState>["setVehicle"],
) {
  const label = vehicleSubtitle(v);
  setVehicle(v.id, v.plateNumber, label || undefined);
}

export function PosCustomerVehiclePanel() {
  const customerId = usePosCartStore((s) => s.customerId);
  const customerName = usePosCartStore((s) => s.customerName);
  const customerPhone = usePosCartStore((s) => s.customerPhone);
  const vehicleId = usePosCartStore((s) => s.vehicleId);
  const vehiclePlate = usePosCartStore((s) => s.vehiclePlate);
  const vehicleLabel = usePosCartStore((s) => s.vehicleLabel);
  const setCustomer = usePosCartStore((s) => s.setCustomer);
  const setVehicle = usePosCartStore((s) => s.setVehicle);
  const clearCustomerVehicle = usePosCartStore((s) => s.clearCustomerVehicle);

  const [customerSearch, setCustomerSearch] = useState("");
  const [quickAddOpen, setQuickAddOpen] = useState(false);
  const [quickAddSeed, setQuickAddSeed] = useState({ displayName: "", phone: "" });
  const [vehicleQuickOpen, setVehicleQuickOpen] = useState(false);
  const [vehicleSkipped, setVehicleSkipped] = useState(false);
  const [plateOnlySearch, setPlateOnlySearch] = useState("");
  const [showPlateResults, setShowPlateResults] = useState(false);

  useEffect(() => {
    setVehicleSkipped(false);
  }, [customerId]);

  const { data: customerVehicles, isFetching: loadingVehicles } = useQuery({
    queryKey: queryKeys.vehicles.list({ customerId, pageSize: 30 }),
    queryFn: () => vehiclesApi.list({ customerId: customerId!, pageSize: 30 }),
    enabled: !!customerId && !vehicleId,
  });

  const { data: creditInfo } = useQuery({
    queryKey: ["pos", "credit", customerId],
    queryFn: () => posApi.customerCredit(customerId!),
    enabled: !!customerId,
  });

  const { data: plateLookup = [] } = useQuery({
    queryKey: queryKeys.vehicles.lookup(plateOnlySearch),
    queryFn: () => vehiclesApi.lookup(plateOnlySearch),
    enabled: !customerId && plateOnlySearch.length >= 2 && showPlateResults,
  });

  const handleCustomerSelect = (item: CustomerLookupItem) => {
    setCustomer(item.id, item.displayName, item.phone ?? undefined);
    setCustomerSearch("");
  };

  const vehicles = customerVehicles?.items ?? [];

  if (!customerId) {
    return (
      <div className="space-y-3 rounded-xl border p-3 bg-card">
        <p className="text-xs font-medium text-muted-foreground">العميل والمركبة (اختياري — F3)</p>
        <CustomerLookup
          value={customerSearch}
          onChange={setCustomerSearch}
          onSelect={handleCustomerSelect}
          placeholder="بحث عميل — F3"
          onRequestAdd={(query) => {
            setQuickAddSeed(guessCustomerSearchFields(query));
            setQuickAddOpen(true);
          }}
        />
        <QuickCustomerAdd
          hideTrigger
          open={quickAddOpen}
          onOpenChange={setQuickAddOpen}
          initialDisplayName={quickAddSeed.displayName}
          initialPhone={quickAddSeed.phone}
          onCreated={(c) => {
            setCustomer(c.id, c.displayName);
            setQuickAddOpen(false);
          }}
        />

        <details className="text-sm group">
          <summary className="cursor-pointer text-muted-foreground hover:text-foreground list-none flex items-center gap-1">
            <Car className="h-3.5 w-3.5" />
            بحث باللوحة فقط (بدون عميل)
          </summary>
          <div className="relative mt-2">
            <Input
              placeholder="لوحة المركبة..."
              value={plateOnlySearch}
              onFocus={() => setShowPlateResults(true)}
              onChange={(e) => {
                setPlateOnlySearch(e.target.value);
                setShowPlateResults(true);
              }}
              className="h-9"
            />
            {showPlateResults && plateLookup.length > 0 && (
              <ul className="absolute z-50 top-full mt-1 w-full bg-popover border rounded-md shadow-lg max-h-40 overflow-auto">
                {plateLookup.map((v) => (
                  <li key={v.id}>
                    <button
                      type="button"
                      className="w-full text-right px-3 py-2 text-sm hover:bg-muted"
                      onClick={() => {
                        setCustomer(v.customerId, v.customerName);
                        pickVehicle(v, setVehicle);
                        setPlateOnlySearch("");
                        setShowPlateResults(false);
                      }}
                    >
                      <span className="font-medium">{v.plateNumber}</span>
                      <span className="text-muted-foreground mr-2">
                        {v.makeName} {v.modelName} — {v.customerName}
                      </span>
                    </button>
                  </li>
                ))}
              </ul>
            )}
          </div>
        </details>
      </div>
    );
  }

  return (
    <div className="space-y-3 rounded-xl border p-3 bg-card">
      <div className="flex items-start gap-2">
        <div className="flex-1 min-w-0">
          <div className="flex items-center gap-2">
            <User className="h-4 w-4 text-primary shrink-0" />
            <span className="font-medium truncate">{customerName}</span>
          </div>
          {customerPhone && (
            <p className="text-xs text-muted-foreground flex items-center gap-1 mt-0.5 mr-6">
              <Phone className="h-3 w-3" />
              <span dir="ltr">{customerPhone}</span>
            </p>
          )}
          {creditInfo && creditInfo.creditLimit > 0 && (
            <p className="text-xs text-muted-foreground flex items-center gap-1 mt-1 mr-6">
              <Wallet className="h-3 w-3 shrink-0" />
              <span>
                آجل متاح {formatCurrency(creditInfo.availableCredit)} /{" "}
                {formatCurrency(creditInfo.creditLimit)}
              </span>
            </p>
          )}
        </div>
        <Button
          type="button"
          variant="ghost"
          size="icon"
          className="h-8 w-8 shrink-0"
          aria-label="تغيير العميل"
          onClick={() => clearCustomerVehicle()}
        >
          <X className="h-4 w-4" />
        </Button>
      </div>

      {vehicleId && vehiclePlate ? (
        <>
          <div className="flex items-center gap-2 rounded-lg border bg-primary/5 px-3 py-2">
            <Car className="h-4 w-4 text-primary shrink-0" />
            <div className="flex-1 min-w-0">
              <p className="font-medium">{vehiclePlate}</p>
              {vehicleLabel && (
                <p className="text-xs text-muted-foreground truncate">{vehicleLabel}</p>
              )}
            </div>
            <Button
              type="button"
              variant="ghost"
              size="sm"
              className="shrink-0 h-8"
              onClick={() => setVehicle(undefined, undefined, undefined)}
            >
              تغيير
            </Button>
          </div>
          <PosVehicleServiceHistory vehicleId={vehicleId} />
        </>
      ) : vehicleSkipped ? (
        <p className="text-xs text-muted-foreground rounded-md border border-dashed px-3 py-2 text-center">
          بيع بدون مركبة
          <Button
            type="button"
            variant="link"
            size="sm"
            className="h-auto p-0 mr-1"
            onClick={() => setVehicleSkipped(false)}
          >
            اختيار مركبة
          </Button>
        </p>
      ) : (
        <>
          <p className="text-xs text-muted-foreground">اختر مركبة العميل</p>
          {loadingVehicles && (
            <p className="text-xs text-muted-foreground">جارٍ تحميل المركبات...</p>
          )}
          <div className="grid grid-cols-2 gap-2">
            {vehicles.map((v) => (
              <button
                key={v.id}
                type="button"
                onClick={() => pickVehicle(v, setVehicle)}
                className={cn(
                  "text-right rounded-lg border p-2.5 transition-colors hover:border-primary hover:bg-primary/5",
                  vehicleId === v.id && "border-primary bg-primary/10",
                )}
              >
                <p className="font-medium text-sm">{v.plateNumber}</p>
                <p className="text-xs text-muted-foreground truncate">{vehicleSubtitle(v)}</p>
              </button>
            ))}
            <button
              type="button"
              onClick={() => setVehicleQuickOpen(true)}
              className="flex flex-col items-center justify-center gap-1 rounded-lg border border-dashed p-2.5 text-primary hover:bg-primary/5 min-h-[56px]"
            >
              <Plus className="h-5 w-5" />
              <span className="text-xs font-medium">مركبة جديدة</span>
            </button>
          </div>
          {!loadingVehicles && vehicles.length === 0 && (
            <p className="text-xs text-muted-foreground">لا توجد مركبات — أضف مركبة جديدة</p>
          )}
          <Button
            type="button"
            variant="ghost"
            size="sm"
            className="w-full text-muted-foreground"
            onClick={() => setVehicleSkipped(true)}
          >
            تخطي — بيع بدون مركبة
          </Button>
        </>
      )}

      <PosVehicleQuickAdd
        open={vehicleQuickOpen}
        onOpenChange={setVehicleQuickOpen}
        customerId={customerId}
        customerName={customerName ?? ""}
        onCreated={(v) => pickVehicle(v, setVehicle)}
      />
    </div>
  );
}
