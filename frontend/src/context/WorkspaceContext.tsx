"use client";

import React, { createContext, useCallback, useContext, useEffect, useState } from "react";
import { useIdleSessionGuard } from "@/hooks/useIdleSessionGuard";
import { notifyUrlQueryChanged } from "@/hooks/useUrlQueryParams";
import { apiFetch, getStoredToken, setStoredToken } from "@/lib/api";
import { applyBrowserFavicon, readCachedPublicBranding, writeCachedPublicBranding } from "@/lib/favicon";
import {
  FALLBACK_PUBLIC_SETTINGS,
  LAST_ACTIVITY_KEY,
  readLastActivity,
  resolveFiscalYear,
  writeLastActivity,
  writeStoredFiscalYear,
} from "@/lib/sessionDefaults";
import type { AuthResponse, CompanyDto, Language, PublicSystemSettingsDto, UserProfileDto } from "@/types/accounting";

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
  const [fiscalYear, setFiscalYearState] = useState<number>(2026);
  const [language, setLanguageState] = useState<Language>("id");
  const [systemSettings, setSystemSettings] = useState<PublicSystemSettingsDto>(FALLBACK_PUBLIC_SETTINGS);
  const [isLoading, setIsLoading] = useState<boolean>(true);

  const setFiscalYear = useCallback((year: number) => {
    setFiscalYearState(year);
    writeStoredFiscalYear(year);
  }, []);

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

  const clearLocalSession = useCallback(() => {
    setStoredToken(null);
    if (typeof window !== "undefined") {
      localStorage.removeItem("coreacc_company_id");
      localStorage.removeItem(LAST_ACTIVITY_KEY);
    }
    setUser(null);
    setCompanies([]);
    setActiveCompanyIdState(null);
  }, []);

  const logout = useCallback(() => {
    if (getStoredToken()) {
      void apiFetch("/auth/logout", { method: "POST", keepalive: true }).catch(() => undefined);
    }
    clearLocalSession();
  }, [clearLocalSession]);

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
    if (!getStoredToken()) {
      clearLocalSession();
      setFiscalYearState(resolveFiscalYear(pub));
      setIsLoading(false);
      return;
    }
    try {
      const me = await apiFetch<UserProfileDto>("/auth/me");
      setUser(me);
      setLanguageState(me.preferredLanguage);
      await loadCompanies();
    } catch {
      clearLocalSession();
    } finally {
      setIsLoading(false);
    }
  }, [clearLocalSession, loadCompanies, refreshSystemSettings]);

  useEffect(() => {
    let active = true;
    applyBrowserFavicon(readCachedPublicBranding(FALLBACK_PUBLIC_SETTINGS));
    (async () => {
      const pub = await refreshSystemSettings();
      if (!active) return;
      setFiscalYearState(resolveFiscalYear(pub));

      if (!getStoredToken()) {
        if (active) setIsLoading(false);
        return;
      }

      if (pub.idleTimeoutMinutes > 0) {
        const lastActive = readLastActivity();
        if (lastActive > 0 && Date.now() - lastActive > pub.idleTimeoutMinutes * 60 * 1000) {
          logout();
          if (active) setIsLoading(false);
          if (typeof window !== "undefined" && !window.location.pathname.startsWith("/login")) {
            window.location.replace("/login?expired=1");
          }
          return;
        }
      }

      try {
        const me = await apiFetch<UserProfileDto>("/auth/me");
        if (!active) return;
        setUser(me);
        setLanguageState(me.preferredLanguage);
        writeLastActivity();
        await loadCompanies();
      } catch {
        if (!active) return;
        clearLocalSession();
      } finally {
        if (active) setIsLoading(false);
      }
    })();
    return () => {
      active = false;
    };
  }, [clearLocalSession, loadCompanies, logout, refreshSystemSettings]);

  const setActiveCompanyId = useCallback((id: string) => {
    setActiveCompanyIdState((prev) => {
      if (prev && prev !== id && typeof window !== "undefined") {
        const params = new URLSearchParams(window.location.search);
        if (params.has("accountId") || params.has("projectId")) {
          params.delete("accountId");
          params.delete("projectId");
          const qs = params.toString();
          window.history.replaceState(null, "", qs ? `${window.location.pathname}?${qs}` : window.location.pathname);
          notifyUrlQueryChanged();
        }
      }
      return id;
    });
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
      writeLastActivity();
      setUser(profile);
      setLanguageState(profile.preferredLanguage);
      await loadCompanies();
      setIsLoading(false);
    },
    [loadCompanies]
  );

  const applyAuthResponse = useCallback((res: AuthResponse) => {
    setStoredToken(res.accessToken);
    writeLastActivity();
    setUser(res.user);
    setLanguageState(res.user.preferredLanguage);
  }, []);

  useEffect(() => {
    if (typeof window === "undefined") return;
    const onUnauthorized = () => clearLocalSession();
    window.addEventListener("coreacc:unauthorized", onUnauthorized);
    return () => window.removeEventListener("coreacc:unauthorized", onUnauthorized);
  }, [clearLocalSession]);

  useIdleSessionGuard(Boolean(user), systemSettings.idleTimeoutMinutes, logout, clearLocalSession);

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
