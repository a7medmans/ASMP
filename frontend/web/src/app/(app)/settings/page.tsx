"use client";

import { useCallback, useEffect, useMemo, useState } from "react";
import { useRouter, useSearchParams } from "next/navigation";

import { PageShell } from "@/components/shared";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { usePermissions } from "@/hooks/use-permissions";
import { type SettingsTab, settingsTabLabels } from "@/lib/settings/labels";
import { SettingsUsersTab } from "@/components/settings/settings-users-tab";
import { SettingsBranchesTab } from "@/components/settings/settings-branches-tab";
import { SettingsRolesTab } from "@/components/settings/settings-roles-tab";

const validTabs: SettingsTab[] = ["users", "branches", "roles"];

function parseTab(value: string | null): SettingsTab {
  if (value && validTabs.includes(value as SettingsTab)) return value as SettingsTab;
  return "users";
}

export default function SettingsPage() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const { hasPermission } = usePermissions();

  const canUsers = hasPermission("users:read");
  const canBranches = hasPermission("branches:read");

  const availableTabs = useMemo(() => {
    const tabs: SettingsTab[] = [];
    if (canUsers) tabs.push("users");
    if (canBranches) tabs.push("branches");
    if (canUsers) tabs.push("roles");
    return tabs;
  }, [canUsers, canBranches]);

  const [tab, setTab] = useState<SettingsTab>(() => parseTab(searchParams.get("tab")));

  useEffect(() => {
    const fromUrl = parseTab(searchParams.get("tab"));
    if (availableTabs.includes(fromUrl)) {
      setTab(fromUrl);
    } else if (availableTabs.length > 0) {
      setTab(availableTabs[0]);
    }
  }, [searchParams, availableTabs]);

  const onTabChange = useCallback(
    (value: string) => {
      const next = value as SettingsTab;
      setTab(next);
      router.replace(`/settings?tab=${next}`, { scroll: false });
    },
    [router],
  );

  if (availableTabs.length === 0) {
    return (
      <PageShell title="الإعدادات" description="إدارة المستخدمين والفروع والصلاحيات">
        <p className="text-sm text-muted-foreground">ليس لديك صلاحية للوصول إلى الإعدادات.</p>
      </PageShell>
    );
  }

  return (
    <PageShell title="الإعدادات" description="إدارة المستخدمين والفروع والصلاحيات">
      <Tabs value={tab} onValueChange={onTabChange}>
        <TabsList className="w-full justify-start">
          {availableTabs.map((t) => (
            <TabsTrigger key={t} value={t}>
              {settingsTabLabels[t]}
            </TabsTrigger>
          ))}
        </TabsList>

        {canUsers && (
          <TabsContent value="users">
            <SettingsUsersTab />
          </TabsContent>
        )}

        {canBranches && (
          <TabsContent value="branches">
            <SettingsBranchesTab />
          </TabsContent>
        )}

        {canUsers && (
          <TabsContent value="roles">
            <SettingsRolesTab />
          </TabsContent>
        )}
      </Tabs>
    </PageShell>
  );
}
