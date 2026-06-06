"use client";

import Link from "next/link";
import { WifiOff, RefreshCw, LayoutDashboard } from "lucide-react";
import { Button } from "@/components/ui/button";

export default function OfflinePage() {
  return (
    <div className="min-h-screen flex flex-col items-center justify-center p-6 text-center bg-background">
      <div className="rounded-full bg-muted p-6 mb-6">
        <WifiOff className="size-12 text-muted-foreground" aria-hidden />
      </div>
      <h1 className="text-2xl font-bold mb-2">أنت غير متصل بالإنترنت</h1>
      <p className="text-muted-foreground max-w-sm mb-8">
        لا يمكن تحميل هذه الصفحة الآن. الصفحات التي زرتها مؤخراً قد تكون متاحة دون اتصال.
      </p>
      <div className="flex flex-wrap gap-3 justify-center">
        <Button onClick={() => window.location.reload()} variant="default">
          <RefreshCw className="size-4 ml-2" />
          إعادة المحاولة
        </Button>
        <Button asChild variant="outline">
          <Link href="/dashboard">
            <LayoutDashboard className="size-4 ml-2" />
            لوحة التحكم
          </Link>
        </Button>
      </div>
    </div>
  );
}
