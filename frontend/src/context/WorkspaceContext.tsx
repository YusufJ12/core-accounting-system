"use client";

import React, { createContext, useCallback, useContext, useEffect, useState } from "react";
import { apiFetch, getStoredToken, setStoredToken } from "@/lib/api";
import { applyBrowserFavicon, readCachedPublicBranding, writeCachedPublicBranding } from "@/lib/favicon";
import type { AuthResponse, CompanyDto, Language, PublicSystemSettingsDto, UserProfileDto } from "@/types/accounting";

const FALLBACK_PUBLIC_SETTINGS: PublicSystemSettingsDto = {
  appNameId: "CoreAccounting",
  appNameZh: "CoreAccounting",
  appSubtitleId: "Sistem Pembukuan Multi-Entitas & Kertas Kerja Pajak",
  appSubtitleZh: "多企业核心账务与税务工作底稿系统",
  brandShortCode: "CA",
  firmNameId: "",
  firmNameZh: "",
  firmLicenseNo: "",
  footerTextId: "",
  footerTextZh: "",
  supportContact: "",
  defaultCurrencyCode: "IDR",
  defaultFiscalYear: 2026,
  fiscalYearMin: 2024,
  fiscalYearMax: 2028,
  showLoginDemoPanel: false,
  defaultExportLangMode: "auto",
  idleTimeoutMinutes: 30,
  appLogoDataUrl: null,
  faviconDataUrl: null,
  systemAnnouncementId: null,
  systemAnnouncementZh: null,
  demoAccounts: [],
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
      applyBrowserFavicon(settings);
    }
  }, []);

  const refreshSystemSettings = useCallback(async () => {
    try {
      const pub = await apiFetch<PublicSystemSettingsDto>("/system-settings/public");
      setSystemSettings(pub);
      writeCachedPublicBranding(pub);
      return pub;
    } catch {
      const cached = readCachedPublicBranding(FALLBACK_PUBLIC_SETTINGS);
      setSystemSettings(cached);
      return cached;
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
    applyBrowserFavicon(readCachedPublicBranding(FALLBACK_PUBLIC_SETTINGS));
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
