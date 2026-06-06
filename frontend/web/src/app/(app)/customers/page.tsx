"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Plus, Edit, Trash2, Users, Building2, ExternalLink } from "lucide-react";

import { customersApi, type CustomerListItem } from "@/lib/api/customers";
import { queryKeys } from "@/lib/query/keys";
import { useDebounce } from "@/hooks/use-debounce";
import { formatCurrency, formatDate } from "@/lib/utils";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  PageShell,
  ContentCard,
  SearchInput,
  FilterBar,
  FilterGroup,
  SelectFilter,
  DataTable,
  DataTablePagination,
  EmptyState,
  ConfirmDialog,
  toast,
  type ColumnDef,
} from "@/components/shared";
import { CustomerFormDialog } from "@/components/customers/customer-form-dialog";
import { CustomerLookup } from "@/components/customers/customer-lookup";

export default function CustomersPage() {
  const router = useRouter();
  const queryClient = useQueryClient();
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const [lookupQuery, setLookupQuery] = useState("");
  const [phoneSearch, setPhoneSearch] = useState("");
  const [typeFilter, setTypeFilter] = useState("all");
  const debouncedSearch = useDebounce(search);
  const debouncedPhone = useDebounce(phoneSearch);
  const [editingCustomer, setEditingCustomer] = useState<CustomerListItem | null>(null);
  const [showCreate, setShowCreate] = useState(false);
  const [deletingId, setDeletingId] = useState<number | null>(null);

  const { data, isLoading, isFetching } = useQuery({
    queryKey: queryKeys.customers.list({ page, search: debouncedSearch, phone: debouncedPhone, type: typeFilter }),
    queryFn: () =>
      customersApi.list({
        page,
        pageSize: 10,
        search: debouncedSearch || undefined,
        phone: debouncedPhone || undefined,
      }),
  });

  const filteredItems =
    data?.items.filter((c) => {
      if (typeFilter === "all") return true;
      return typeFilter === "individual" ? c.type === 1 : c.type === 2;
    }) ?? [];

  const deleteMutation = useMutation({
    mutationFn: customersApi.delete,
    onSuccess: () => {
      toast.success("تم حذف العميل");
      queryClient.invalidateQueries({ queryKey: queryKeys.customers.all });
      setDeletingId(null);
    },
    onError: (err: Error) => toast.error(err.message),
  });

  const phoneLookupMutation = useMutation({
    mutationFn: customersApi.byPhone,
    onSuccess: (customer) => router.push(`/customers/${customer.id}`),
    onError: (err: Error) => toast.error(err.message),
  });

  const columns: ColumnDef<CustomerListItem>[] = [
    {
      id: "name",
      header: "العميل",
      mobileLabel: "العميل",
      cell: (c) => (
        <div>
          <p className="font-medium">{c.displayName}</p>
          {c.displayNameAr && c.displayNameAr !== c.displayName && (
            <p className="text-xs text-muted-foreground">{c.displayNameAr}</p>
          )}
        </div>
      ),
    },
    {
      id: "type",
      header: "النوع",
      cell: (c) =>
        c.type === 1 ? (
          <Badge variant="secondary">
            <Users className="size-3 me-1" /> فرد
          </Badge>
        ) : (
          <Badge variant="outline">
            <Building2 className="size-3 me-1" /> شركة
          </Badge>
        ),
    },
    {
      id: "phone",
      header: "الجوال",
      hideOnMobile: true,
      cell: (c) => <span className="font-mono text-xs">{c.phone ?? "—"}</span>,
    },
    {
      id: "email",
      header: "البريد",
      hideOnMobile: true,
      cell: (c) => <span className="text-muted-foreground">{c.email ?? "—"}</span>,
    },
    {
      id: "creditLimit",
      header: "الحد الائتماني",
      hideOnMobile: true,
      cell: (c) => formatCurrency(c.creditLimit),
    },
    {
      id: "balance",
      header: "الرصيد",
      mobileLabel: "الرصيد",
      cell: (c) => (
        <span className={c.balance > 0 ? "text-emerald-600 font-medium" : "text-muted-foreground"}>
          {formatCurrency(c.balance)}
        </span>
      ),
    },
    {
      id: "createdAt",
      header: "تاريخ الإنشاء",
      hideOnMobile: true,
      cell: (c) => <span className="text-muted-foreground text-xs">{formatDate(c.createdAt)}</span>,
    },
    {
      id: "actions",
      header: "إجراءات",
      headerClassName: "text-end",
      className: "text-end",
      cell: (c) => (
        <div className="flex items-center justify-end gap-1">
          <Button
            size="icon"
            variant="ghost"
            aria-label="عرض الملف"
            onClick={(e) => {
              e.stopPropagation();
              router.push(`/customers/${c.id}`);
            }}
          >
            <ExternalLink className="size-4" />
          </Button>
          <Button
            size="icon"
            variant="ghost"
            aria-label={`تعديل ${c.displayName}`}
            onClick={(e) => {
              e.stopPropagation();
              setEditingCustomer(c);
            }}
          >
            <Edit className="size-4" />
          </Button>
          <Button
            size="icon"
            variant="ghost"
            className="text-destructive hover:text-destructive"
            aria-label={`حذف ${c.displayName}`}
            onClick={(e) => {
              e.stopPropagation();
              setDeletingId(c.id);
            }}
          >
            <Trash2 className="size-4" />
          </Button>
        </div>
      ),
    },
  ];

  return (
    <PageShell
      title="العملاء"
      description="إدارة بيانات العملاء وأرصدتهم"
      actions={
        <Button onClick={() => setShowCreate(true)}>
          <Plus className="size-4" />
          عميل جديد
        </Button>
      }
    >
      <CustomerLookup
        value={lookupQuery}
        onChange={setLookupQuery}
        className="max-w-xl"
      />

      <ContentCard
        title="قائمة العملاء"
        description={data ? `إجمالي ${data.totalItems} عميل` : undefined}
        toolbar={
          <FilterBar>
            <SearchInput
              value={search}
              onChange={(v) => {
                setSearch(v);
                setPage(1);
              }}
              placeholder="بحث بالاسم أو البريد..."
              className="max-w-xs"
            />
            <SearchInput
              value={phoneSearch}
              onChange={(v) => {
                setPhoneSearch(v);
                setPage(1);
              }}
              placeholder="بحث بالجوال..."
              aria-label="بحث بالجوال"
              className="max-w-xs"
            />
            {phoneSearch.trim().length >= 9 && (
              <Button
                variant="outline"
                size="sm"
                onClick={() => phoneLookupMutation.mutate(phoneSearch.trim())}
                disabled={phoneLookupMutation.isPending}
              >
                بحث دقيق بالجوال
              </Button>
            )}
            <FilterGroup>
              <SelectFilter
                label="النوع"
                value={typeFilter}
                onChange={setTypeFilter}
                options={[
                  { value: "individual", label: "أفراد" },
                  { value: "company", label: "شركات" },
                ]}
              />
            </FilterGroup>
          </FilterBar>
        }
        noPadding
      >
        <DataTable
          columns={columns}
          data={filteredItems}
          getRowId={(c) => c.id}
          isLoading={isLoading}
          onRowClick={(c) => router.push(`/customers/${c.id}`)}
          emptyState={
            <EmptyState
              icon={Users}
              title="لا توجد نتائج"
              description={
                debouncedSearch || debouncedPhone || typeFilter !== "all"
                  ? "جرّب تغيير معايير البحث أو الفلتر"
                  : "ابدأ بإضافة عميل جديد"
              }
              action={
                !debouncedSearch && !debouncedPhone && typeFilter === "all"
                  ? { label: "إضافة عميل", onClick: () => setShowCreate(true) }
                  : undefined
              }
            />
          }
        />

        {data && (
          <DataTablePagination
            pagination={{
              page: data.page,
              pageSize: data.pageSize,
              totalItems: data.totalItems,
              totalPages: data.totalPages,
              hasNext: data.hasNext,
              hasPrevious: data.hasPrevious,
            }}
            onPageChange={setPage}
            isFetching={isFetching}
            itemLabel="عميل"
          />
        )}
      </ContentCard>

      {showCreate && (
        <CustomerFormDialog open={showCreate} onOpenChange={setShowCreate} customer={null} />
      )}

      {editingCustomer && (
        <CustomerFormDialog
          open={!!editingCustomer}
          onOpenChange={(o) => !o && setEditingCustomer(null)}
          customer={editingCustomer}
        />
      )}

      <ConfirmDialog
        open={deletingId !== null}
        onOpenChange={(o) => !o && setDeletingId(null)}
        title="تأكيد الحذف"
        description="هل أنت متأكد من حذف هذا العميل؟ لا يمكن التراجع عن هذه العملية."
        confirmText="حذف"
        confirmIcon={<Trash2 className="size-4" />}
        destructive
        loading={deleteMutation.isPending}
        onConfirm={() => deletingId && deleteMutation.mutate(deletingId)}
      />
    </PageShell>
  );
}
