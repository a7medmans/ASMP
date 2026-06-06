import { useAuthStore } from "@/store/auth-store";

export async function downloadWithAuth(url: string, filename: string) {
  const token = useAuthStore.getState().accessToken;
  const res = await fetch(url, { headers: token ? { Authorization: `Bearer ${token}` } : {} });
  if (!res.ok) throw new Error("فشل التحميل");
  const blob = await res.blob();
  const a = document.createElement("a");
  a.href = URL.createObjectURL(blob);
  a.download = filename;
  a.click();
  URL.revokeObjectURL(a.href);
}
