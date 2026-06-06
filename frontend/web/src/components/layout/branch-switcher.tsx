"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import { Building2, Loader2 } from "lucide-react";

import { authApi } from "@/lib/api/auth";
import { useAuthStore } from "@/store/auth-store";
import {
  ALL_BRANCHES_VALUE,
  branchSelectOptions,
  currentBranchSelectValue,
  parseBranchSelectValue,
  resolveSessionBranchLabel,
  shouldShowBranchSwitcher,
} from "@/lib/auth/branch-session";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { toast } from "@/components/shared";

export function BranchSwitcher() {
  const queryClient = useQueryClient();
  const user = useAuthStore((s) => s.user);
  const setSession = useAuthStore((s) => s.setSession);

  const switchMutation = useMutation({
    mutationFn: (branchId: number | null) => authApi.switchBranch(branchId),
    onSuccess: (data) => {
      setSession(
        data.accessToken,
        data.refreshToken,
        data.user,
        data.accessTokenExpiresAt,
        data.refreshTokenExpiresAt,
      );
      void queryClient.invalidateQueries();
      toast.success("تم تغيير الفرع");
    },
    onError: (err: Error) => toast.error(err.message),
  });

  if (!shouldShowBranchSwitcher(user)) return null;

  const options = branchSelectOptions(user!.branches, user!.isGlobalAdmin);
  const value = currentBranchSelectValue(user);

  return (
    <div className="flex items-center gap-2 min-w-0">
      <Building2 className="size-4 text-muted-foreground shrink-0 hidden sm:block" />
      <Select
        value={value || ALL_BRANCHES_VALUE}
        disabled={switchMutation.isPending}
        onValueChange={(v) => {
          const branchId = parseBranchSelectValue(v);
          if (user?.isGlobalAdmin && v === ALL_BRANCHES_VALUE) {
            switchMutation.mutate(null);
            return;
          }
          if (branchId != null) switchMutation.mutate(branchId);
        }}
      >
        <SelectTrigger className="h-9 w-[10rem] sm:w-[11rem] text-sm">
          {switchMutation.isPending ? (
            <Loader2 className="size-4 animate-spin" />
          ) : (
            <SelectValue placeholder="الفرع">{resolveSessionBranchLabel(user)}</SelectValue>
          )}
        </SelectTrigger>
        <SelectContent align="end">
          {options.map((o) => (
            <SelectItem key={o.value} value={o.value}>
              {o.label}
            </SelectItem>
          ))}
        </SelectContent>
      </Select>
    </div>
  );
}
