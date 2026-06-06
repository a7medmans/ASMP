"use client";

import { ErrorFallback } from "@/components/common/error-fallback";

export default function GlobalError({
  error,
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  return (
    <html lang="ar" dir="rtl">
      <body>
        <ErrorFallback
          title="خطأ عام"
          message={error.message || "تعذّر تحميل التطبيق."}
          reset={reset}
        />
      </body>
    </html>
  );
}
