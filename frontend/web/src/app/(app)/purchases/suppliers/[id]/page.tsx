"use client";

import { useState } from "react";
import Link from "next/link";
import { useParams, useRouter } from "next/navigation";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowRight, Plus, Truck, Banknote } from "lucide-react";
import { Button } from "@/components/ui/button";
import {
  PageShell,
  ContentCard,
  DataTable,
  DataTablePagination,
  EmptyState,
  LoadingState,
  toast,
  type ColumnDef,
} from "@/components/shared";
import { purchasesApi, type PurchaseInvoiceListItem } from "@/lib/api/purchases";
import { queryKeys } from "@/lib/query/keys";
import { formatCurrency, formatDate } from "@/lib/utils";
import {
  formatPurchaseBalanceDue,
  purchaseBalanceDueTone,
} from "@/lib/purchases/purchase-invoice-display";
import { PurchaseStatusChip } from "@/components/purchases/purchase-status-chip";
import { PurchaseInvoiceFormDialog } from "@/components/purchases/purchase-invoice-form-dialog";
import { SupplierFormDialog } from "@/components/purchases/supplier-form-dialog";
import { RecordSupplierRefundDialog } from "@/components/purchases/record-supplier-refund-dialog";
import { supplierDisplayName } from "@/lib/purchases/supplier-display-name";
import { usePermissions } from "@/hooks/use-permissions";
import { PartyGlBalanceLink } from "@/components/accounting/party-gl-balance-link";

export default function SupplierProfilePage() {
  const id = Number(useParams().id);
  const router = useRouter();
  const qc = useQueryClient();
  const { canWritePurchases } = usePermissions();
  const [historyPage, setHistoryPage] = useState(1);
  const [showPurchase, setShowPurchase] = useState(false);
  const [showEdit, setShowEdit] = useState(false);
  const [showRefund, setShowRefund] = useState(false);

  const { data: supplier, isLoading, isError } = useQuery({
    queryKey: queryKeys.purchases.supplierDetail(id),
    queryFn: () => purchasesApi.suppliers.get(id),
    enabled: !Number.isNaN(id),
  });

  const { data: history, isLoading: historyLoading } = useQuery({
    queryKey: queryKeys.purchases.supplierHistory(id, historyPage),
    queryFn: () => purchasesApi.suppliers.history(id, { page: historyPage, pageSize: 10 }),
    enabled: !Number.isNaN(id),
  });

  const { data: credit } = useQuery({
    queryKey: queryKeys.purchases.supplierCredit(id),
    queryFn: () => purchasesApi.suppliers.credit(id),
    enabled: !Number.isNaN(id),
  });

  const refundMutation = useMutation({
    mutationFn: (body: { paymentMethodId: number; amount: number; referenceNumber?: string }) =>
      purchasesApi.suppliers.refund(id, body),
    onSuccess: () => {
      toast.success("تم تسجيل الاسترداد النقدي");
      qc.invalidateQueries({ queryKey: queryKeys.purchases.all });
      setShowRefund(false);
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const historyCols: ColumnDef<PurchaseInvoiceListItem>[] = [
    {
      id: "num",
      header: "الفاتورة",
      cell: (r) => (
        <Link href={`/purchases/${r.id}`} className="text-primary hover:underline font-medium">
          {r.invoiceNumber}
        </Link>
      ),
    },
    { id: "date", header: "التاريخ", cell: (r) => r.invoiceDate },
    { id: "total", header: "الإجمالي", cell: (r) => formatCurrency(r.grandTotal) },
    {
      id: "due",
      header: "المتبقي",
      cell: (r) => (
        <span
          className={
            purchaseBalanceDueTone(r.status, r.balanceDue) === "due"
              ? "text-amber-700 dark:text-amber-400 font-medium"
              : "text-muted-foreground"
          }
        >
          {formatPurchaseBalanceDue(r.status, r.balanceDue)}
        </span>
      ),
    },
    {
      id: "st",
      header: "الحالة",
      cell: (r) => <PurchaseStatusChip status={r.status} balanceDue={r.balanceDue} />,
    },
  ];

  if (Number.isNaN(id)) {
    return <div className="text-center py-12 text-muted-foreground">معرّف غير صالح</div>;
  }
  if (isLoading) return <LoadingState label="جارٍ تحميل بيانات المورد..." />;
  if (isError || !supplier) {
    return (
      <div className="text-center py-12">
        <p className="text-muted-foreground">المورد غير موجود</p>
        <Button asChild variant="outline" className="mt-4">
          <Link href="/purchases">العودة للمشتريات</Link>
        </Button>
      </div>
    );
  }

  const availableCredit = credit?.availableCredit ?? 0;
  const canRefund = canWritePurchases && availableCredit > 0.01;

  return (
    <PageShell
      title={supplierDisplayName(supplier)}
      description={`رمز المورد: ${supplier.code}${supplier.nameAr && supplier.name !== supplier.nameAr ? ` · ${supplier.name}` : ""}`}
      actions={
        <div className="flex gap-2 flex-wrap">
          {canRefund && (
            <Button variant="outline" onClick={() => setShowRefund(true)}>
              <Banknote className="size-4" />
              استرداد نقدي
            </Button>
          )}
          <Button variant="outline" onClick={() => setShowEdit(true)}>
            تعديل
          </Button>
          <Button onClick={() => setShowPurchase(true)}>
            <Plus className="size-4" />
            فاتورة شراء
          </Button>
        </div>
      }
    >
      <div className="flex items-center gap-2 mb-4">
        <Button variant="ghost" size="icon" asChild>
          <Link href="/purchases">
            <ArrowRight className="h-5 w-5" />
          </Link>
        </Button>
        <span className="text-sm text-muted-foreground">المشتريات / الموردون</span>
      </div>

      {credit && (
        <div className="mb-4">
          <PartyGlBalanceLink
            label="رصيد دفتر الأستاذ (ذمم الموردين)"
            balance={credit.glBalance}
            partyKind="supplier"
            accountingHref="/accounting?tab=ledger"
          />
        </div>
      )}

      <div className="grid gap-4 md:grid-cols-5 mb-6">
        <ContentCard className="p-4">
          <p className="text-sm text-muted-foreground">المستحق</p>
          <p className={`text-xl font-bold ${supplier.balance > 0 ? "text-amber-700 dark:text-amber-400" : ""}`}>
            {formatCurrency(Math.max(0, supplier.balance))}
          </p>
        </ContentCard>
        <ContentCard className="p-4">
          <p className="text-sm text-muted-foreground">رصيد مسترد</p>
          <p className={`text-xl font-bold ${availableCredit > 0 ? "text-emerald-700 dark:text-emerald-400" : ""}`}>
            {formatCurrency(availableCredit)}
          </p>
        </ContentCard>
        <ContentCard className="p-4">
          <p className="text-sm text-muted-foreground">مدة السداد</p>
          <p className="text-xl font-bold">{supplier.paymentTermsDays} يوم</p>
        </ContentCard>
        <ContentCard className="p-4">
          <p className="text-sm text-muted-foreground">الجوال</p>
          <p className="text-lg font-medium" dir="ltr">
            {supplier.phone ?? "—"}
          </p>
        </ContentCard>
        <ContentCard className="p-4">
          <p className="text-sm text-muted-foreground">تاريخ الإضافة</p>
          <p className="text-lg font-medium">{formatDate(supplier.createdAt)}</p>
        </ContentCard>
      </div>

      <ContentCard title="بيانات التواصل" className="p-4 mb-6">
        <dl className="grid gap-3 sm:grid-cols-2 text-sm">
          <div>
            <dt className="text-muted-foreground">مسؤول التواصل</dt>
            <dd className="font-medium">{supplier.contactPerson ?? "—"}</dd>
          </div>
          <div>
            <dt className="text-muted-foreground">البريد</dt>
            <dd className="font-medium" dir="ltr">
              {supplier.email ?? "—"}
            </dd>
          </div>
          <div>
            <dt className="text-muted-foreground">الرقم الضريبي</dt>
            <dd className="font-medium" dir="ltr">
              {supplier.taxNumber ?? "—"}
            </dd>
          </div>
          <div className="sm:col-span-2">
            <dt className="text-muted-foreground">ملاحظات</dt>
            <dd>{supplier.notes ?? "—"}</dd>
          </div>
        </dl>
      </ContentCard>

      <ContentCard title="سجل فواتير الشراء" noPadding>
        <DataTable
          columns={historyCols}
          data={history?.items ?? []}
          getRowId={(r) => r.id}
          isLoading={historyLoading}
          emptyState={<EmptyState title="لا توجد فواتير لهذا المورد" icon={Truck} action={{ label: "فاتورة شراء", onClick: () => setShowPurchase(true) }} />}
        />
        {history && history.totalPages > 1 && (
          <DataTablePagination
            pagination={{
              page: history.page,
              pageSize: 10,
              totalItems: history.totalItems,
              totalPages: history.totalPages,
              hasNext: history.page < history.totalPages,
              hasPrevious: history.page > 1,
            }}
            onPageChange={setHistoryPage}
            itemLabel="فاتورة"
          />
        )}
      </ContentCard>

      {showPurchase && (
        <PurchaseInvoiceFormDialog
          open
          onOpenChange={setShowPurchase}
          supplierId={supplier.id}
          supplierName={supplier.nameAr ?? supplier.name}
          onSuccess={(invoiceId) => router.push(`/purchases/${invoiceId}`)}
        />
      )}

      <SupplierFormDialog open={showEdit} onOpenChange={setShowEdit} supplier={supplier} />

      <RecordSupplierRefundDialog
        open={showRefund}
        onOpenChange={setShowRefund}
        maxAmount={availableCredit}
        onConfirm={(body) => refundMutation.mutate(body)}
        loading={refundMutation.isPending}
      />
    </PageShell>
  );
}
