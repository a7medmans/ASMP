"use client";

import { useQuery } from "@tanstack/react-query";
import { BookOpen } from "lucide-react";
import { accountingApi, type AccountListItem } from "@/lib/api/accounting";
import { queryKeys } from "@/lib/query/keys";
import { useDebounce } from "@/hooks/use-debounce";
import { cn, formatCurrency } from "@/lib/utils";
import { SearchInput } from "@/components/shared";
import { accountTypeLabels } from "@/lib/accounting/labels";

type Props = {
  value: string;
  onChange: (value: string) => void;
  onSelect: (item: AccountListItem) => void;
  placeholder?: string;
  className?: string;
  postableOnly?: boolean;
};

export function AccountLookup({
  value,
  onChange,
  onSelect,
  placeholder = "ابحث برمز أو اسم الحساب...",
  className,
  postableOnly = true,
}: Props) {
  const debounced = useDebounce(value, 250);
  const showResults = debounced.length >= 1;

  const { data, isFetching } = useQuery({
    queryKey: [...queryKeys.accounting.all, "account-lookup", debounced, postableOnly],
    queryFn: async () => {
      const res = await accountingApi.accounts.list({ page: 1, pageSize: 30, search: debounced });
      return postableOnly ? res.items.filter((a) => a.isPostable && a.isActive) : res.items.filter((a) => a.isActive);
    },
    enabled: showResults,
  });

  const handleSelect = (item: AccountListItem) => {
    onChange("");
    onSelect(item);
  };

  return (
    <div className={cn("relative", className)}>
      <SearchInput
        value={value}
        onChange={onChange}
        placeholder={placeholder}
        aria-label="بحث عن حساب"
      />
      {showResults && (
        <ul
          className="absolute z-50 mt-1 max-h-56 w-full overflow-auto rounded-md border bg-popover shadow-md text-sm"
          role="listbox"
        >
          {isFetching && (
            <li className="px-3 py-2 text-muted-foreground">جارٍ البحث...</li>
          )}
          {!isFetching && data?.length === 0 && (
            <li className="px-3 py-2 text-muted-foreground">لا توجد حسابات</li>
          )}
          {data?.map((a) => (
            <li key={a.id}>
              <button
                type="button"
                className="flex w-full items-start gap-2 px-3 py-2 text-right hover:bg-muted"
                onClick={() => handleSelect(a)}
              >
                <BookOpen className="size-4 shrink-0 mt-0.5 text-muted-foreground" />
                <span className="flex-1 min-w-0">
                  <span className="font-medium">{a.accountCode}</span>
                  <span className="text-muted-foreground"> — {a.nameAr ?? a.name}</span>
                  <span className="block text-xs text-muted-foreground">
                    {accountTypeLabels[a.accountTypeId] ?? a.accountTypeName} · {formatCurrency(a.balance)}
                  </span>
                </span>
              </button>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
