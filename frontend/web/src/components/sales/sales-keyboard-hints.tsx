"use client";

import { useState } from "react";
import { ChevronDown, Keyboard } from "lucide-react";
import { cn } from "@/lib/utils";

const hints = [
  { keys: "/", desc: "تركيز البحث" },
  { keys: "↑ ↓", desc: "تنقل بين الفواتير" },
  { keys: "Enter", desc: "معاينة / فتح" },
  { keys: "N / P", desc: "التالي / السابق في المعاينة" },
  { keys: "Shift+P", desc: "طباعة (في المعاينة)" },
  { keys: "R", desc: "مرتجع (في المعاينة)" },
  { keys: "Esc", desc: "إغلاق / مسح البحث" },
];

export function SalesKeyboardHints() {
  const [open, setOpen] = useState(false);

  return (
    <div className="rounded-lg border bg-muted/20 text-xs">
      <button
        type="button"
        className="flex w-full items-center justify-between gap-2 px-3 py-2 text-muted-foreground hover:text-foreground"
        onClick={() => setOpen((v) => !v)}
      >
        <span className="flex items-center gap-1.5">
          <Keyboard className="h-3.5 w-3.5" />
          اختصارات لوحة المفاتيح
        </span>
        <ChevronDown className={cn("h-3.5 w-3.5 transition-transform", open && "rotate-180")} />
      </button>
      {open && (
        <ul className="border-t px-3 py-2 space-y-1.5">
          {hints.map((h) => (
            <li key={h.keys} className="flex justify-between gap-4">
              <kbd className="font-mono bg-muted px-1.5 py-0.5 rounded">{h.keys}</kbd>
              <span>{h.desc}</span>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
