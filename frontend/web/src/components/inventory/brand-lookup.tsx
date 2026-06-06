"use client";

import { useEffect, useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Plus, Search, Tag } from "lucide-react";
import { productsApi, type ProductBrand } from "@/lib/api/inventory";
import { queryKeys } from "@/lib/query/keys";
import { brandDisplayName, brandMatchesQuery, brandSecondaryName, buildCreateBrandPayload } from "@/lib/inventory/brand-display";
import { useDebounce } from "@/hooks/use-debounce";
import { cn } from "@/lib/utils";
import { toast } from "@/components/shared";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";

type Props = {
  value: string;
  onChange: (value: string) => void;
  id?: string;
  placeholder?: string;
  className?: string;
  enabled?: boolean;
};

export function BrandLookup({
  value,
  onChange,
  id,
  placeholder = "ابحث عن علامة تجارية...",
  className,
  enabled = true,
}: Props) {
  const queryClient = useQueryClient();
  const [query, setQuery] = useState(value);
  const [open, setOpen] = useState(false);
  const debounced = useDebounce(query, 200);

  useEffect(() => {
    setQuery(value);
  }, [value]);

  const { data: brands = [], isFetching } = useQuery({
    queryKey: queryKeys.inventory.brands(debounced || undefined),
    queryFn: () => productsApi.brands(debounced || undefined),
    enabled,
  });

  const filtered = useMemo(() => {
    if (!debounced.trim()) return brands;
    return brands.filter((b) => brandMatchesQuery(b, debounced));
  }, [brands, debounced]);

  const exactMatch = useMemo(
    () => brands.some((b) => b.name.toLowerCase() === debounced.trim().toLowerCase()),
    [brands, debounced],
  );

  const createMutation = useMutation({
    mutationFn: (name: string) => productsApi.createBrand(buildCreateBrandPayload(name)),
    onSuccess: (saved) => {
      toast.success(`تمت إضافة العلامة «${brandDisplayName(saved)}»`);
      queryClient.invalidateQueries({ queryKey: queryKeys.inventory.all });
      onChange(saved.name);
      setQuery(saved.name);
      setOpen(false);
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const selectBrand = (brand: ProductBrand) => {
    onChange(brand.name);
    setQuery(brand.name);
    setOpen(false);
  };

  const handleAddNew = () => {
    const name = debounced.trim();
    if (!name) return;
    if (exactMatch) {
      const found = brands.find((b) => b.name.toLowerCase() === name.toLowerCase());
      if (found) selectBrand(found);
      return;
    }
    createMutation.mutate(name);
  };

  const showDropdown = open && (query.length >= 1 || filtered.length > 0);
  const canAdd = debounced.trim().length >= 2 && !exactMatch;

  return (
    <div className={cn("relative", className)}>
      <div className="flex gap-2">
        <div className="relative flex-1">
          <Search className="pointer-events-none absolute end-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
          <Input
            id={id}
            type="search"
            value={query}
            placeholder={placeholder}
            aria-label="بحث عن علامة تجارية"
            className="pe-9"
            onChange={(e) => {
              setQuery(e.target.value);
              onChange(e.target.value);
              setOpen(true);
            }}
            onFocus={() => setOpen(true)}
            onBlur={() => setTimeout(() => setOpen(false), 150)}
          />
        </div>
        {canAdd && (
          <Button
            type="button"
            variant="outline"
            size="icon"
            className="shrink-0 size-10"
            title="إضافة علامة جديدة"
            disabled={createMutation.isPending}
            onMouseDown={(e) => e.preventDefault()}
            onClick={handleAddNew}
          >
            <Plus className="size-5" />
          </Button>
        )}
      </div>

      {showDropdown && (
        <div className="absolute z-50 top-full mt-1 w-full rounded-md border bg-popover shadow-lg overflow-hidden max-h-56 overflow-y-auto">
          {isFetching && (
            <div className="px-4 py-3 text-sm text-muted-foreground">جارٍ البحث...</div>
          )}

          {canAdd && (
            <button
              type="button"
              className="w-full flex items-center gap-3 px-4 py-3 text-sm hover:bg-accent text-start transition-colors border-b"
              onMouseDown={(e) => e.preventDefault()}
              onClick={handleAddNew}
            >
              <div className="p-1.5 rounded-md bg-primary/10 text-primary shrink-0">
                <Plus className="size-4" />
              </div>
              <div className="flex-1 min-w-0">
                <p className="font-medium text-primary">إضافة علامة جديدة</p>
                <p className="text-xs text-muted-foreground truncate">«{debounced.trim()}»</p>
              </div>
            </button>
          )}

          {!isFetching && filtered.length === 0 && !canAdd && (
            <div className="px-4 py-3 text-sm text-muted-foreground">لا توجد علامة مطابقة</div>
          )}

          {filtered.map((brand) => (
            <button
              key={brand.id}
              type="button"
              className={cn(
                "w-full flex items-center gap-3 px-4 py-2.5 text-sm hover:bg-accent text-start transition-colors",
                value === brand.name && "bg-accent/60",
              )}
              onMouseDown={(e) => e.preventDefault()}
              onClick={() => selectBrand(brand)}
            >
              <div className="p-1.5 rounded-md bg-muted shrink-0">
                <Tag className="size-4" />
              </div>
              <div className="flex-1 min-w-0">
                <span className="font-medium truncate block">{brandDisplayName(brand)}</span>
                {brandSecondaryName(brand) && (
                  <span className="text-xs text-muted-foreground truncate block" dir="ltr">
                    {brandSecondaryName(brand)}
                  </span>
                )}
              </div>
            </button>
          ))}
        </div>
      )}
    </div>
  );
}
