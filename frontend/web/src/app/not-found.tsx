import Link from "next/link";
import { Button } from "@/components/ui/button";

export default function NotFound() {
  return (
    <div className="flex min-h-screen flex-col items-center justify-center gap-4 p-6 text-center">
      <h1 className="text-6xl font-bold text-primary">404</h1>
      <h2 className="text-xl font-semibold">الصفحة غير موجودة</h2>
      <p className="text-muted-foreground max-w-md">
        الصفحة التي تبحث عنها غير موجودة أو تم نقلها.
      </p>
      <Button asChild>
        <Link href="/dashboard">العودة للوحة التحكم</Link>
      </Button>
    </div>
  );
}
