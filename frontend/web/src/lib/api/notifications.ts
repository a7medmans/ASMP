import { api, unwrapApiData, type ApiPagedResponse } from "./client";

export type NotificationItem = {
  id: number;
  publicId: string;
  type: number;
  channel: number;
  priority: number;
  status: number;
  title: string;
  body: string;
  createdAt: string;
  readAt?: string | null;
  referenceType?: string | null;
  referenceId?: number | null;
};

export type NotificationTemplate = {
  id: number;
  code: string;
  name: string;
  nameAr?: string | null;
  notificationType: number;
  channel: number;
  subjectTemplate?: string | null;
  bodyTemplate: string;
  isActive: boolean;
};

export type ScheduledJob = {
  id: number;
  jobCode: string;
  name: string;
  nameAr?: string | null;
  intervalMinutes: number;
  isEnabled: boolean;
  lastRunAt?: string | null;
  nextRunAt?: string | null;
  lastStatus?: number | null;
  lastMessage?: string | null;
};

export type NotificationAlerts = {
  lowStockCount: number;
  oilChangeDueSoon: number;
  oilChangeOverdue: number;
  promisedOrdersToday: number;
  unreadInApp: number;
  apDueSoon?: number;
  apOverdue?: number;
};

export const channelLabels: Record<number, string> = {
  1: "داخل التطبيق",
  2: "بريد",
  3: "واتساب",
};

export const notificationsApi = {
  list: (params?: { page?: number; pageSize?: number; unreadOnly?: boolean }) =>
    api.get<ApiPagedResponse<NotificationItem>>("/notifications", { params }).then((r) => r.data),

  unreadCount: () => unwrapApiData(api.get<number>("/notifications/unread-count")),

  alerts: (branchId?: number) =>
    unwrapApiData(api.get<NotificationAlerts>("/notifications/alerts", { params: { branchId } })),

  markRead: (id: number) => api.post(`/notifications/${id}/read`),
  markAllRead: () => api.post<{ marked: number }>("/notifications/read-all").then((r) => r.data),

  templates: () => unwrapApiData(api.get<NotificationTemplate[]>("/notifications/templates")),

  updateTemplate: (id: number, body: { name: string; nameAr?: string; subjectTemplate?: string; bodyTemplate: string; isActive: boolean }) =>
    api.put(`/notifications/templates/${id}`, body),

  jobs: () => unwrapApiData(api.get<ScheduledJob[]>("/notifications/jobs")),

  updateJob: (id: number, body: { intervalMinutes: number; isEnabled: boolean }) =>
    api.put(`/notifications/jobs/${id}`, body),

  runJobs: (jobCode?: string) =>
    unwrapApiData(api.post<string>("/notifications/jobs/run", null, { params: { jobCode } })),

  sendTest: (body: { channel: number; emailTo?: string; phoneTo?: string; templateCode?: string }) =>
    api.post("/notifications/test", body),
};
