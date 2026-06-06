"use client";

import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Bell, Mail, MessageCircle, Clock, AlertTriangle, Play, CheckCheck, Wallet } from "lucide-react";
import {
  PageShell,
  ContentCard,
  KpiCard,
  StatsGrid,
  DataTable,
  toast,
  EmptyState,
  type ColumnDef,
} from "@/components/shared";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { notificationsApi, channelLabels, type NotificationItem, type NotificationTemplate, type ScheduledJob } from "@/lib/api/notifications";
import { queryKeys } from "@/lib/query/keys";
import { usePermissions } from "@/hooks/use-permissions";

export default function NotificationsPage() {
  const qc = useQueryClient();
  const { hasPermission } = usePermissions();
  const canManage = hasPermission("notifications:manage");
  const [tab, setTab] = useState("inbox");
  const [testForm, setTestForm] = useState({ channel: "1", email: "", phone: "", templateCode: "oil_change_due" });

  const { data: alerts } = useQuery({
    queryKey: queryKeys.notifications.alerts(),
    queryFn: () => notificationsApi.alerts(),
  });

  const { data: inbox } = useQuery({
    queryKey: queryKeys.notifications.inbox({}),
    queryFn: () => notificationsApi.list({ page: 1, pageSize: 30 }),
    enabled: tab === "inbox",
  });

  const { data: templates } = useQuery({
    queryKey: queryKeys.notifications.templates,
    queryFn: () => notificationsApi.templates(),
    enabled: tab === "templates" && canManage,
  });

  const { data: jobs } = useQuery({
    queryKey: queryKeys.notifications.jobs,
    queryFn: () => notificationsApi.jobs(),
    enabled: tab === "jobs" && canManage,
  });

  const markRead = useMutation({
    mutationFn: (id: number) => notificationsApi.markRead(id),
    onSuccess: () => qc.invalidateQueries({ queryKey: queryKeys.notifications.all }),
  });

  const markAll = useMutation({
    mutationFn: () => notificationsApi.markAllRead(),
    onSuccess: (r) => {
      toast.success(`تم تعليم ${r.marked} إشعار كمقروء`);
      qc.invalidateQueries({ queryKey: queryKeys.notifications.all });
    },
  });

  const runJobs = useMutation({
    mutationFn: (code?: string) => notificationsApi.runJobs(code),
    onSuccess: (msg) => {
      toast.success(msg ?? "تم التشغيل");
      qc.invalidateQueries({ queryKey: queryKeys.notifications.jobs });
      qc.invalidateQueries({ queryKey: queryKeys.notifications.all });
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const sendTest = useMutation({
    mutationFn: () =>
      notificationsApi.sendTest({
        channel: Number(testForm.channel),
        emailTo: testForm.email || undefined,
        phoneTo: testForm.phone || undefined,
        templateCode: testForm.templateCode || undefined,
      }),
    onSuccess: () => {
      toast.success("تم إرسال الإشعار التجريبي");
      qc.invalidateQueries({ queryKey: queryKeys.notifications.all });
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const inboxCols: ColumnDef<NotificationItem>[] = [
    { id: "title", header: "العنوان", cell: (r) => <span className={r.status === 2 ? "font-medium" : "text-muted-foreground"}>{r.title}</span> },
    { id: "body", header: "التفاصيل", cell: (r) => <span className="text-sm text-muted-foreground line-clamp-1">{r.body}</span> },
    { id: "date", header: "التاريخ", cell: (r) => new Date(r.createdAt).toLocaleString("ar-SA") },
    {
      id: "act",
      header: "",
      cell: (r) =>
        r.status === 2 ? (
          <Button size="sm" variant="ghost" onClick={() => markRead.mutate(r.id)}>
            <CheckCheck className="size-4" />
          </Button>
        ) : null,
    },
  ];

  const tplCols: ColumnDef<NotificationTemplate>[] = [
    { id: "code", header: "الرمز", cell: (r) => r.code },
    { id: "name", header: "الاسم", cell: (r) => r.nameAr ?? r.name },
    { id: "ch", header: "القناة", cell: (r) => channelLabels[r.channel] ?? r.channel },
    { id: "active", header: "نشط", cell: (r) => (r.isActive ? "نعم" : "لا") },
  ];

  const jobCols: ColumnDef<ScheduledJob>[] = [
    { id: "code", header: "المهمة", cell: (r) => r.nameAr ?? r.name },
    { id: "interval", header: "كل (دقيقة)", cell: (r) => r.intervalMinutes },
    { id: "next", header: "التشغيل القادم", cell: (r) => (r.nextRunAt ? new Date(r.nextRunAt).toLocaleString("ar-SA") : "—") },
    { id: "last", header: "آخر تشغيل", cell: (r) => r.lastMessage ?? "—" },
    { id: "on", header: "مفعّل", cell: (r) => <Badge variant={r.isEnabled ? "secondary" : "outline"}>{r.isEnabled ? "نعم" : "لا"}</Badge> },
  ];

  return (
    <PageShell title="الإشعارات" description="تذكيرات واتساب، بريد، مخزون منخفض، مواعيد الصيانة والمهام المجدولة">
      <StatsGrid>
        <KpiCard title="غير مقروء" value={alerts?.unreadInApp ?? 0} icon={Bell} />
        <KpiCard title="مخزون منخفض" value={alerts?.lowStockCount ?? 0} icon={AlertTriangle} />
        <KpiCard title="مستحقات قريبة" value={alerts?.apDueSoon ?? 0} icon={Wallet} />
        <KpiCard title="مستحقات متأخرة" value={alerts?.apOverdue ?? 0} icon={AlertTriangle} accent="amber" />
        <KpiCard title="زيت قريب" value={alerts?.oilChangeDueSoon ?? 0} icon={Clock} />
        <KpiCard title="زيت متأخر" value={alerts?.oilChangeOverdue ?? 0} icon={AlertTriangle} />
      </StatsGrid>

      <Tabs value={tab} onValueChange={setTab}>
        <TabsList className="flex flex-wrap h-auto gap-1">
          <TabsTrigger value="inbox"><Bell className="size-4 ml-1" />صندوق الوارد</TabsTrigger>
          {canManage && <TabsTrigger value="templates"><Mail className="size-4 ml-1" />القوالب</TabsTrigger>}
          {canManage && <TabsTrigger value="jobs"><Clock className="size-4 ml-1" />مهام مجدولة</TabsTrigger>}
          {canManage && <TabsTrigger value="test"><MessageCircle className="size-4 ml-1" />تجربة</TabsTrigger>}
        </TabsList>

        <TabsContent value="inbox" className="mt-4 space-y-4">
          <div className="flex gap-2">
            <Button variant="outline" size="sm" onClick={() => markAll.mutate()} disabled={markAll.isPending}>
              <CheckCheck className="size-4 ml-1" />تعليم الكل كمقروء
            </Button>
          </div>
          <DataTable<NotificationItem>
            columns={inboxCols}
            data={inbox?.items ?? []}
            getRowId={(r) => r.id}
            emptyState={<EmptyState title="لا توجد إشعارات" icon={Bell} />}
          />
        </TabsContent>

        <TabsContent value="templates" className="mt-4">
          <DataTable<NotificationTemplate>
            columns={tplCols}
            data={templates ?? []}
            getRowId={(r) => r.id}
            emptyState={<EmptyState title="لا توجد قوالب" />}
          />
          <p className="text-xs text-muted-foreground mt-2">استخدم {"{{placeholder}}"} في نص القالب — مثل {"{{plate}}"} و {"{{customerName}}"}</p>
        </TabsContent>

        <TabsContent value="jobs" className="mt-4 space-y-4">
          <Button onClick={() => runJobs.mutate(undefined)} disabled={runJobs.isPending}>
            <Play className="size-4 ml-1" />تشغيل المهام المستحقة الآن
          </Button>
          <DataTable<ScheduledJob>
            columns={jobCols}
            data={jobs ?? []}
            getRowId={(r) => r.id}
            emptyState={<EmptyState title="لا توجد مهام" icon={Clock} />}
          />
        </TabsContent>

        <TabsContent value="test" className="mt-4">
          <ContentCard title="إرسال تجريبي" className="max-w-md space-y-3">
            <div>
              <Label>القناة</Label>
              <select className="w-full border rounded-md p-2" value={testForm.channel} onChange={(e) => setTestForm({ ...testForm, channel: e.target.value })}>
                <option value="1">داخل التطبيق</option>
                <option value="2">بريد</option>
                <option value="3">واتساب</option>
              </select>
            </div>
            <div><Label>قالب</Label><Input value={testForm.templateCode} onChange={(e) => setTestForm({ ...testForm, templateCode: e.target.value })} /></div>
            <div><Label>بريد</Label><Input value={testForm.email} onChange={(e) => setTestForm({ ...testForm, email: e.target.value })} /></div>
            <div><Label>واتساب</Label><Input value={testForm.phone} onChange={(e) => setTestForm({ ...testForm, phone: e.target.value })} placeholder="9665..." /></div>
            <Button onClick={() => sendTest.mutate()} disabled={sendTest.isPending}>إرسال</Button>
            <p className="text-xs text-muted-foreground">في التطوير: البريد والواتساب يُسجّلان في سجل API (فعّل الإرسال الحقيقي من الإعدادات لاحقاً).</p>
          </ContentCard>
        </TabsContent>
      </Tabs>
    </PageShell>
  );
}
