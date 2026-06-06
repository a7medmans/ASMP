"use client";

import { useState } from "react";
import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { use } from "react";
import { parseRouteNumericId } from "@/lib/routing/parse-route-id";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowRight, Loader2, Trash2 } from "lucide-react";

import { customersApi } from "@/lib/api/customers";
import { queryKeys } from "@/lib/query/keys";
import { Button } from "@/components/ui/button";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { ConfirmDialog, LoadingState, toast } from "@/components/shared";
import { CustomerProfileHeader } from "@/components/customers/customer-profile-header";
import { CustomerReceivablesCard } from "@/components/customers/customer-receivables-card";
import { CustomerCollectPaymentDialog } from "@/components/customers/customer-collect-payment-dialog";
import { CustomerNotesPanel } from "@/components/customers/customer-notes-panel";
import { CustomerActivityTimeline } from "@/components/customers/customer-activity-timeline";
import { CustomerWorkTimeline, customerWorkTimelineKeys } from "@/components/customers/customer-work-timeline";
import { CustomerFormDialog } from "@/components/customers/customer-form-dialog";
import { SalesEntityInvoicesPanel } from "@/components/sales/sales-entity-invoices-panel";

export default function CustomerProfilePage({ params }: PageProps<"/customers/[id]">) {
  const { id } = use(params);
  const pathname = usePathname();
  const customerId = parseRouteNumericId(id, pathname, "customers");
  const router = useRouter();
  const queryClient = useQueryClient();
  const [showEdit, setShowEdit] = useState(false);
  const [showDelete, setShowDelete] = useState(false);
  const [showCollect, setShowCollect] = useState(false);

  const { data: profile, isLoading, isError } = useQuery({
    queryKey: queryKeys.customers.profile(customerId),
    queryFn: () => customersApi.profile(customerId),
    enabled: !Number.isNaN(customerId),
  });

  const deleteMutation = useMutation({
    mutationFn: () => customersApi.delete(customerId),
    onSuccess: () => {
      toast.success("تم حذف العميل");
      queryClient.invalidateQueries({ queryKey: queryKeys.customers.all });
      router.push("/customers");
    },
    onError: (e: Error) => toast.error(e.message),
  });

  if (Number.isNaN(customerId)) {
    return <div className="text-center py-12 text-muted-foreground">معرّف غير صالح</div>;
  }

  if (isLoading) return <LoadingState label="جارٍ تحميل ملف العميل..." />;
  if (isError || !profile) {
    return (
      <div className="text-center py-12 space-y-4">
        <p className="text-muted-foreground">العميل غير موجود</p>
        <Button asChild variant="outline">
          <Link href="/customers">العودة للقائمة</Link>
        </Button>
      </div>
    );
  }

  const { customer, receivables } = profile;

  const refreshProfile = () => {
    queryClient.invalidateQueries({ queryKey: queryKeys.customers.profile(customerId) });
    queryClient.invalidateQueries({ queryKey: customerWorkTimelineKeys.all(customerId) });
    queryClient.invalidateQueries({ queryKey: queryKeys.sales.invoices({ customerId }) });
  };

  return (
    <div className="space-y-6">
      <Button asChild variant="ghost" size="sm" className="gap-2 -ms-2">
        <Link href="/customers">
          <ArrowRight className="size-4" />
          العودة للعملاء
        </Link>
      </Button>

      <CustomerProfileHeader
        customer={customer}
        receivables={receivables}
        onEdit={() => setShowEdit(true)}
        onDelete={() => setShowDelete(true)}
      />

      <CustomerReceivablesCard
        customerId={customerId}
        creditLimit={customer.creditLimit}
        receivables={receivables}
        onRecordPayment={() => setShowCollect(true)}
      />

      <Tabs defaultValue="overview" className="w-full">
        <TabsList>
          <TabsTrigger value="overview">نظرة عامة</TabsTrigger>
          <TabsTrigger value="work">سجل العمل ({profile.totalWorkEvents})</TabsTrigger>
          <TabsTrigger value="notes">الملاحظات ({profile.totalNotes})</TabsTrigger>
          <TabsTrigger value="audit">سجل التعديلات ({profile.totalActivities})</TabsTrigger>
          <TabsTrigger value="invoices">الفواتير ({profile.totalInvoices})</TabsTrigger>
        </TabsList>

        <TabsContent value="overview">
          <div className="rounded-xl border bg-card p-5 space-y-3 max-w-xl">
            <h3 className="font-semibold">معلومات إضافية</h3>
            {customer.taxNumber && (
              <Row label="الرقم الضريبي" value={customer.taxNumber} ltr />
            )}
            {customer.notes && (
              <div>
                <p className="text-xs text-muted-foreground mb-1">ملاحظات عامة</p>
                <p className="text-sm whitespace-pre-wrap">{customer.notes}</p>
              </div>
            )}
            {!customer.taxNumber && !customer.notes && (
              <p className="text-sm text-muted-foreground">لا توجد معلومات إضافية</p>
            )}
          </div>
        </TabsContent>

        <TabsContent value="work">
          <CustomerWorkTimeline customerId={customerId} />
        </TabsContent>

        <TabsContent value="notes">
          <CustomerNotesPanel customerId={customerId} initialNotes={profile.notes} />
        </TabsContent>

        <TabsContent value="audit">
          <CustomerActivityTimeline
            customerId={customerId}
            initialActivity={profile.recentActivity}
            title="سجل التعديلات"
            description="تغييرات الملف والملاحظات"
          />
        </TabsContent>

        <TabsContent value="invoices">
          <SalesEntityInvoicesPanel customerId={customerId} />
        </TabsContent>
      </Tabs>

      {showEdit && (
        <CustomerFormDialog
          open={showEdit}
          onOpenChange={setShowEdit}
          customer={customer}
          onSuccess={() => {
            queryClient.invalidateQueries({ queryKey: queryKeys.customers.profile(customerId) });
          }}
        />
      )}

      <ConfirmDialog
        open={showDelete}
        onOpenChange={setShowDelete}
        title="حذف العميل"
        description={`هل أنت متأكد من حذف «${customer.displayName}»؟ لا يمكن التراجع.`}
        confirmText="حذف"
        confirmIcon={deleteMutation.isPending ? <Loader2 className="size-4 animate-spin" /> : <Trash2 className="size-4" />}
        destructive
        loading={deleteMutation.isPending}
        onConfirm={() => deleteMutation.mutate()}
      />

      <CustomerCollectPaymentDialog
        customerId={customerId}
        open={showCollect}
        onOpenChange={setShowCollect}
        onSuccess={refreshProfile}
      />
    </div>
  );
}

function Row({ label, value, ltr }: { label: string; value: string; ltr?: boolean }) {
  return (
    <div>
      <p className="text-xs text-muted-foreground mb-0.5">{label}</p>
      <p className="text-sm font-medium" dir={ltr ? "ltr" : undefined}>{value}</p>
    </div>
  );
}
