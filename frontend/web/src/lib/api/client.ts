import axios, { AxiosError, AxiosInstance, AxiosResponse, InternalAxiosRequestConfig } from "axios";
import { authApi } from "./auth";
import { useAuthStore } from "@/store/auth-store";

export const API_BASE_URL =
  process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5050";

export const api: AxiosInstance = axios.create({
  baseURL: `${API_BASE_URL}/api/v1`,
  headers: { "Content-Type": "application/json" },
  timeout: 30_000,
});

export type ApiResponse<T> = {
  success: boolean;
  data: T;
  message?: string | null;
  error?: { code: string; detail: string; status: number } | null;
  meta?: { correlationId?: string; apiVersion: string; timestamp: string } | null;
};

export type ApiPagedResponse<T> = {
  success: boolean;
  items: T[];
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
  hasNext: boolean;
  hasPrevious: boolean;
  meta?: { correlationId?: string; apiVersion: string; timestamp: string } | null;
};

let refreshPromise: Promise<string | null> | null = null;

async function refreshAccessToken(): Promise<string | null> {
  const { refreshToken, refreshTokenExpiresAt, setSession, logout } = useAuthStore.getState();
  if (!refreshToken) return null;
  if (refreshTokenExpiresAt && new Date(refreshTokenExpiresAt).getTime() <= Date.now()) {
    logout();
    return null;
  }

  try {
    const branchId = useAuthStore.getState().user?.branchId ?? null;
    const data = await authApi.refresh({ refreshToken, branchId });
    setSession(
      data.accessToken,
      data.refreshToken,
      data.user,
      data.accessTokenExpiresAt,
      data.refreshTokenExpiresAt,
    );
    return data.accessToken;
  } catch {
    logout();
    return null;
  }
}

api.interceptors.request.use((config) => {
  if (typeof window !== "undefined") {
    const token = useAuthStore.getState().accessToken;
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
  }
  return config;
});

api.interceptors.response.use(
  (res: AxiosResponse) => {
    const body = res.data;
    if (body && typeof body === "object" && "success" in body) {
      if (body.success === false && body.error) {
        return Promise.reject(
          new ApiError(body.error.detail, body.error.status, body.error.code),
        );
      }
      if ("items" in body && Array.isArray(body.items)) {
        res.data = body;
        return res;
      }
      if ("data" in body) {
        if (body.data === undefined || body.data === null) {
          return Promise.reject(
            new ApiError("استجابة فارغة من الخادم", res.status, "EmptyResponse"),
          );
        }
        res.data = body.data;
        return res;
      }
    }
    return res;
  },
  async (error: AxiosError<ApiResponse<unknown>>) => {
    const original = error.config as InternalAxiosRequestConfig & { _retry?: boolean };
    const isAuthRoute =
      original?.url?.includes("/auth/login") ||
      original?.url?.includes("/auth/refresh");

    if (
      error.response?.status === 401 &&
      typeof window !== "undefined" &&
      original &&
      !original._retry &&
      !isAuthRoute
    ) {
      original._retry = true;
      if (!refreshPromise) {
        refreshPromise = refreshAccessToken().finally(() => {
          refreshPromise = null;
        });
      }
      const newToken = await refreshPromise;
      if (newToken) {
        original.headers.Authorization = `Bearer ${newToken}`;
        return api(original);
      }
    }

    if (error.response?.status === 401 && typeof window !== "undefined") {
      const path = window.location.pathname;
      if (!path.startsWith("/login")) {
        useAuthStore.getState().logout();
        window.location.href = "/login";
      }
    }
    return Promise.reject(toApiError(error));
  },
);

/** Unwraps API envelope and rejects empty payloads (safe for TanStack Query). */
export async function unwrapApiData<T>(
  request: Promise<AxiosResponse<T | ApiResponse<T>>>,
): Promise<T> {
  const res = await request;
  let payload: unknown = res.data;

  if (
    payload &&
    typeof payload === "object" &&
    "success" in payload &&
    (payload as ApiResponse<T>).success === true &&
    "data" in payload
  ) {
    payload = (payload as ApiResponse<T>).data;
  }

  if (payload === undefined || payload === null) {
    throw new ApiError("استجابة فارغة من الخادم", res.status, "EmptyResponse");
  }

  return payload as T;
}

export class ApiError extends Error {
  status: number;
  code: string;
  constructor(message: string, status: number, code: string) {
    super(message);
    this.status = status;
    this.code = code;
  }
}

function toApiError(error: AxiosError<ApiResponse<unknown>>): ApiError {
  const data = error.response?.data;
  const status = error.response?.status ?? 0;
  if (data?.error) {
    return new ApiError(data.error.detail, data.error.status, data.error.code);
  }
  if (status === 403) {
    return new ApiError("ليس لديك صلاحية لتنفيذ هذا الإجراء", status, "Forbidden");
  }
  if (status === 404) {
    return new ApiError("المورد أو الصفحة المطلوبة غير موجودة", status, "NotFound");
  }
  const message = error.message ?? "حدث خطأ غير متوقع";
  return new ApiError(message, status, "Unknown");
}
