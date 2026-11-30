"use client";

import React from "react";
import { getDictionary } from "@/i18n";
import type { CompanyDto, Language, PublicSystemSettingsDto } from "@/types/accounting";

interface Props {
  settings: PublicSystemSettingsDto;
  language: Language;
  activeCompany?: CompanyDto | null;
  fiscalYear?: number;
}

export function AppFooter({ settings, language, activeCompany, fiscalYear }: Props) {
  const t = getDictionary(language);
  const year = new Date().getFullYear();
  const appName = language === "zh" ? settings.appNameZh || settings.appNameId : settings.appNameId;
  const firmName = language === "zh" ? settings.firmNameZh || settings.firmNameId : settings.firmNameId;
  const footerText = language === "zh" ? settings.footerTextZh || settings.footerTextId : settings.footerTextId;

  return (
    <footer className="no-print sticky bottom-0 z-20 shrink-0 mt-auto min-h-10 md:h-10 py-1.5 md:py-0 bg-white border-t border-[#e2e8f0] px-3 sm:px-4 md:px-6 flex items-center text-[11px] text-[#475569] max-w-full overflow-hidden">
      <div className="w-full flex flex-wrap md:flex-nowrap items-center justify-between gap-x-2 gap-y-0.5 md:gap-4 min-w-0">
        <div className="flex items-center gap-2 min-w-0 overflow-hidden max-w-full">
          <span className="font-semibold text-[#0f172a] shrink-0">{firmName}</span>
          {settings.firmLicenseNo && (
            <>
              <span className="text-[#cbd5e1] shrink-0 hidden sm:inline" aria-hidden="true">|</span>
              <span className="font-mono-num shrink-0 hidden sm:inline">
                {t.settings.footerLicensePrefix} {settings.firmLicenseNo}
              </span>
            </>
          )}
          {footerText && (
            <>
              <span className="text-[#cbd5e1] shrink-0 hidden md:inline" aria-hidden="true">|</span>
              <span className="truncate hidden md:inline">{footerText}</span>
            </>
          )}
        </div>

        <div className="flex flex-wrap sm:flex-nowrap items-center gap-x-2 gap-y-0.5 font-mono-num min-w-0 max-w-full">
          {activeCompany && fiscalYear && (
            <>
              <span className="text-[#1e3a8a] font-semibold shrink-0">
                {activeCompany.code} ({fiscalYear})
              </span>
              <span className="text-[#cbd5e1] shrink-0" aria-hidden="true">|</span>
            </>
          )}
          {settings.supportContact && (
            <>
              <span className="truncate max-w-[180px] sm:max-w-none">
                {t.settings.footerSupportPrefix} {settings.supportContact}
              </span>
              <span className="text-[#cbd5e1] shrink-0 hidden sm:inline" aria-hidden="true">|</span>
            </>
          )}
          <span className="text-[#0f172a] font-medium shrink-0 hidden sm:inline">
            {year} {appName}
          </span>
        </div>
      </div>
    </footer>
  );
}
