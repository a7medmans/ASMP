"use client";

import { useEffect } from "react";
import { useRouter, useSearchParams } from "next/navigation";

export default function UsersRedirectPage() {
  const router = useRouter();
  const searchParams = useSearchParams();

  useEffect(() => {
    const tab = searchParams.get("tab") ?? "users";
    router.replace(`/settings?tab=${tab}`);
  }, [router, searchParams]);

  return null;
}
