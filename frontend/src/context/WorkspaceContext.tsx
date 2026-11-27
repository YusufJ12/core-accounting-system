"use client";

import React, { createContext, useCallback, useContext, useEffect, useState } from "react";
import { apiFetch, getStoredToken, setStoredToken } from "@/lib/api";
import type { AuthResponse, CompanyDto, Language, PublicSystemSettingsDto, UserProfileDto } from "@/types/accounting";

const FALLBACK_PUBLIC_SETTINGS: PublicSystemSettingsDto = {
  appNameId: "CoreAccounting",
  appNameZh: "CoreAccounting",
  appSubtitleId: "Sistem Pembukuan Multi-Entitas & Kertas Kerja Pajak",
  appSubtitleZh: "多企业核心账务与税务工作底稿系统",
  brandShortCode: "CA",
  firmNameId: "KKP Nusantara & Rekan",
  firmNameZh: "努山塔拉税务师事务所",
  firmLicenseNo: "",
  footerTextId: "Hak Cipta Dilindungi.",
  footerTextZh: "版权所有",
  supportContact: "",
  defaultCurrencyCode: "IDR",
  defaultFiscalYear: 2026,
  fiscalYearMin: 2024,
  fiscalYearMax: 2028,
  showLoginDemoPanel: true,
  defaultExportLangMode: "auto",
  idleTimeoutMinutes: 30,
  appLogoDataUrl: null,
  faviconDataUrl: null,
  systemAnnouncementId: null,
  systemAnnouncementZh: null,
  demoAccounts: [
    {
      fullName: "Supervisor Konsultan",
      username: "supervisor",
      email: "supervisor@kkp-nusantara.id",
      roleLabelId: "Supervisor Konsultan (Akses Penuh Semua PT)",
      roleLabelZh: "事务所主管 (全部企业账套权限)",
      defaultHintPassword: "Pajak#2026!",
    },
    {
      fullName: "Rina Wijaya, S.Ak",
      username: "akuntan",
      email: "akuntan@kkp-nusantara.id",
      roleLabelId: "Staf Akuntan (Hanya PT CKP & SBM)",
      roleLabelZh: "事务所会计 (仅限 CKP 与 SBM)",
      defaultHintPassword: "Pajak#2026!",
    },
    {
      fullName: "Sari Dewi (Admin PT CKP)",
      username: "admin_ckp",
      email: "admin@citrakurnia.co.id",
      roleLabelId: "Admin Input Klien PT CKP (Terkunci 1 PT)",
      roleLabelZh: "客户录入员 CKP (锁定单企业)",
      defaultHintPassword: "Klien#2026!",
    },
    {
      fullName: "Chen Wei / 陈伟",
      username: "investor_ckp",
      email: "investor@citrakurnia.co.id",
      roleLabelId: "Investor Mandarin PT CKP (Read-Only 中文)",
      roleLabelZh: "客户投资人 CKP (中文只读)",
      defaultHintPassword: "Klien#2026!",
    },
  ],
};

interface WorkspaceContextValue {
  user: UserProfileDto | null;
  companies: CompanyDto[];
  activeCompanyId: string | null;
  activeCompany: CompanyDto | null;
  fiscalYear: number;
  language: Language;
  systemSettings: PublicSystemSettingsDto;
  isLoading: boolean;
  setActiveCompanyId: (id: string) => void;
  setFiscalYear: (year: number) => void;
  setLanguage: (lang: Language) => Promise<void>;
  refreshSession: () => Promise<void>;
  refreshCompanies: () => Promise<void>;
  refreshSystemSettings: () => Promise<void>;
  loginWithToken: (token: string, profile: UserProfileDto) => Promise<void>;
  applyAuthResponse: (res: AuthResponse) => void;
  logout: () => void;
}

const WorkspaceContext = createContext<WorkspaceContextValue | undefined>(undefined);

export function WorkspaceProvider({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<UserProfileDto | null>(null);
  const [companies, setCompanies] = useState<CompanyDto[]>([]);
  const [activeCompanyId, setActiveCompanyIdState] = useState<string | null>(null);
  const [fiscalYear, setFiscalYear] = useState<number>(2026);
  const [language, setLanguageState] = useState<Language>("id");
  const [systemSettings, setSystemSettings] = useState<PublicSystemSettingsDto>(FALLBACK_PUBLIC_SETTINGS);
  const [isLoading, setIsLoading] = useState<boolean>(true);

  const syncHtmlMeta = useCallback((lang: Language, settings: PublicSystemSettingsDto) => {
    if (typeof document !== "undefined") {
      document.documentElement.lang = lang === "zh" ? "zh-CN" : "id";
      const appTitle = lang === "zh" ? settings.appNameZh || settings.appNameId : settings.appNameId;
      const firmTitle = lang === "zh" ? settings.firmNameZh || settings.firmNameId : settings.firmNameId;
      document.title = firmTitle ? `${appTitle} - ${firmTitle}` : appTitle;

      const iconHref = settings.faviconDataUrl || settings.appLogoDataUrl;
      let iconEl = document.querySelector<HTMLLinkElement>('link[rel="icon"][data-brand-favicon="1"]');
      if (iconHref) {
        if (!iconEl) {
          iconEl = document.createElement("link");
          iconEl.rel = "icon";
          iconEl.setAttribute("data-brand-favicon", "1");
          document.head.appendChild(iconEl);
        }
        iconEl.href = iconHref;
      } else if (iconEl) {
        iconEl.remove();
      }
    }
  }, []);

  const refreshSystemSettings = useCallback(async () => {
    try {
      const pub = await apiFetch<PublicSystemSettingsDto>("/system-settings/public");
      setSystemSettings(pub);
      return pub;
    } catch {
      return FALLBACK_PUBLIC_SETTINGS;
    }
  }, []);

  useEffect(() => {
    syncHtmlMeta(language, systemSettings);
  }, [language, systemSettings, syncHtmlMeta]);

  const loadCompanies = useCallback(async () => {
    const list = await apiFetch<CompanyDto[]>("/companies");
    setCompanies(list);
    if (list.length > 0) {
      const saved = typeof window !== "undefined" ? localStorage.getItem("coreacc_company_id") : null;
      const valid = list.find((c) => c.id === saved) ?? list[0];
      setActiveCompanyIdState(valid.id);
      if (typeof window !== "undefined") {
        localStorage.setItem("coreacc_company_id", valid.id);
      }
    } else {
      setActiveCompanyIdState(null);
    }
  }, []);

  const refreshSession = useCallback(async () => {
    const pub = await refreshSystemSettings();
    const token = getStoredToken();
    if (!token) {
      setUser(null);
      setCompanies([]);
      setFiscalYear(pub.defaultFiscalYear);
      setIsLoading(false);
      return;
    }
    try {
      const me = await apiFetch<UserProfileDto>("/auth/me");
      setUser(me);
      setLanguageState(me.preferredLanguage);
      await loadCompanies();
    } catch {
      setStoredToken(null);
      setUser(null);
      setCompanies([]);
    } finally {
      setIsLoading(false);
    }
  }, [loadCompanies, refreshSystemSettings]);

  useEffect(() => {
    let active = true;
    (async () => {
      const pub = await refreshSystemSettings();
      if (!active) return;
      setFiscalYear(pub.defaultFiscalYear);

      const token = getStoredToken();
      if (!token) {
        if (active) setIsLoading(false);
        return;
      }
      try {
        const me = await apiFetch<UserProfileDto>("/auth/me");
        if (!active) return;
        setUser(me);
        setLanguageState(me.preferredLanguage);
        await loadCompanies();
      } catch {
        if (!active) return;
        setStoredToken(null);
        setUser(null);
        setCompanies([]);
      } finally {
        if (active) setIsLoading(false);
      }
    })();
    return () => {
      active = false;
    };
  }, [loadCompanies, refreshSystemSettings]);

  const setActiveCompanyId = useCallback((id: string) => {
    setActiveCompanyIdState(id);
    if (typeof window !== "undefined") {
      localStorage.setItem("coreacc_company_id", id);
    }
  }, []);

  const setLanguage = useCallback(async (lang: Language) => {
    setLanguageState(lang);
    if (getStoredToken()) {
      try {
        await apiFetch("/auth/language", {
          method: "PUT",
          body: JSON.stringify({ preferredLanguage: lang }),
        });
      } catch {
        // keep local toggle on transient network error
      }
    }
  }, []);

  const loginWithToken = useCallback(
    async (token: string, profile: UserProfileDto) => {
      setStoredToken(token);
      setUser(profile);
      setLanguageState(profile.preferredLanguage);
      await loadCompanies();
      setIsLoading(false);
    },
    [loadCompanies]
  );

  const applyAuthResponse = useCallback((res: AuthResponse) => {
    setStoredToken(res.accessToken);
    setUser(res.user);
    setLanguageState(res.user.preferredLanguage);
  }, []);

  const logout = useCallback(() => {
    setStoredToken(null);
    if (typeof window !== "undefined") {
      localStorage.removeItem("coreacc_company_id");
    }
    setUser(null);
    setCompanies([]);
    setActiveCompanyIdState(null);
  }, []);

  useEffect(() => {
    if (typeof window === "undefined") return;
    const onUnauthorized = () => logout();
    window.addEventListener("coreacc:unauthorized", onUnauthorized);
    return () => window.removeEventListener("coreacc:unauthorized", onUnauthorized);
  }, [logout]);

  useEffect(() => {
    const mins = systemSettings.idleTimeoutMinutes;
    if (typeof window === "undefined" || !user || mins <= 0) return;
    const IDLE_LIMIT_MS = mins * 60 * 1000;
    let timerId = window.setTimeout(() => {
      logout();
      window.location.replace("/login?expired=1");
    }, IDLE_LIMIT_MS);
    let lastReset = Date.now();

    const resetTimer = () => {
      const now = Date.now();
      if (now - lastReset < 5000) return;
      lastReset = now;
      window.clearTimeout(timerId);
      timerId = window.setTimeout(() => {
        logout();
        window.location.replace("/login?expired=1");
      }, IDLE_LIMIT_MS);
    };

    const events: (keyof WindowEventMap)[] = ["mousedown", "keydown", "scroll", "touchstart"];
    events.forEach((ev) => window.addEventListener(ev, resetTimer, { passive: true }));
    return () => {
      window.clearTimeout(timerId);
      events.forEach((ev) => window.removeEventListener(ev, resetTimer));
    };
  }, [user, logout, systemSettings.idleTimeoutMinutes]);

  const activeCompany = companies.find((c) => c.id === activeCompanyId) ?? null;

  return (
    <WorkspaceContext.Provider
      value={{
        user,
        companies,
        activeCompanyId,
        activeCompany,
        fiscalYear,
        language,
        systemSettings,
        isLoading,
        setActiveCompanyId,
        setFiscalYear,
        setLanguage,
        refreshSession,
        refreshCompanies: loadCompanies,
        refreshSystemSettings: async () => {
          await refreshSystemSettings();
        },
        loginWithToken,
        applyAuthResponse,
        logout,
      }}
    >
      {children}
    </WorkspaceContext.Provider>
  );
}

export function useWorkspace() {
  const ctx = useContext(WorkspaceContext);
  if (!ctx) throw new Error("useWorkspace must be used inside WorkspaceProvider");
  return ctx;
}
