import type { PublicSystemSettingsDto } from "@/types/accounting";

export const LAST_ACTIVITY_KEY = "coreacc_last_activity";
export const FISCAL_YEAR_KEY = "coreacc_fiscal_year";

export const FALLBACK_PUBLIC_SETTINGS: PublicSystemSettingsDto = {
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

export function readLastActivity(): number {
  if (typeof window === "undefined") return 0;
  const raw = localStorage.getItem(LAST_ACTIVITY_KEY);
  const parsed = raw ? Number(raw) : 0;
  return Number.isFinite(parsed) && parsed > 0 ? parsed : 0;
}

export function writeLastActivity(timestamp: number = Date.now()) {
  if (typeof window === "undefined") return;
  localStorage.setItem(LAST_ACTIVITY_KEY, String(timestamp));
}

export function resolveFiscalYear(pub: PublicSystemSettingsDto): number {
  if (typeof window !== "undefined") {
    const raw = Number(localStorage.getItem(FISCAL_YEAR_KEY));
    if (Number.isInteger(raw) && raw >= pub.fiscalYearMin && raw <= pub.fiscalYearMax) {
      return raw;
    }
  }
  return pub.defaultFiscalYear;
}

export function writeStoredFiscalYear(year: number) {
  if (typeof window === "undefined") return;
  localStorage.setItem(FISCAL_YEAR_KEY, String(year));
}
