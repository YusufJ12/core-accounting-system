"use client";

import React, { useCallback, useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { AddCompanyDialog } from "@/components/AddCompanyDialog";
import { EditCompanyDialog } from "@/components/EditCompanyDialog";
import { FirmMonitorPanel } from "@/components/dashboard/FirmMonitorPanel";
import { CompanySetupBanner } from "@/components/shell/CompanySetupBanner";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { UnderlineTabs } from "@/components/ui/UnderlineTabs";
import { apiFetch } from "@/lib/api";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { CompanyDto } from "@/types/accounting";

export default function WorkspaceHomePage() {
  const {
    user,
    companies,
    activeCompany,
    activeCompanyId,
    fiscalYear,
    language,
    systemSettings,
    setActiveCompanyId,
    refreshCompanies,
  } = useWorkspace();
  const t = getDictionary(language);

  const router = useRouter();
  const isSupervisor =
    user?.originType === "InternalFirm" &&
    (user.systemRole === "FirmOwner" || user.systemRole === "FirmSupervisor");
  const isExternalClient = user?.originType === "ExternalClient";
  const isClientInput = isExternalClient && activeCompany?.effectiveRole === "ClientInput";

  useEffect(() => {
    if (isClientInput) {
      router.replace("/journals");
    }
  }, [isClientInput, router]);

  const [overviewTab, setOverviewTab] = useState<"companies" | "monitor">("companies");
  const [showInactive, setShowInactive] = useState(false);
  const [allCompanies, setAllCompanies] = useState<CompanyDto[] | null>(null);

  const loadWithInactive = useCallback(async () => {
    if (!isSupervisor) return;
    try {
      setAllCompanies(await apiFetch<CompanyDto[]>("/companies?includeInactive=true"));
    } catch (err) {
      console.error("Failed loading inactive companies:", err);
      setAllCompanies(null);
    }
  }, [isSupervisor]);

  useEffect(() => {
    if (!showInactive || !isSupervisor) return;
    let active = true;
    apiFetch<CompanyDto[]>("/companies?includeInactive=true")
      .then((list) => active && setAllCompanies(list))
      .catch((err) => {
        console.error("Failed loading inactive companies:", err);
        if (active) setAllCompanies(null);
      });
    return () => { active = false; };
  }, [showInactive, isSupervisor]);

  const handleCompanyMutated = useCallback(async () => {
    await refreshCompanies();
    if (showInactive && isSupervisor) await loadWithInactive();
  }, [refreshCompanies, showInactive, isSupervisor, loadWithInactive]);

  const displayedCompanies = showInactive && isSupervisor && allCompanies ? allCompanies : companies;

  const announcement =
    language === "zh"
      ? systemSettings.systemAnnouncementZh || systemSettings.systemAnnouncementId
      : systemSettings.systemAnnouncementId;

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-lg font-semibold text-[#0f172a]">
              {isExternalClient ? t.companies.clientTitle : t.companies.firmTitle}
            </h1>
            <p className="text-xs text-[#475569] mt-0.5">
              {isExternalClient ? t.companies.clientDesc : t.companies.firmDesc}
            </p>
          </div>
          {isSupervisor && (
            <div data-tour="home-add-company" className="flex flex-wrap items-center gap-3">
              {overviewTab === "companies" && (
                <label className="inline-flex items-center gap-1.5 text-xs text-[#334155] cursor-pointer">
                  <input
                    type="checkbox"
                    checked={showInactive}
                    onChange={(e) => setShowInactive(e.target.checked)}
                  />
                  <span>{t.crud.showInactiveCompanies}</span>
                </label>
              )}
              <AddCompanyDialog fiscalYear={fiscalYear} language={language} onCreated={handleCompanyMutated} />
            </div>
          )}
        </div>

        {announcement && <AlertBanner tone="info">{announcement}</AlertBanner>}

        <CompanySetupBanner company={activeCompany} language={language} />

        {!isExternalClient && (
          <div data-tour="home-tabs">
            <UnderlineTabs
              activeKey={overviewTab}
              onChange={setOverviewTab}
              ariaLabel={t.companies.firmTitle}
              items={[
                { key: "companies", label: `${t.polish.tabOverviewCompanies} (${displayedCompanies.length})` },
                { key: "monitor", label: t.polish.tabOverviewMonitor },
              ]}
            />
          </div>
        )}

        {isExternalClient && activeCompany ? (
          <section data-tour="home-client-card" className="bg-white border border-[#e2e8f0] rounded-md p-4 space-y-3">
            <div className="flex flex-wrap items-center justify-between gap-2 pb-3 border-b border-[#e2e8f0]">
              <div>
                <span className="font-mono-num text-xs font-semibold px-2 py-0.5 rounded bg-[#eff6ff] text-[#1e3a8a] mr-2">
                  {activeCompany.code}
                </span>
                <span className="text-sm font-semibold text-[#0f172a]">
                  {language === "zh" && activeCompany.nameZh ? activeCompany.nameZh : activeCompany.name}
                </span>
              </div>
              <span className="text-xs font-medium px-2 py-0.5 rounded bg-[#f1f5f9] text-[#0f172a] border border-[#cbd5e1]">
                {t.companies.clientPermissionNote}: {t.roles[activeCompany.effectiveRole]}
              </span>
            </div>

            <dl className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3 text-xs">
              <div className="p-2.5 bg-[#f8fafc] border border-[#e2e8f0] rounded-md">
                <dt className="text-[#475569]">{t.companies.npwp}</dt>
                <dd className="font-mono-num font-semibold text-[#0f172a] mt-0.5">{activeCompany.npwp}</dd>
              </div>
              <div className="p-2.5 bg-[#f8fafc] border border-[#e2e8f0] rounded-md">
                <dt className="text-[#475569]">{t.companies.industry}</dt>
                <dd className="font-semibold text-[#0f172a] mt-0.5">{t.industries[activeCompany.industryType]}</dd>
              </div>
              <div className="p-2.5 bg-[#f8fafc] border border-[#e2e8f0] rounded-md">
                <dt className="text-[#475569]">{t.companies.taxRegime}</dt>
                <dd className="font-semibold text-[#0f172a] mt-0.5">{t.regimes[activeCompany.taxRegime]}</dd>
              </div>
              <div className="p-2.5 bg-[#f8fafc] border border-[#e2e8f0] rounded-md">
                <dt className="text-[#475569]">{t.companies.periodStatus}</dt>
                <dd className="font-mono-num font-semibold text-[#0f766e] mt-0.5">
                  {activeCompany.openPeriodsCount} {t.companies.openCount} / {activeCompany.lockedPeriodsCount}{" "}
                  {t.companies.lockedCount}
                </dd>
              </div>
            </dl>
          </section>
        ) : overviewTab === "companies" ? (
          <div data-tour="home-companies-table" tabIndex={0} role="region" aria-labelledby="company-table-title" className="table-wrapper">
            <table className="fin-table fin-table-responsive">
              <caption id="company-table-title" className="sr-only">{t.companies.firmTitle}</caption>
              <thead>
                <tr>
                  <th scope="col">{t.companies.code}</th>
                  <th scope="col">{t.companies.name}</th>
                  <th scope="col">{t.companies.npwp}</th>
                  <th scope="col">{t.companies.industry}</th>
                  <th scope="col">{t.companies.taxRegime}</th>
                  <th scope="col">{t.companies.pkpStatus}</th>
                  <th scope="col">{t.companies.clientReview}</th>
                  <th scope="col" className="text-right">{t.companies.periodStatus}</th>
                  <th scope="col">{t.periods.action}</th>
                </tr>
              </thead>
              <tbody>
                {displayedCompanies.map((c) => {
                  const isSelected = c.id === activeCompanyId;
                  return (
                    <tr key={c.id} className={!c.isActive ? "opacity-65 bg-[#f8fafc]" : isSelected ? "bg-[#eff6ff]" : undefined}>
                      <td data-label={t.companies.code} className="font-mono-num font-semibold text-[#1e3a8a]">
                        <div>{c.code}</div>
                        {!c.isActive && (
                          <span className="inline-block mt-0.5 px-1.5 py-0.5 rounded text-[10px] font-medium bg-slate-200 text-[#475569]">
                            {t.crud.inactiveBadge}
                          </span>
                        )}
                      </td>
                      <td data-label={t.companies.name} className="font-medium text-[#0f172a]">
                        <div>{language === "zh" && c.nameZh ? c.nameZh : c.name}</div>
                        {language === "id" && c.nameZh && (
                          <div className="text-[11px] text-[#475569]">{c.nameZh}</div>
                        )}
                      </td>
                      <td data-label={t.companies.npwp} className="font-mono-num text-[#334155]">{c.npwp}</td>
                      <td data-label={t.companies.industry}>{t.industries[c.industryType]}</td>
                      <td data-label={t.companies.taxRegime}>{t.regimes[c.taxRegime]}</td>
                      <td data-label={t.companies.pkpStatus}>
                        <span className={`px-1.5 py-0.5 rounded text-[11px] font-medium ${c.isPkp ? "bg-slate-100 text-[#0f172a]" : "bg-slate-50 text-[#64748b]"}`}>
                          {c.isPkp ? t.companies.pkpYes : t.companies.pkpNo}
                        </span>
                      </td>
                      <td data-label={t.companies.clientReview} className="text-[#334155]">
                        {c.requireClientReview ? t.companies.reviewRequired : t.companies.reviewDirect}
                      </td>
                      <td data-label={t.companies.periodStatus} className="text-right font-mono-num tabular-nums">
                        <span className="text-[#0f766e]">{c.openPeriodsCount}</span> /{" "}
                        <span className="text-[#b91c1c]">{c.lockedPeriodsCount}</span>
                      </td>
                      <td data-label={t.periods.action}>
                        <div className="flex flex-wrap items-center gap-1.5">
                          <button
                            type="button"
                            disabled={!c.isActive}
                            onClick={() => setActiveCompanyId(c.id)}
                            className={`px-2 py-1 rounded text-[11px] font-semibold border disabled:opacity-40 ${
                              isSelected
                                ? "bg-[#1e3a8a] text-white border-[#1e3a8a]"
                                : "bg-white text-[#1e3a8a] border-[#cbd5e1] hover:bg-[#f1f5f9]"
                            }`}
                          >
                            {isSelected ? t.companies.activeMode : t.companies.selectAction}
                          </button>
                          {isSupervisor && (
                            <EditCompanyDialog company={c} fiscalYear={fiscalYear} language={language} onUpdated={handleCompanyMutated} />
                          )}
                        </div>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        ) : (
          <div data-tour="home-monitor-panel">
            <FirmMonitorPanel
              year={fiscalYear}
              language={language}
              activeCompanyId={activeCompanyId}
              onSelectCompany={setActiveCompanyId}
            />
          </div>
        )}
      </div>
    </WorkspaceShell>
  );
}
