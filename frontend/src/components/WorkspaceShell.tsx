"use client";

import React, { useEffect, useMemo, useState, useSyncExternalStore } from "react";
import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { Menu, PanelLeftClose, PanelLeftOpen, X } from "lucide-react";
import { AppFooter } from "@/components/AppFooter";
import { WorkspaceNavList, SidebarActiveCompanyCard } from "@/components/WorkspaceNavList";
import { CompanySwitcherPopover } from "@/components/shell/CompanySwitcherPopover";
import { UserProfileMenu } from "@/components/shell/UserProfileMenu";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";

const SIDEBAR_STORAGE_KEY = "coreacc_sidebar_collapsed";

function subscribeSidebar(callback: () => void) {
  window.addEventListener("storage", callback);
  window.addEventListener("coreacc:sidebar", callback);
  return () => {
    window.removeEventListener("storage", callback);
    window.removeEventListener("coreacc:sidebar", callback);
  };
}

function getSidebarSnapshot(): boolean {
  return typeof window !== "undefined" && localStorage.getItem(SIDEBAR_STORAGE_KEY) === "1";
}

export function WorkspaceShell({ children }: { children: React.ReactNode }) {
  const router = useRouter();
  const pathname = usePathname();
  const {
    user,
    companies,
    activeCompany,
    activeCompanyId,
    fiscalYear,
    language,
    systemSettings,
    isLoading,
    setActiveCompanyId,
    setFiscalYear,
    setLanguage,
    logout,
  } = useWorkspace();

  const [mobileNavOpen, setMobileNavOpen] = useState(false);
  const sidebarCollapsed = useSyncExternalStore(subscribeSidebar, getSidebarSnapshot, () => false);
  const t = getDictionary(language);

  const toggleSidebar = () => {
    if (typeof window === "undefined") return;
    const next = localStorage.getItem(SIDEBAR_STORAGE_KEY) === "1" ? "0" : "1";
    localStorage.setItem(SIDEBAR_STORAGE_KEY, next);
    window.dispatchEvent(new Event("coreacc:sidebar"));
  };

  const yearOptions = useMemo(() => {
    const min = Math.min(systemSettings.fiscalYearMin, fiscalYear);
    const max = Math.max(systemSettings.fiscalYearMax, fiscalYear);
    const list: number[] = [];
    for (let y = max; y >= min; y--) list.push(y);
    return list;
  }, [systemSettings.fiscalYearMin, systemSettings.fiscalYearMax, fiscalYear]);

  useEffect(() => {
    if (!isLoading && !user) {
      router.replace("/login");
    }
  }, [isLoading, user, router]);

  useEffect(() => {
    if (!mobileNavOpen) return;
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === "Escape") setMobileNavOpen(false);
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [mobileNavOpen]);

  if (isLoading || !user) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-[#f8fafc] text-sm text-[#475569]">
        {t.common.loading}
      </div>
    );
  }

  const isSupervisor =
    user.originType === "InternalFirm" &&
    (user.systemRole === "FirmOwner" || user.systemRole === "FirmSupervisor");
  const isExternalClient = user.originType === "ExternalClient";
  const appDisplayName =
    language === "zh" ? systemSettings.appNameZh || systemSettings.appNameId : systemSettings.appNameId;
  const appSubLabel =
    language === "zh" ? systemSettings.firmNameZh || systemSettings.firmNameId : systemSettings.firmNameId;

  const handleLogout = () => {
    logout();
    router.replace("/login");
  };

  return (
    <div className="min-h-screen flex bg-[#f8fafc]">
      <a href="#main-content" className="skip-link">{t.skipToContent}</a>

      <aside
        className={`no-print hidden md:flex flex-col shrink-0 bg-white border-r border-[#e2e8f0] sticky top-0 h-screen transition-[width] duration-150 ${
          sidebarCollapsed ? "w-16" : "w-60"
        }`}
      >
        <div
          className={`h-12 border-b border-[#e2e8f0] flex items-center shrink-0 ${
            sidebarCollapsed ? "justify-center px-2" : "justify-between px-3"
          }`}
        >
          <Link
            href="/"
            title={appDisplayName}
            className={`flex items-center gap-2.5 min-w-0 ${sidebarCollapsed ? "justify-center" : ""}`}
          >
            <span className="w-7 h-7 rounded-md bg-[#1e3a8a] text-white inline-flex items-center justify-center text-xs font-mono-num font-semibold shrink-0">
              {systemSettings.brandShortCode || "CA"}
            </span>
            {!sidebarCollapsed && (
              <span className="min-w-0 leading-tight">
                <span className="block text-xs font-semibold text-[#0f172a] truncate">{appDisplayName}</span>
                <span className="block text-[10px] text-[#64748b] truncate">{appSubLabel}</span>
              </span>
            )}
          </Link>
        </div>

        <div className="flex-1 min-h-0 overflow-y-auto px-2 py-2.5">
          <WorkspaceNavList
            pathname={pathname}
            language={language}
            isSupervisor={isSupervisor}
            isExternalClient={isExternalClient}
            activeCompany={activeCompany}
            collapsed={sidebarCollapsed}
            onNavigate={() => setMobileNavOpen(false)}
          />
        </div>

        <SidebarActiveCompanyCard
          activeCompany={activeCompany}
          language={language}
          collapsed={sidebarCollapsed}
        />

        <div className="h-10 px-2 border-t border-[#e2e8f0] bg-white flex items-center shrink-0">
          <button
            type="button"
            onClick={toggleSidebar}
            aria-expanded={!sidebarCollapsed}
            aria-label={sidebarCollapsed ? t.shell.expandSidebar : t.shell.collapseSidebar}
            title={sidebarCollapsed ? t.shell.expandSidebar : t.shell.collapseSidebar}
            className={`w-full h-7 inline-flex items-center rounded border border-[#e2e8f0] bg-[#f8fafc] hover:bg-[#f1f5f9] text-[#475569] hover:text-[#0f172a] text-xs font-medium ${sidebarCollapsed ? "justify-center px-0" : "justify-between px-2.5"}`}
          >
            {!sidebarCollapsed && <span className="truncate">{t.shell.collapseSidebar}</span>}
            {sidebarCollapsed ? <PanelLeftOpen className="w-4 h-4 shrink-0" aria-hidden="true" /> : <PanelLeftClose className="w-4 h-4 shrink-0" aria-hidden="true" />}
          </button>
        </div>
      </aside>

      {mobileNavOpen && (
        <div className="no-print fixed inset-0 top-12 z-40 flex md:hidden">
          <div className="fixed inset-0 top-12 bg-slate-900/30" onClick={() => setMobileNavOpen(false)} aria-hidden="true" />
          <aside id="workspace-sidebar-mobile" className="relative z-10 w-64 max-w-[80vw] h-[calc(100vh-3rem)] bg-white border-r border-[#e2e8f0] shadow-lg flex flex-col">
            <div className="flex-1 min-h-0 overflow-y-auto p-3">
              <WorkspaceNavList pathname={pathname} language={language} isSupervisor={isSupervisor} isExternalClient={isExternalClient} activeCompany={activeCompany} onNavigate={() => setMobileNavOpen(false)} />
            </div>
            <SidebarActiveCompanyCard activeCompany={activeCompany} language={language} />
          </aside>
        </div>
      )}

      <div className="flex-1 min-w-0 flex flex-col min-h-screen">
        <header className="no-print h-12 bg-white border-b border-[#e2e8f0] px-3 md:px-4 flex items-center justify-between gap-2 sticky top-0 z-30 shrink-0">
          <div className="flex items-center gap-2 min-w-0">
            <button
              type="button"
              className="md:hidden inline-flex items-center justify-center w-8 h-8 rounded-md border border-[#cbd5e1] bg-white text-[#0f172a]"
              aria-expanded={mobileNavOpen}
              aria-controls="workspace-sidebar-mobile"
              aria-label={t.nav.menu}
              onClick={() => setMobileNavOpen((v) => !v)}
            >
              {mobileNavOpen ? <X className="w-4 h-4" aria-hidden="true" /> : <Menu className="w-4 h-4" aria-hidden="true" />}
            </button>

            <button
              type="button"
              onClick={toggleSidebar}
              aria-expanded={!sidebarCollapsed}
              aria-label={sidebarCollapsed ? t.shell.expandSidebar : t.shell.collapseSidebar}
              title={sidebarCollapsed ? t.shell.expandSidebar : t.shell.collapseSidebar}
              className="hidden md:inline-flex items-center justify-center w-8 h-8 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f8fafc] text-[#475569] hover:text-[#0f172a] shrink-0"
            >
              {sidebarCollapsed ? <PanelLeftOpen className="w-4 h-4" aria-hidden="true" /> : <PanelLeftClose className="w-4 h-4" aria-hidden="true" />}
            </button>

            <Link href="/" className="md:hidden flex items-center gap-1.5 font-semibold text-xs text-[#0f172a] shrink-0">
              <span className="w-7 h-7 rounded-md bg-[#1e3a8a] text-white inline-flex items-center justify-center font-mono-num">
                {systemSettings.brandShortCode || "CA"}
              </span>
            </Link>

            <CompanySwitcherPopover companies={companies} activeCompany={activeCompany} activeCompanyId={activeCompanyId} language={language} isExternalClient={isExternalClient} onSelectCompany={setActiveCompanyId} />

            {companies.length > 0 && (
              <>
                <label htmlFor="fiscal-year-select" className="sr-only">{t.nav.fiscalYear}</label>
                <select id="fiscal-year-select" name="fiscalYear" value={fiscalYear} onChange={(e) => setFiscalYear(Number(e.target.value))} className="h-8 text-xs font-mono-num bg-white border border-[#cbd5e1] rounded-md px-2 text-[#0f172a] shrink-0">
                  {yearOptions.map((y) => <option key={y} value={y}>{y}</option>)}
                </select>
              </>
            )}
          </div>

          <div className="flex items-center gap-2 shrink-0">
            <div className="inline-flex rounded-md border border-[#cbd5e1] overflow-hidden text-xs" role="group" aria-label="Language">
              <button type="button" onClick={() => void setLanguage("id")} aria-pressed={language === "id"} className={`h-8 px-2 font-medium ${language === "id" ? "bg-[#1e3a8a] text-white" : "bg-white text-[#475569] hover:bg-[#f8fafc]"}`}>
                ID
              </button>
              <button type="button" onClick={() => void setLanguage("zh")} aria-pressed={language === "zh"} className={`h-8 px-2 font-medium ${language === "zh" ? "bg-[#1e3a8a] text-white" : "bg-white text-[#475569] hover:bg-[#f8fafc]"}`}>
                中文
              </button>
            </div>

            <UserProfileMenu
              user={user}
              language={language}
              isSupervisor={isSupervisor}
              isExternalClient={isExternalClient}
              onLogout={handleLogout}
            />
          </div>
        </header>

        <main id="main-content" className="flex-1 p-4 md:p-6">
          {children}
        </main>

        <AppFooter settings={systemSettings} language={language} activeCompany={activeCompany} fiscalYear={fiscalYear} />
      </div>
    </div>
  );
}
