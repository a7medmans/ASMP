"use client";

import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Wrench, Car, ClipboardList, Settings2, Play, Package, FileText } from "lucide-react";
import {
  PageShell,
  ContentCard,
  KpiCard,
  StatsGrid,
  DataTable,
  SearchInput,
  EmptyState,
  toast,
  type ColumnDef,
} from "@/components/shared";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import {
  workshopApi,
  orderStatusLabels,
  visitStatusLabels,
  orderPriorityLabels,
  type ServiceOrderListItem,
  type VisitListItem,
  type ServiceOrderDetail,
} from "@/lib/api/workshop";
import { queryKeys } from "@/lib/query/keys";
import { formatCurrency } from "@/lib/utils";
import { useDebounce } from "@/hooks/use-debounce";
import { useAuthStore } from "@/store/auth-store";

export default function WorkshopPage() {
  const qc = useQueryClient();
  const canFetch = useAuthStore((s) => s.isAuthenticated());
  const [tab, setTab] = useState("dashboard");
  const [search, setSearch] = useState("");
  const debouncedSearch = useDebounce(search);
  const [selectedOrderId, setSelectedOrderId] = useState<number | null>(null);

  const [checkIn, setCheckIn] = useState({ customerId: "", vehicleId: "", mileage: "", complaint: "" });
  const [newOrderVisitId, setNewOrderVisitId] = useState("");
  const [lineForm, setLineForm] = useState({ catalogServiceId: "", quantity: "1", unitPrice: "" });

  const { data: dashboard } = useQuery({
    queryKey: queryKeys.workshop.dashboard({}),
    queryFn: () => workshopApi.dashboard(),
    enabled: canFetch,
  });

  const { data: visits } = useQuery({
    queryKey: queryKeys.workshop.visits({ search: debouncedSearch }),
    queryFn: () => workshopApi.visits.list({ page: 1, pageSize: 20, search: debouncedSearch || undefined, activeOnly: true }),
    enabled: tab === "visits" || tab === "checkin",
  });

  const { data: orders } = useQuery({
    queryKey: queryKeys.workshop.orders({ search: debouncedSearch }),
    queryFn: () => workshopApi.orders.list({ page: 1, pageSize: 20, search: debouncedSearch || undefined }),
    enabled: tab === "orders" || tab === "dashboard",
  });

  const { data: orderDetail } = useQuery({
    queryKey: queryKeys.workshop.orderDetail(selectedOrderId ?? 0),
    queryFn: () => workshopApi.orders.get(selectedOrderId!),
    enabled: !!selectedOrderId,
  });

  const { data: services } = useQuery({
    queryKey: queryKeys.workshop.services,
    queryFn: () => workshopApi.services.list(),
    enabled: tab === "services" || !!selectedOrderId,
  });

  const checkInMutation = useMutation({
    mutationFn: () =>
      workshopApi.visits.checkIn({
        customerId: Number(checkIn.customerId),
        vehicleId: Number(checkIn.vehicleId),
        mileageIn: checkIn.mileage ? Number(checkIn.mileage) : undefined,
        customerComplaint: checkIn.complaint || undefined,
      }),
    onSuccess: () => {
      toast.success("تم تسجيل دخول المركبة");
      qc.invalidateQueries({ queryKey: queryKeys.workshop.all });
      setCheckIn({ customerId: "", vehicleId: "", mileage: "", complaint: "" });
      setTab("visits");
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const createOrder = useMutation({
    mutationFn: () => workshopApi.orders.create({ visitId: Number(newOrderVisitId), priority: 2 }),
    onSuccess: (o) => {
      toast.success("تم إنشاء أمر الخدمة");
      qc.invalidateQueries({ queryKey: queryKeys.workshop.all });
      setSelectedOrderId((o as ServiceOrderDetail).id);
      setTab("orders");
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const updateStatus = useMutation({
    mutationFn: ({ id, status }: { id: number; status: number }) => workshopApi.orders.updateStatus(id, status),
    onSuccess: () => {
      toast.success("تم تحديث الحالة");
      qc.invalidateQueries({ queryKey: queryKeys.workshop.all });
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const addLine = useMutation({
    mutationFn: (orderId: number) =>
      workshopApi.orders.addLine(orderId, {
        lineType: 1,
        catalogServiceId: Number(lineForm.catalogServiceId),
        description: services?.find((s) => s.id === Number(lineForm.catalogServiceId))?.name ?? "خدمة",
        quantity: Number(lineForm.quantity),
        unitPrice: Number(lineForm.unitPrice) || 0,
      }),
    onSuccess: () => {
      toast.success("تمت إضافة البند");
      qc.invalidateQueries({ queryKey: queryKeys.workshop.all });
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const consumeParts = useMutation({
    mutationFn: (id: number) => workshopApi.orders.consumeParts(id),
    onSuccess: () => {
      toast.success("تم صرف القطع من المخزون");
      qc.invalidateQueries({ queryKey: queryKeys.workshop.all });
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const createInvoice = useMutation({
    mutationFn: (id: number) => workshopApi.orders.invoice(id),
    onSuccess: (res) => {
      toast.success(`تم إنشاء الفاتورة #${res.invoiceId ?? ""}`);
      qc.invalidateQueries({ queryKey: queryKeys.workshop.all });
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const visitCols: ColumnDef<VisitListItem>[] = [
    { id: "num", header: "رقم الزيارة", cell: (r) => r.visitNumber },
    { id: "cust", header: "العميل", cell: (r) => r.customerName },
    { id: "plate", header: "اللوحة", cell: (r) => r.vehiclePlate },
    { id: "status", header: "الحالة", cell: (r) => <Badge variant="secondary">{visitStatusLabels[r.status] ?? r.status}</Badge> },
    { id: "orders", header: "أوامر", cell: (r) => r.serviceOrderCount },
    {
      id: "act",
      header: "",
      cell: (r) => (
        <Button size="sm" variant="outline" onClick={() => { setNewOrderVisitId(String(r.id)); setTab("orders"); }}>
          أمر خدمة
        </Button>
      ),
    },
  ];

  const orderCols: ColumnDef<ServiceOrderListItem>[] = [
    { id: "num", header: "رقم الأمر", cell: (r) => r.orderNumber },
    { id: "plate", header: "المركبة", cell: (r) => r.vehiclePlate },
    { id: "cust", header: "العميل", cell: (r) => r.customerName },
    { id: "tech", header: "الفني", cell: (r) => r.technicianName ?? "—" },
    { id: "status", header: "الحالة", cell: (r) => <Badge>{orderStatusLabels[r.status] ?? r.status}</Badge> },
    { id: "total", header: "الإجمالي", cell: (r) => formatCurrency(r.grandTotal) },
    {
      id: "open",
      header: "",
      cell: (r) => (
        <Button size="sm" variant="ghost" onClick={() => setSelectedOrderId(r.id)}>
          تفاصيل
        </Button>
      ),
    },
  ];

  return (
    <PageShell title="مركز الخدمة" description="تسجيل المركبات، أوامر الخدمة، الفنيين، الفحص والمخزون">
      <Tabs value={tab} onValueChange={setTab}>
        <TabsList className="flex flex-wrap h-auto gap-1">
          <TabsTrigger value="dashboard"><Wrench className="size-4 ml-1" />لوحة مركز الخدمة</TabsTrigger>
          <TabsTrigger value="checkin"><Car className="size-4 ml-1" />تسجيل دخول</TabsTrigger>
          <TabsTrigger value="visits"><ClipboardList className="size-4 ml-1" />الزيارات</TabsTrigger>
          <TabsTrigger value="orders"><Settings2 className="size-4 ml-1" />أوامر الخدمة</TabsTrigger>
          <TabsTrigger value="services"><Package className="size-4 ml-1" />كتالوج الخدمات</TabsTrigger>
        </TabsList>

        <TabsContent value="dashboard" className="space-y-4 mt-4">
          <StatsGrid>
            <KpiCard title="زيارات نشطة" value={dashboard?.activeVisits ?? 0} icon={Car} />
            <KpiCard title="أوامر مفتوحة" value={dashboard?.openServiceOrders ?? 0} icon={ClipboardList} />
            <KpiCard title="قيد التنفيذ" value={dashboard?.inProgressOrders ?? 0} icon={Play} />
            <KpiCard title="مكتمل اليوم" value={dashboard?.completedToday ?? 0} icon={FileText} />
          </StatsGrid>
          <div className="grid md:grid-cols-2 gap-4">
            <ContentCard title="حالة الرافعات">
              <ul className="space-y-2 text-sm">
                {(dashboard?.bays ?? []).map((b) => (
                  <li key={b.bayId} className="flex justify-between">
                    <span>{b.name}</span>
                    <Badge variant={b.isOccupied ? "destructive" : "secondary"}>
                      {b.isOccupied ? b.currentOrderNumber ?? "مشغول" : "متاح"}
                    </Badge>
                  </li>
                ))}
              </ul>
            </ContentCard>
            <ContentCard title="أحدث الأوامر">
              <DataTable<ServiceOrderListItem> columns={orderCols} data={orders?.items ?? []} getRowId={(r) => r.id} emptyState={<EmptyState title="لا توجد أوامر" />} />
            </ContentCard>
          </div>
        </TabsContent>

        <TabsContent value="checkin" className="mt-4">
          <ContentCard title="تسجيل دخول مركبة" className="max-w-lg space-y-4">
            <div><Label>رقم العميل</Label><Input value={checkIn.customerId} onChange={(e) => setCheckIn({ ...checkIn, customerId: e.target.value })} placeholder="ID من صفحة العملاء" /></div>
            <div><Label>رقم المركبة</Label><Input value={checkIn.vehicleId} onChange={(e) => setCheckIn({ ...checkIn, vehicleId: e.target.value })} /></div>
            <div><Label>عداد الكيلومترات</Label><Input value={checkIn.mileage} onChange={(e) => setCheckIn({ ...checkIn, mileage: e.target.value })} type="number" /></div>
            <div><Label>شكوى العميل</Label><Input value={checkIn.complaint} onChange={(e) => setCheckIn({ ...checkIn, complaint: e.target.value })} /></div>
            <Button onClick={() => checkInMutation.mutate()} disabled={checkInMutation.isPending}>تسجيل الدخول</Button>
          </ContentCard>
        </TabsContent>

        <TabsContent value="visits" className="mt-4 space-y-4">
          <SearchInput value={search} onChange={setSearch} placeholder="بحث برقم الزيارة أو اللوحة..." />
          <DataTable<VisitListItem> columns={visitCols} data={visits?.items ?? []} getRowId={(r) => r.id} isLoading={!visits} emptyState={<EmptyState title="لا توجد زيارات نشطة" icon={Car} />} />
        </TabsContent>

        <TabsContent value="orders" className="mt-4 space-y-4">
          <ContentCard className="flex flex-wrap gap-3 items-end">
            <div><Label>زيارة (ID)</Label><Input className="w-32" value={newOrderVisitId} onChange={(e) => setNewOrderVisitId(e.target.value)} /></div>
            <Button onClick={() => createOrder.mutate()} disabled={!newOrderVisitId}>إنشاء أمر خدمة</Button>
          </ContentCard>
          <SearchInput value={search} onChange={setSearch} placeholder="بحث..." />
          <div className="grid lg:grid-cols-2 gap-4">
            <DataTable<ServiceOrderListItem> columns={orderCols} data={orders?.items ?? []} getRowId={(r) => r.id} emptyState={<EmptyState title="لا توجد أوامر" />} />
            {selectedOrderId && orderDetail && (
              <ContentCard title={`أمر ${orderDetail.orderNumber}`} className="space-y-3">
                <div className="flex flex-wrap gap-2">
                  <Badge>{orderStatusLabels[orderDetail.status]}</Badge>
                  <Badge variant="outline">{orderPriorityLabels[orderDetail.priority]}</Badge>
                  <span className="text-sm text-muted-foreground">{orderDetail.vehiclePlate} — {orderDetail.customerName}</span>
                </div>
                <p className="font-medium">{formatCurrency(orderDetail.grandTotal)}</p>
                <div className="flex flex-wrap gap-2">
                  {[3, 4, 7].map((s) => (
                    <Button key={s} size="sm" variant="outline" onClick={() => updateStatus.mutate({ id: orderDetail.id, status: s })}>
                      {orderStatusLabels[s]}
                    </Button>
                  ))}
                  <Button size="sm" onClick={() => consumeParts.mutate(orderDetail.id)}>صرف قطع</Button>
                  <Button size="sm" variant="secondary" onClick={() => createInvoice.mutate(orderDetail.id)} disabled={!!orderDetail.salesInvoiceId}>
                    فاتورة
                  </Button>
                </div>
                <div className="border-t pt-3 space-y-2">
                  <Label>إضافة خدمة من الكتالوج</Label>
                  <select className="w-full border rounded-md p-2 text-sm" value={lineForm.catalogServiceId} onChange={(e) => {
                    const svc = services?.find((s) => s.id === Number(e.target.value));
                    setLineForm({ catalogServiceId: e.target.value, quantity: "1", unitPrice: svc ? String(svc.defaultPrice) : "" });
                  }}>
                    <option value="">اختر خدمة</option>
                    {(services ?? []).map((s) => <option key={s.id} value={s.id}>{s.nameAr ?? s.name}</option>)}
                  </select>
                  <Button size="sm" disabled={!lineForm.catalogServiceId} onClick={() => addLine.mutate(orderDetail.id)}>إضافة بند</Button>
                </div>
                <ul className="text-sm space-y-1">
                  {orderDetail.lines.map((l) => (
                    <li key={l.id} className="flex justify-between">
                      <span>{l.description}</span>
                      <span>{formatCurrency(l.lineTotal)}</span>
                    </li>
                  ))}
                </ul>
                {orderDetail.laborEntries.length > 0 && (
                  <div className="text-xs text-muted-foreground">
                    سجلات وقت: {orderDetail.laborEntries.map((t) => `${t.technicianName} (${t.hours?.toFixed(1) ?? "جاري"} س)`).join(" · ")}
                  </div>
                )}
                {orderDetail.statusHistory.length > 0 && (
                  <div className="text-xs border-t pt-2">
                    {orderDetail.statusHistory.slice(0, 5).map((h) => (
                      <div key={h.id}>{orderStatusLabels[h.toStatus]} — {new Date(h.changedAt).toLocaleString("ar-SA")}</div>
                    ))}
                  </div>
                )}
              </ContentCard>
            )}
          </div>
        </TabsContent>

        <TabsContent value="services" className="mt-4">
          <DataTable
            columns={[
              { id: "code", header: "الرمز", cell: (r) => r.code },
              { id: "name", header: "الخدمة", cell: (r) => r.nameAr ?? r.name },
              { id: "price", header: "السعر", cell: (r) => formatCurrency(r.defaultPrice) },
              { id: "hours", header: "ساعات", cell: (r) => r.defaultHours },
            ]}
            data={services ?? []}
            getRowId={(r) => r.id}
            emptyState={<EmptyState title="لا توجد خدمات" icon={Package} />}
          />
        </TabsContent>
      </Tabs>
    </PageShell>
  );
}
