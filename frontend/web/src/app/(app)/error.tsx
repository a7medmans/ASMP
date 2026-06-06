"use client";

import { ErrorFallback } from "@/components/common/error-fallback";

export default function AppError({
  error,
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  return (
    <ErrorFallback
      title="تعذّر تحميل الصفحة"
      message={error.message || "حدث خطأ أثناء تحميل هذه الصفحة."}
      reset={reset}
    />
  );
}
