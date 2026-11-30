"use client";

import React, { useCallback, useEffect, useRef, useState, useSyncExternalStore } from "react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { ProfileSettingsPanel } from "@/components/settings/ProfileSettingsPanel";
import { AppAndSessionSettingsPanel } from "@/components/settings/AppAndSessionSettingsPanel";
import { FirmAndDocumentSettingsPanel } from "@/components/settings/FirmAndDocumentSettingsPanel";
import { apiFetch } from "@/lib/api";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { SystemSettingsDto } from "@/types/accounting";

type SettingsTabKey = "profile" | "branding" | "firmFooter";

function readSettingsTabFromUrl(): SettingsTabKey {
  if (typeof window === "undefined") return "profile";
  const raw = new URLSearchParams(window.location.search).get("tab");
  return raw === "branding" || raw === "firmFooter" ? raw : "profile";
}

function subscribeSettingsTab(cb: () => void) {
  window.addEventListener("popstate", cb);
  window.addEventListener("coreacc:settings-tab", cb);
  return () => {
    window.removeEventListener("popstate", cb);
    window.removeEventListener("coreacc:settings-tab", cb);
  };
}

export default function SettingsPage() {
  const { user, activeCompanyId, language, applyAuthResponse, refreshSystemSettings } = useWorkspace();
  const t = getDictionary(language);

  const rawTab = useSyncExternalStore<SettingsTabKey>(
    subscribeSettingsTab,
    readSettingsTabFromUrl,
    () => "profile"
  );
  const isSupervisor =
    user?.originType === "InternalFirm" &&
    (user.systemRole === "FirmOwner" || user.systemRole === "FirmSupervisor");
  const isExternalClient = user?.originType === "ExternalClient";
  const activeTab: SettingsTabKey = isExternalClient ? "profile" : rawTab;

  const [masterSettings, setMasterSettings] = useState<SystemSettingsDto | null>(null);
  const tablistRef = useRef<HTMLDivElement>(null);
  const profilePanelRef = useRef<HTMLDivElement>(null);
  const brandingPanelRef = useRef<HTMLDivElement>(null);
  const firmPanelRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!user || isExternalClient) return;
    let active = true;
    apiFetch<SystemSettingsDto>("/system-settings")
      .then((res) => {
        if (active) setMasterSettings(res);
      })
      .catch((err) => {
        console.error("Failed loading system settings:", err);
      });
    return () => {
      active = false;
    };
  }, [user, isExternalClient]);

  const selectTab = useCallback((next: SettingsTabKey, focusBtn = false) => {
    if (typeof window !== "undefined") {
      window.history.replaceState(null, "", next === "profile" ? "/settings" : `/settings?tab=${next}`);
      window.dispatchEvent(new Event("coreacc:settings-tab"));
    }
    const list = tablistRef.current;
    if (!list) return;
    const btn = list.querySelector<HTMLButtonElement>(`[data-tab-key="${next}"]`);
    if (btn) {
      btn.scrollIntoView({ block: "nearest", inline: "nearest" });
      if (focusBtn) btn.focus();
    }
  }, []);

  useEffect(() => {
    const panels: Array<[React.RefObject<HTMLDivElement | null>, SettingsTabKey]> = [
      [profilePanelRef, "profile"],
      [brandingPanelRef, "branding"],
      [firmPanelRef, "firmFooter"],
    ];
    const cleanups = panels.map(([ref, key]) => {
      const el = ref.current;
      if (!el) return () => {};
      const onBeforeMatch = () => selectTab(key);
      el.addEventListener("beforematch", onBeforeMatch);
      return () => el.removeEventListener("beforematch", onBeforeMatch);
    });
    return () => cleanups.forEach((fn) => fn());
  }, [masterSettings, selectTab]);

  const handleTabKeyDown = (e: React.KeyboardEvent<HTMLDivElement>) => {
    if (typeof HTMLElement !== "undefined" && "focusGroup" in HTMLElement.prototype) return;
    const keys: SettingsTabKey[] = isExternalClient ? ["profile"] : ["profile", "branding", "firmFooter"];
    const idx = keys.indexOf(activeTab);
    if (idx === -1) return;

    if (e.key === "ArrowRight") {
      e.preventDefault();
      selectTab(keys[(idx + 1) % keys.length], true);
    } else if (e.key === "ArrowLeft") {
      e.preventDefault();
      selectTab(keys[(idx - 1 + keys.length) % keys.length], true);
    } else if (e.key === "Home") {
      e.preventDefault();
      selectTab(keys[0], true);
    } else if (e.key === "End") {
      e.preventDefault();
      selectTab(keys[keys.length - 1], true);
    }
  };

  const handleMasterSaved = async (updated: SystemSettingsDto) => {
    setMasterSettings(updated);
    await refreshSystemSettings();
  };

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div>
          <h1 className="text-lg font-semibold text-[#0f172a]">{t.settings.title}</h1>
          <p className="text-xs text-[#475569] mt-0.5">{t.settings.desc}</p>
        </div>

        <div
          ref={tablistRef}
          data-tour="set-tabs"
          role="tablist"
          aria-label={t.settings.tabsAriaLabel}
          onKeyDown={handleTabKeyDown}
          {...({ focusgroup: "tablist nomemory" } as React.HTMLAttributes<HTMLDivElement>)}
          className="settings-tablist"
        >
          <button
            type="button"
            role="tab"
            id="settings-tab-profile"
            data-tab-key="profile"
            aria-selected={activeTab === "profile"}
            tabIndex={activeTab === "profile" ? 0 : -1}
            {...(activeTab === "profile" ? ({ focusgroupstart: "" } as React.ButtonHTMLAttributes<HTMLButtonElement>) : {})}
            onClick={() => selectTab("profile")}
            className="settings-tab"
          >
            {t.settings.tabProfile}
          </button>

          {!isExternalClient && (
            <>
              <button
                type="button"
                role="tab"
                id="settings-tab-branding"
                data-tab-key="branding"
                aria-selected={activeTab === "branding"}
                tabIndex={activeTab === "branding" ? 0 : -1}
                {...(activeTab === "branding"
                  ? ({ focusgroupstart: "" } as React.ButtonHTMLAttributes<HTMLButtonElement>)
                  : {})}
                onClick={() => selectTab("branding")}
                className="settings-tab"
              >
                {t.settings.tabAppBranding}
              </button>

              <button
                type="button"
                role="tab"
                id="settings-tab-firm"
                data-tab-key="firmFooter"
                aria-selected={activeTab === "firmFooter"}
                tabIndex={activeTab === "firmFooter" ? 0 : -1}
                {...(activeTab === "firmFooter"
                  ? ({ focusgroupstart: "" } as React.ButtonHTMLAttributes<HTMLButtonElement>)
                  : {})}
                onClick={() => selectTab("firmFooter")}
                className="settings-tab"
              >
                {t.settings.tabFirmFooter}
              </button>
            </>
          )}
        </div>

        <div data-tour="set-panels">
          <div
            ref={profilePanelRef}
            role="tabpanel"
            aria-labelledby="settings-tab-profile"
            {...(activeTab !== "profile"
              ? ({ hidden: "until-found" } as unknown as React.HTMLAttributes<HTMLDivElement>)
              : {})}
          >
            {user && (
              <ProfileSettingsPanel
                key={`${user.id}:${user.username ?? ""}:${user.email}:${user.fullName}:${user.preferredLanguage}:${user.avatarDataUrl ?? ""}`}
                user={user}
                language={language}
                onProfileSaved={applyAuthResponse}
                onRefreshPublicSettings={refreshSystemSettings}
              />
            )}
          </div>

          {!isExternalClient && (
            <>
              <div
                ref={brandingPanelRef}
                role="tabpanel"
                aria-labelledby="settings-tab-branding"
                {...(activeTab !== "branding"
                  ? ({ hidden: "until-found" } as unknown as React.HTMLAttributes<HTMLDivElement>)
                  : {})}
              >
                {masterSettings ? (
                  <AppAndSessionSettingsPanel
                    key={`branding-${masterSettings.updatedAt}`}
                    initial={masterSettings}
                    isSupervisor={Boolean(isSupervisor)}
                    language={language}
                    onSaved={handleMasterSaved}
                  />
                ) : (
                  <div className="bg-white border border-[#e2e8f0] rounded-md p-4 text-xs text-[#475569]">
                    {t.common.loading}
                  </div>
                )}
              </div>

              <div
                ref={firmPanelRef}
                role="tabpanel"
                aria-labelledby="settings-tab-firm"
                {...(activeTab !== "firmFooter"
                  ? ({ hidden: "until-found" } as unknown as React.HTMLAttributes<HTMLDivElement>)
                  : {})}
              >
                {masterSettings ? (
                  <FirmAndDocumentSettingsPanel
                    key={`firm-${masterSettings.updatedAt}`}
                    initial={masterSettings}
                    isSupervisor={Boolean(isSupervisor)}
                    companyId={activeCompanyId ?? ""}
                    language={language}
                    onSaved={handleMasterSaved}
                  />
                ) : (
                  <div className="bg-white border border-[#e2e8f0] rounded-md p-4 text-xs text-[#475569]">
                    {t.common.loading}
                  </div>
                )}
              </div>
            </>
          )}
        </div>
      </div>
    </WorkspaceShell>
  );
}
