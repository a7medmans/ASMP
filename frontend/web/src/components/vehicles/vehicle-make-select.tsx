"use client";

import { useEffect, useState } from "react";
import { Input } from "@/components/ui/input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import type { Make } from "@/lib/api/vehicles";

const CUSTOM_VALUE = "__custom__";

type VehicleMakeSelectProps = {
  makes?: Make[];
  makeId: string;
  makeName: string;
  onChange: (patch: { makeId: string; makeName: string }) => void;
  id?: string;
  disabled?: boolean;
};

export function VehicleMakeSelect({
  makes,
  makeId,
  makeName,
  onChange,
  id,
  disabled,
}: VehicleMakeSelectProps) {
  const [customMode, setCustomMode] = useState(() => !makeId && !!makeName.trim());

  useEffect(() => {
    if (makeId) setCustomMode(false);
    else if (makeName.trim()) setCustomMode(true);
  }, [makeId, makeName]);

  const selectValue = makeId || (customMode ? CUSTOM_VALUE : "none");

  return (
    <div className="space-y-2">
      <Select
        value={selectValue}
        disabled={disabled}
        onValueChange={(v) => {
          if (v === CUSTOM_VALUE) {
            setCustomMode(true);
            onChange({ makeId: "", makeName: makeId ? "" : makeName });
            return;
          }
          if (v === "none") {
            setCustomMode(false);
            onChange({ makeId: "", makeName: "" });
            return;
          }
          setCustomMode(false);
          const make = makes?.find((m) => m.id.toString() === v);
          onChange({ makeId: v, makeName: make?.name ?? "" });
        }}
      >
        <SelectTrigger id={id}>
          <SelectValue placeholder="اختر الماركة" />
        </SelectTrigger>
        <SelectContent>
          <SelectItem value={CUSTOM_VALUE}>ماركة أخرى (اكتب يدوياً)</SelectItem>
          <SelectItem value="none">— اختر من القائمة —</SelectItem>
          {makes?.map((m) => (
            <SelectItem key={m.id} value={m.id.toString()}>
              {m.nameAr ?? m.name}
            </SelectItem>
          ))}
        </SelectContent>
      </Select>

      {customMode && (
        <Input
          autoFocus
          placeholder="اكتب اسم الماركة (مثال: شangan، ام جي)"
          value={makeName}
          onChange={(e) => onChange({ makeId: "", makeName: e.target.value })}
          disabled={disabled}
        />
      )}
    </div>
  );
}
