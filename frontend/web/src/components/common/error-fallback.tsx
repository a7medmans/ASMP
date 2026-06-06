"use client";

import { AlertTriangle, RefreshCw } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";

type ErrorFallbackProps = {
  title?: string;
  message?: string;
  reset?: () => void;
};

export function ErrorFallback({
  title = "حدث خطأ",
  message = "عذراً، حدث خطأ غير متوقع. يرجى المحاولة مرة أخرى.",
  reset,
}: ErrorFallbackProps) {
  return (
    <div className="flex items-center justify-center min-h-[50vh] p-6">
      <Card className="w-full max-w-md">
        <CardHeader className="text-center">
          <div className="mx-auto mb-2 flex size-12 items-center justify-center rounded-full bg-destructive/10 text-destructive">
            <AlertTriangle className="size-6" />
          </div>
          <CardTitle>{title}</CardTitle>
          <CardDescription>{message}</CardDescription>
        </CardHeader>
        {reset && (
          <CardContent className="flex justify-center">
            <Button onClick={reset} variant="outline">
              <RefreshCw className="size-4" />
              إعادة المحاولة
            </Button>
          </CardContent>
        )}
      </Card>
    </div>
  );
}
