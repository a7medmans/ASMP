"use client";

import { ScanBarcode } from "lucide-react";
import { Input } from "@/components/ui/input";
import { cn } from "@/lib/utils";

type Props = {
  id?: string;
  value: string;
  onChange: (value: string) => void;
  onScan?: (value: string) => void;
  placeholder?: string;
  className?: string;
  autoFocus?: boolean;
  disabled?: boolean;
};

/** حقل باركود متوافق مع قارئ USB (يكتب الرقم ويرسل Enter) */
export function BarcodeScanInput({
  id,
  value,
  onChange,
  onScan,
  placeholder = "امسح الباركود أو اكتبه ثم Enter",
  className,
  autoFocus,
  disabled,
}: Props) {
  const normalize = (raw: string) => raw.replace(/[^\dA-Za-z-]/g, "").trim();

  const handleKeyDown = (e: React.KeyboardEvent<HTMLInputElement>) => {
    if (e.key !== "Enter") return;
    e.preventDefault();
    e.stopPropagation();
    const code = normalize(e.currentTarget.value);
    onChange(code);
    if (code) onScan?.(code);
  };

  return (
    <div className={cn("relative", className)}>
      <ScanBarcode className="pointer-events-none absolute right-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
      <Input
        id={id}
        dir="ltr"
        autoComplete="off"
        autoCorrect="off"
        autoCapitalize="off"
        spellCheck={false}
        inputMode="numeric"
        autoFocus={autoFocus}
        disabled={disabled}
        value={value}
        placeholder={placeholder}
        className="pr-10 font-mono text-sm tracking-wide"
        onChange={(e) => onChange(normalize(e.target.value))}
        onKeyDown={handleKeyDown}
        onPaste={(e) => {
          e.preventDefault();
          const pasted = normalize(e.clipboardData.getData("text"));
          if (pasted) onChange(pasted);
        }}
      />
    </div>
  );
}
