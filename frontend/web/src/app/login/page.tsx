"use client";

import { Suspense, useEffect, useState } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import { useMutation } from "@tanstack/react-query";
import { toast } from "@/components/shared";
import { ArrowRight, Loader2, Wrench, ShieldCheck } from "lucide-react";
import { authApi } from "@/lib/api/auth";
import { useAuthStoreHydrated } from "@/hooks/use-auth-store-hydrated";
import { useAuthStore } from "@/store/auth-store";
import { PageLoader } from "@/components/common/page-loader";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Card, CardHeader, CardTitle, CardDescription, CardContent } from "@/components/ui/card";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import {
  ALL_BRANCHES_VALUE,
  branchSelectOptions,
  parseBranchSelectValue,
} from "@/lib/auth/branch-session";
import type { AuthUser } from "@/store/auth-store";

function LoginForm() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const setSession = useAuthStore((s) => s.setSession);
  const isAuthenticated = useAuthStore((s) => s.isAuthenticated);
  const storeHydrated = useAuthStoreHydrated();
  const [usernameOrEmail, setUsernameOrEmail] = useState("admin");
  const [password, setPassword] = useState("Admin@123");
  const [step, setStep] = useState<"credentials" | "branch">("credentials");
  const [preview, setPreview] = useState<{
    fullName: string;
    isGlobalAdmin: boolean;
    branches: AuthUser["branches"];
  } | null>(null);
  const [selectedBranch, setSelectedBranch] = useState("");

  useEffect(() => {
    if (!storeHydrated || !isAuthenticated()) return;
    const from = searchParams.get("from");
    router.replace(from && from.startsWith("/") ? from : "/dashboard");
  }, [storeHydrated, isAuthenticated, router, searchParams]);

  const completeLogin = (data: Awaited<ReturnType<typeof authApi.login>>) => {
    setSession(
      data.accessToken,
      data.refreshToken,
      data.user,
      data.accessTokenExpiresAt,
      data.refreshTokenExpiresAt,
    );
    toast.success(`مرحباً ${data.user.fullName} 👋`);
    const from = searchParams.get("from");
    router.push(from && from.startsWith("/") ? from : "/dashboard");
  };

  const loginMutation = useMutation({
    mutationFn: authApi.login,
    onSuccess: completeLogin,
    onError: (err: Error) => toast.error(err.message || "فشل تسجيل الدخول"),
  });

  const previewMutation = useMutation({
    mutationFn: authApi.loginBranchesPreview,
    onSuccess: (data) => {
      if (!data.requiresBranchSelection) {
        const branchId =
          data.branches.length === 1 ? data.branches[0].id : data.isGlobalAdmin ? null : undefined;
        loginMutation.mutate({ usernameOrEmail, password, branchId });
        return;
      }

      setPreview({
        fullName: data.fullName,
        isGlobalAdmin: data.isGlobalAdmin,
        branches: data.branches,
      });
      const options = branchSelectOptions(data.branches, data.isGlobalAdmin);
      const defaultOpt =
        options.find((o) => o.value !== ALL_BRANCHES_VALUE && data.branches.find((b) => b.isDefault && String(b.id) === o.value)) ??
        options[0];
      setSelectedBranch(defaultOpt?.value ?? ALL_BRANCHES_VALUE);
      setStep("branch");
    },
    onError: (err: Error) => toast.error(err.message || "فشل التحقق"),
  });

  const handleCredentialsSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    previewMutation.mutate({ usernameOrEmail, password });
  };

  const handleBranchSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    const branchId = parseBranchSelectValue(selectedBranch);
    loginMutation.mutate({ usernameOrEmail, password, branchId });
  };

  const busy = previewMutation.isPending || loginMutation.isPending;
  const branchOptions = preview ? branchSelectOptions(preview.branches, preview.isGlobalAdmin) : [];

  return (
    <Card className="w-full max-w-md mx-auto shadow-2xl border-0">
      <CardHeader className="space-y-1 text-center">
        <div className="mx-auto flex h-14 w-14 items-center justify-center rounded-2xl bg-primary/10 text-primary mb-3">
          <ShieldCheck className="size-7" />
        </div>
        <CardTitle className="text-2xl">
          {step === "credentials" ? "تسجيل الدخول" : "اختر الفرع"}
        </CardTitle>
        <CardDescription>
          {step === "credentials"
            ? "أدخل بياناتك للوصول إلى لوحة التحكم"
            : preview
              ? `مرحباً ${preview.fullName} — حدّد الفرع للمتابعة`
              : "حدّد الفرع"}
        </CardDescription>
      </CardHeader>
      <CardContent>
        {step === "credentials" ? (
          <form onSubmit={handleCredentialsSubmit} className="space-y-4">
            <div className="space-y-2">
              <Label htmlFor="username">اسم المستخدم أو البريد الإلكتروني</Label>
              <Input
                id="username"
                required
                autoComplete="username"
                value={usernameOrEmail}
                onChange={(e) => setUsernameOrEmail(e.target.value)}
                className="h-11"
              />
            </div>
            <div className="space-y-2">
              <Label htmlFor="password">كلمة المرور</Label>
              <Input
                id="password"
                type="password"
                required
                autoComplete="current-password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                className="h-11"
              />
            </div>
            <Button type="submit" className="w-full h-11 text-base" disabled={busy}>
              {busy && <Loader2 className="size-4 animate-spin" />}
              {busy ? "جارٍ التحقق..." : "متابعة"}
            </Button>
          </form>
        ) : (
          <form onSubmit={handleBranchSubmit} className="space-y-4">
            <div className="space-y-2">
              <Label htmlFor="branch">الفرع</Label>
              <Select value={selectedBranch} onValueChange={setSelectedBranch}>
                <SelectTrigger id="branch" className="h-11">
                  <SelectValue placeholder="اختر الفرع" />
                </SelectTrigger>
                <SelectContent>
                  {branchOptions.map((o) => (
                    <SelectItem key={o.value} value={o.value}>
                      {o.label}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>
            <div className="flex gap-2">
              <Button
                type="button"
                variant="outline"
                className="flex-1 h-11"
                disabled={busy}
                onClick={() => {
                  setStep("credentials");
                  setPreview(null);
                }}
              >
                <ArrowRight className="size-4 ml-1" />
                رجوع
              </Button>
              <Button type="submit" className="flex-1 h-11 text-base" disabled={busy}>
                {busy && <Loader2 className="size-4 animate-spin" />}
                {busy ? "جارٍ الدخول..." : "دخول"}
              </Button>
            </div>
          </form>
        )}

        {step === "credentials" && (
          <div className="mt-6 p-4 bg-muted/50 rounded-lg text-xs text-muted-foreground">
            <p className="font-medium mb-1">حسابات تجريبية:</p>
            <p>
              <span className="font-mono">admin / Admin@123</span> — مدير النظام
            </p>
            <p>
              <span className="font-mono">cashier / Cashier@123</span> — أمين الصندوق
            </p>
          </div>
        )}
      </CardContent>
    </Card>
  );
}

function FeatureCard({ icon, title }: { icon: string; title: string }) {
  return (
    <div className="flex items-center gap-3 p-3 rounded-lg bg-white/60 dark:bg-card/60 backdrop-blur border border-white/40 dark:border-border">
      <span className="text-2xl">{icon}</span>
      <span className="font-medium">{title}</span>
    </div>
  );
}

export default function LoginPage() {
  return (
    <div className="min-h-screen flex items-center justify-center bg-gradient-to-br from-slate-100 via-blue-50 to-indigo-100 dark:from-slate-950 dark:via-slate-900 dark:to-slate-950 p-4">
      <div className="w-full max-w-5xl grid lg:grid-cols-2 gap-8 items-center">
        <div className="hidden lg:flex flex-col gap-6 p-8">
          <div className="flex items-center gap-3">
            <div className="p-3 rounded-2xl bg-primary text-primary-foreground">
              <Wrench className="size-8" />
            </div>
            <div>
              <h1 className="text-3xl font-bold text-foreground">ASMP</h1>
              <p className="text-sm text-muted-foreground">منصة إدارة مراكز خدمات السيارات</p>
            </div>
          </div>
          <h2 className="text-5xl font-bold leading-tight">
            إدارة احترافية
            <br />
            <span className="text-primary">لمركز خدماتك</span>
          </h2>
          <p className="text-lg text-muted-foreground leading-relaxed">
            نظام متكامل لإدارة عمليات مراكز خدمات السيارات: العملاء، المركبات، المخزون، نقاط البيع،
            المحاسبة، والتقارير. كل ما تحتاجه في مكان واحد.
          </p>
          <div className="grid grid-cols-2 gap-4 mt-4">
            <FeatureCard icon="🚗" title="إدارة المركبات" />
            <FeatureCard icon="📦" title="المخزون الذكي" />
            <FeatureCard icon="💰" title="نقاط البيع" />
            <FeatureCard icon="📊" title="تقارير متقدمة" />
          </div>
        </div>

        <Suspense fallback={<PageLoader fullScreen={false} className="min-h-[400px]" label="جارٍ التحميل..." />}>
          <LoginForm />
        </Suspense>
      </div>
    </div>
  );
}
