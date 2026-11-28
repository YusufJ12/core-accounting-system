"use client";

import React from "react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { AddCompanyDialog } from "@/components/AddCompanyDialog";
import { EditCompanyDialog } from "@/components/EditCompanyDialog";
import { FirmMonitorPanel } from "@/components/dashboard/FirmMonitorPanel";
import { CompanySetupBanner } from "@/components/shell/CompanySetupBanner";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";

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

  const isSupervisor =
    user?.originType === "InternalFirm" &&
    (user.systemRole === "FirmOwner" || user.systemRole === "FirmSupervisor");
  const isExternalClient = user?.originType === "ExternalClient";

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
          {isSupervisor && <AddCompanyDialog fiscalYear={fiscalYear} language={language} onCreated={refreshCompanies} />}
        </div>

        {announcement && <AlertBanner tone="info">{announcement}</AlertBanner>}

        <CompanySetupBanner company={activeCompany} language={language} />

        {isExternalClient && activeCompany ? (
          <section className="bg-white border border-[#e2e8f0] rounded-md p-4 space-y-3">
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
                <dd className="font-semibold text-[#0f172a] mt-0.5">
                  {t.industries[activeCompany.industryType]}
                </dd>
              </div>
              <div className="p-2.5 bg-[#f8fafc] border border-[#e2e8f0] rounded-md">
                <dt className="text-[#475569]">{t.companies.taxRegime}</dt>
                <dd className="font-semibold text-[#0f172a] mt-0.5">
                  {t.regimes[activeCompany.taxRegime]}
                </dd>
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
        ) : (
          <div tabIndex={0} role="region" aria-labelledby="company-table-title" className="table-wrapper">
            <table className="fin-table fin-table-responsive">
              <caption id="company-table-title" className="sr-only">
                {t.companies.firmTitle}
              </caption>
              <thead>
                <tr>
                  <th scope="col">{t.companies.code}</th>
                  <th scope="col">{t.companies.name}</th>
                  <th scope="col">{t.companies.npwp}</th>
                  <th scope="col">{t.companies.industry}</th>
                  <th scope="col">{t.companies.taxRegime}</th>
                  <th scope="col">{t.companies.pkpStatus}</th>
                  <th scope="col">{t.companies.clientReview}</th>
                  <th scope="col" className="text-right">
                    {t.companies.periodStatus}
                  </th>
                  <th scope="col">{t.periods.action}</th>
                </tr>
              </thead>
              <tbody>
                {companies.map((c) => {
                  const isSelected = c.id === activeCompanyId;
                  return (
                    <tr key={c.id} className={isSelected ? "bg-[#eff6ff]" : undefined}>
                      <td data-label={t.companies.code} className="font-mono-num font-semibold text-[#1e3a8a]">
                        {c.code}
                      </td>
                      <td data-label={t.companies.name} className="font-medium text-[#0f172a]">
                        <div>{language === "zh" && c.nameZh ? c.nameZh : c.name}</div>
                        {language === "id" && c.nameZh && (
                          <div className="text-[11px] text-[#475569]">{c.nameZh}</div>
                        )}
                      </td>
                      <td data-label={t.companies.npwp} className="font-mono-num text-[#334155]">
                        {c.npwp}
                      </td>
                      <td data-label={t.companies.industry}>{t.industries[c.industryType]}</td>
                      <td data-label={t.companies.taxRegime}>{t.regimes[c.taxRegime]}</td>
                      <td data-label={t.companies.pkpStatus}>
                        <span
                          className={`px-1.5 py-0.5 rounded text-[11px] font-medium ${
                            c.isPkp ? "bg-slate-100 text-[#0f172a]" : "bg-slate-50 text-[#64748b]"
                          }`}
                        >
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
                            onClick={() => setActiveCompanyId(c.id)}
                            className={`px-2 py-1 rounded text-[11px] font-semibold border ${
                              isSelected
                                ? "bg-[#1e3a8a] text-white border-[#1e3a8a]"
                                : "bg-white text-[#1e3a8a] border-[#cbd5e1] hover:bg-[#f1f5f9]"
                            }`}
                          >
                            {isSelected ? t.companies.activeMode : t.companies.selectAction}
                          </button>
                          {isSupervisor && (
                            <EditCompanyDialog company={c} fiscalYear={fiscalYear} language={language} onUpdated={refreshCompanies} />
                          )}
                        </div>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}

        {!isExternalClient && (
          <FirmMonitorPanel
            year={fiscalYear}
            language={language}
            activeCompanyId={activeCompanyId}
            onSelectCompany={setActiveCompanyId}
          />
        )}
      </div>
    </WorkspaceShell>
  );
}
