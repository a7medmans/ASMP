"use client";

import { ErrorFallback } from "@/components/common/error-fallback";

export default function RootError({
  error,
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  return (
    <ErrorFallback
      title="حدث خطأ في التطبيق"
      message={error.message || "عذراً، حدث خطأ غير متوقع."}
      reset={reset}
    />
  );
}
