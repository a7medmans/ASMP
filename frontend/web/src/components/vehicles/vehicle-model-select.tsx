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
import type { Model } from "@/lib/api/vehicles";

const CUSTOM_VALUE = "__custom__";

type VehicleModelSelectProps = {
  models?: Model[];
  makeId: string;
  makeName: string;
  modelId: string;
  modelName: string;
  onChange: (patch: { modelId: string; modelName: string }) => void;
  id?: string;
  modelsLoading?: boolean;
  disabled?: boolean;
};

export function VehicleModelSelect({
  models,
  makeId,
  makeName,
  modelId,
  modelName,
  onChange,
  id,
  modelsLoading,
  disabled,
}: VehicleModelSelectProps) {
  const makeReady = Boolean(makeId || makeName.trim());
  const catalogMake = Boolean(makeId);

  const [customMode, setCustomMode] = useState(() => {
    if (!catalogMake) return makeReady;
    return !modelId && !!modelName.trim();
  });

  useEffect(() => {
    if (!makeReady) {
      setCustomMode(false);
      return;
    }
    if (!catalogMake) {
      setCustomMode(true);
      return;
    }
    if (modelId) setCustomMode(false);
    else if (modelName.trim()) setCustomMode(true);
  }, [makeReady, catalogMake, modelId, modelName]);

  if (!makeReady) {
    return (
      <Input
        id={id}
        disabled
        placeholder="اختر الماركة أولاً"
        value=""
        readOnly
        className="bg-muted"
      />
    );
  }

  if (!catalogMake) {
    return (
      <Input
        id={id}
        autoFocus={!modelName}
        placeholder="اكتب اسم الموديل (مثال: CS35 Plus)"
        value={modelName}
        onChange={(e) => onChange({ modelId: "", modelName: e.target.value })}
        disabled={disabled}
      />
    );
  }

  const selectValue = modelId || (customMode ? CUSTOM_VALUE : "none");

  return (
    <div className="space-y-2">
      <Select
        value={selectValue}
        disabled={disabled || modelsLoading}
        onValueChange={(v) => {
          if (v === CUSTOM_VALUE) {
            setCustomMode(true);
            onChange({ modelId: "", modelName: modelId ? "" : modelName });
            return;
          }
          if (v === "none") {
            setCustomMode(false);
            onChange({ modelId: "", modelName: "" });
            return;
          }
          setCustomMode(false);
          const model = models?.find((m) => m.id.toString() === v);
          onChange({ modelId: v, modelName: model?.name ?? "" });
        }}
      >
        <SelectTrigger id={id}>
          <SelectValue placeholder={modelsLoading ? "جارٍ التحميل..." : "اختر الموديل"} />
        </SelectTrigger>
        <SelectContent>
          <SelectItem value={CUSTOM_VALUE}>موديل آخر (اكتب يدوياً)</SelectItem>
          <SelectItem value="none">— اختر من القائمة —</SelectItem>
          {models?.map((m) => (
            <SelectItem key={m.id} value={m.id.toString()}>
              {m.nameAr ?? m.name}
            </SelectItem>
          ))}
        </SelectContent>
      </Select>

      {customMode && (
        <Input
          autoFocus
          placeholder="اكتب اسم الموديل (مثال: كامري، سوناتا)"
          value={modelName}
          onChange={(e) => onChange({ modelId: "", modelName: e.target.value })}
          disabled={disabled}
        />
      )}
    </div>
  );
}
