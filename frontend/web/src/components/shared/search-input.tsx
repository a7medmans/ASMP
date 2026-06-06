"use client";

import { forwardRef } from "react";
import { Search, X } from "lucide-react";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";

type SearchInputProps = {
  value: string;
  onChange: (value: string) => void;
  placeholder?: string;
  className?: string;
  id?: string;
  "aria-label"?: string;
};

export const SearchInput = forwardRef<HTMLInputElement, SearchInputProps>(function SearchInput(
  {
    value,
    onChange,
    placeholder = "بحث...",
    className,
    id = "search",
    "aria-label": ariaLabel = "بحث",
  },
  ref,
) {
  return (
    <div className={cn("relative w-full", className)}>
      <Search
        className="absolute end-3 top-1/2 -translate-y-1/2 size-4 text-muted-foreground pointer-events-none"
        aria-hidden
      />
      <Input
        ref={ref}
        id={id}
        type="search"
        role="searchbox"
        aria-label={ariaLabel}
        placeholder={placeholder}
        value={value}
        onChange={(e) => onChange(e.target.value)}
        className="ps-3 pe-9"
      />
      {value && (
        <Button
          type="button"
          variant="ghost"
          size="icon"
          className="absolute start-1 top-1/2 -translate-y-1/2 size-7"
          onClick={() => onChange("")}
          aria-label="مسح البحث"
        >
          <X className="size-3.5" />
        </Button>
      )}
    </div>
  );
});
