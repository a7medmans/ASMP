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

export const VEHICLE_COLORS = [
  "أبيض",
  "أسود",
  "فضي",
  "رمادي",
  "ذهبي",
  "بيج",
  "أزرق",
  "أحمر",
  "أخضر",
  "بني",
  "برتقالي",
] as const;

const CUSTOM_VALUE = "__custom__";

function isPresetColor(value: string): value is (typeof VEHICLE_COLORS)[number] {
  return (VEHICLE_COLORS as readonly string[]).includes(value);
}

type VehicleColorSelectProps = {
  value: string;
  onChange: (value: string) => void;
  id?: string;
};

export function VehicleColorSelect({ value, onChange, id }: VehicleColorSelectProps) {
  const [customMode, setCustomMode] = useState(() => Boolean(value) && !isPresetColor(value));

  useEffect(() => {
    if (!value) return;
    if (isPresetColor(value)) setCustomMode(false);
    else setCustomMode(true);
  }, [value]);

  const selectValue = customMode
    ? CUSTOM_VALUE
    : value && isPresetColor(value)
      ? value
      : "none";

  return (
    <div className="space-y-2">
      <Select
        value={selectValue}
        onValueChange={(v) => {
          if (v === CUSTOM_VALUE) {
            setCustomMode(true);
            if (isPresetColor(value)) onChange("");
            return;
          }
          if (v === "none") {
            setCustomMode(false);
            onChange("");
            return;
          }
          setCustomMode(false);
          onChange(v);
        }}
      >
        <SelectTrigger id={id}>
          <SelectValue placeholder="اختر اللون" />
        </SelectTrigger>
        <SelectContent>
          <SelectItem value={CUSTOM_VALUE}>لون آخر (اكتب يدوياً)</SelectItem>
          <SelectItem value="none">— بدون اختيار —</SelectItem>
          {VEHICLE_COLORS.map((c) => (
            <SelectItem key={c} value={c}>
              {c}
            </SelectItem>
          ))}
        </SelectContent>
      </Select>

      {customMode && (
        <Input
          autoFocus
          placeholder="اكتب اسم اللون (مثال: عنابي غامق، نيساني برونزي)"
          value={value}
          onChange={(e) => onChange(e.target.value)}
        />
      )}
    </div>
  );
}
