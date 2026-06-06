"use client";

import { useMemo, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { BookOpen, FileSpreadsheet, FileText, LayoutList, Network, Plus, Pencil } from "lucide-react";
import {
  ContentCard,
  DataTable,
  DataTablePagination,
  EmptyState,
  FilterBar,
  SearchInput,
  SelectFilter,
  type ColumnDef,
} from "@/components/shared";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { accountingApi, type AccountListItem } from "@/lib/api/accounting";
import { queryKeys } from "@/lib/query/keys";
import { formatCurrency } from "@/lib/utils";
import { useDebounce } from "@/hooks/use-debounce";
import { accountTypeLabels } from "@/lib/accounting/labels";
import { buildAccountTree, flattenAccountTree } from "@/lib/accounting/account-tree";
import { AccountFormDialog } from "./account-form-dialog";
import { downloadChartOfAccountsExcel, downloadChartOfAccountsPrintHtml } from "@/lib/accounting/accounting-export";
import { toast } from "@/components/shared";

const accountTypeFilterOptions = Object.entries(accountTypeLabels).map(([id, label]) => ({
  value: id,
  label,
}));

type Props = {
  canWrite: boolean;
  onOpenLedger: (accountId: number) => void;
};

export function AccountingAccountsTab({ canWrite, onOpenLedger }: Props) {
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const [typeFilter, setTypeFilter] = useState("all");
  const [viewMode, setViewMode] = useState<"table" | "tree">("table");
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editId, setEditId] = useState<number | null>(null);

  const debouncedSearch = useDebounce(search);
  const accountTypeParam = typeFilter !== "all" ? Number(typeFilter) : undefined;

  const { data: accounts, isLoading, refetch } = useQuery({
    queryKey: queryKeys.accounting.accounts({
      page: viewMode === "tree" ? 1 : page,
      pageSize: viewMode === "tree" ? 500 : 20,
      search: debouncedSearch,
      accountTypeId: accountTypeParam,
      viewMode,
    }),
    queryFn: () =>
      accountingApi.accounts.list({
        page: viewMode === "tree" ? 1 : page,
        pageSize: viewMode === "tree" ? 500 : 20,
        search: debouncedSearch || undefined,
        accountTypeId: accountTypeParam,
      }),
  });

  const parentOptions = useMemo(
    () =>
      (accounts?.items ?? [])
        .filter((a) => !a.isPostable || a.parentId == null)
        .map((a) => ({ id: a.id, label: `${a.accountCode} — ${a.nameAr ?? a.name}` })),
    [accounts?.items],
  );

  const treeRows = useMemo(() => {
    if (!accounts?.items) return [];
    return flattenAccountTree(buildAccountTree(accounts.items));
  }, [accounts?.items]);

  const cols: ColumnDef<AccountListItem & { depth?: number }>[] = [
    {
      id: "code",
      header: "رمز الحساب",
      cell: (r) => (
        <span style={{ paddingRight: (r as { depth?: number }).depth ? (r as { depth?: number }).depth! * 16 : 0 }}>
          {r.accountCode}
        </span>
      ),
    },
    {
      id: "name",
      header: "اسم الحساب",
      cell: (r) => r.nameAr ?? r.name,
    },
    {
      id: "type",
      header: "النوع",
      cell: (r) => accountTypeLabels[r.accountTypeId] ?? r.accountTypeName,
    },
    {
      id: "postable",
      header: "قابل للترحيل",
      cell: (r) => (
        <Badge variant={r.isPostable ? "default" : "secondary"}>{r.isPostable ? "نعم" : "لا"}</Badge>
      ),
    },
    {
      id: "bal",
      header: "الرصيد",
      cell: (r) => formatCurrency(r.balance),
    },
    {
      id: "act",
      header: "",
      cell: (r) => (
        <div className="flex gap-1 justify-end">
          <Button size="sm" variant="ghost" onClick={() => onOpenLedger(r.id)}>
            دفتر الأستاذ
          </Button>
          {canWrite && (
            <Button
              size="sm"
              variant="ghost"
              onClick={() => {
                setEditId(r.id);
                setDialogOpen(true);
              }}
            >
              <Pencil className="size-4" />
            </Button>
          )}
        </div>
      ),
    },
  ];

  const [exporting, setExporting] = useState<"xlsx" | "pdf" | null>(null);

  const exportAccounts = async (format: "xlsx" | "pdf") => {
    setExporting(format);
    try {
      if (format === "pdf") {
        await downloadChartOfAccountsPrintHtml();
        toast.success("تم تحميل ملف الطباعة");
      } else {
        await downloadChartOfAccountsExcel();
        toast.success("تم تصدير دليل الحسابات (Excel)");
      }
    } catch (e) {
      toast.error(e instanceof Error ? e.message : "فشل التصدير");
    } finally {
      setExporting(null);
    }
  };

  const tableData = viewMode === "tree" ? treeRows : accounts?.items ?? [];

  return (
    <div className="space-y-4">
      <FilterBar>
        <SearchInput
          value={search}
          onChange={(v) => {
            setSearch(v);
            setPage(1);
          }}
          placeholder="بحث برمز أو اسم الحساب..."
          className="max-w-sm"
        />
        <SelectFilter label="نوع الحساب" value={typeFilter} onChange={setTypeFilter} options={accountTypeFilterOptions} />
        <div className="flex gap-1">
          <Button
            size="sm"
            variant={viewMode === "table" ? "default" : "outline"}
            onClick={() => setViewMode("table")}
          >
            <LayoutList className="size-4 ml-1" />
            جدول
          </Button>
          <Button
            size="sm"
            variant={viewMode === "tree" ? "default" : "outline"}
            onClick={() => setViewMode("tree")}
          >
            <Network className="size-4 ml-1" />
            شجرة
          </Button>
        </div>
        <Button
          size="sm"
          variant="outline"
          onClick={() => void exportAccounts("xlsx")}
          disabled={exporting != null}
        >
          <FileSpreadsheet className="size-4 ml-1" />
          {exporting === "xlsx" ? "جاري التصدير…" : "تصدير دليل الحسابات EXCEL"}
        </Button>
        <Button
          size="sm"
          variant="outline"
          onClick={() => void exportAccounts("pdf")}
          disabled={exporting != null}
        >
          <FileText className="size-4 ml-1" />
          {exporting === "pdf" ? "جاري التصدير…" : "تصدير للطباعة — دليل الحسابات"}
        </Button>
        {canWrite && (
          <Button
            size="sm"
            onClick={() => {
              setEditId(null);
              setDialogOpen(true);
            }}
          >
            <Plus className="size-4 ml-1" />
            حساب جديد
          </Button>
        )}
      </FilterBar>

      <ContentCard>
        <DataTable
          columns={cols}
          data={tableData}
          getRowId={(r) => r.id}
          isLoading={isLoading}
          emptyState={<EmptyState title="لا توجد حسابات مطابقة" icon={BookOpen} />}
        />
        {viewMode === "table" && accounts && (
          <DataTablePagination
            pagination={{
              page: accounts.page,
              pageSize: 20,
              totalItems: accounts.totalItems,
              totalPages: accounts.totalPages,
              hasNext: accounts.page < accounts.totalPages,
              hasPrevious: accounts.page > 1,
            }}
            onPageChange={setPage}
            itemLabel="حساب"
          />
        )}
      </ContentCard>

      <AccountFormDialog
        open={dialogOpen}
        onOpenChange={setDialogOpen}
        accountId={editId}
        parentOptions={parentOptions}
        onSuccess={() => refetch()}
      />
    </div>
  );
}
