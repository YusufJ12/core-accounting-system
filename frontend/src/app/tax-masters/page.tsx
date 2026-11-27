"use client";

import React, { useCallback, useEffect, useState } from "react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { AddTaxRuleDialog } from "@/components/masters/AddTaxRuleDialog";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { apiFetch } from "@/lib/api";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type {
  AccountTypeDto,
  FiscalDepreciationGroupDto,
  SptAccountMappingDto,
  TaxRegulationDto,
} from "@/types/accounting";

type MasterTab = "regulations" | "depreciation" | "accountTypes" | "sptMappings";

export default function TaxMastersPage() {
  const { user, language } = useWorkspace();
  const t = getDictionary(language);

  const isInternal = user?.originType === "InternalFirm";
  const isSupervisor =
    isInternal && (user?.systemRole === "FirmOwner" || user?.systemRole === "FirmSupervisor");

  const [activeTab, setActiveTab] = useState<MasterTab>("regulations");
  const [asOfDate, setAsOfDate] = useState("");
  const [regulations, setRegulations] = useState<TaxRegulationDto[]>([]);
  const [depGroups, setDepGroups] = useState<FiscalDepreciationGroupDto[]>([]);
  const [accountTypes, setAccountTypes] = useState<AccountTypeDto[]>([]);
  const [sptMappings, setSptMappings] = useState<SptAccountMappingDto[]>([]);
  const [error, setError] = useState("");

  const loadRegulations = useCallback(async (targetDate: string) => {
    if (!isInternal) return;
    try {
      const qs = targetDate ? `?asOfDate=${encodeURIComponent(targetDate)}` : "";
      const list = await apiFetch<TaxRegulationDto[]>(`/masters/tax-regulations${qs}`);
      setRegulations(list);
      setError("");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    }
  }, [isInternal]);

  useEffect(() => {
    if (!isInternal) return;
    let active = true;
    const qs = asOfDate ? `?asOfDate=${encodeURIComponent(asOfDate)}` : "";
    apiFetch<TaxRegulationDto[]>(`/masters/tax-regulations${qs}`)
      .then((list) => {
        if (active) setRegulations(list);
      })
      .catch((err) => {
        if (active) setError(err instanceof Error ? err.message : "Error");
      });
    return () => {
      active = false;
    };
  }, [isInternal, asOfDate]);

  useEffect(() => {
    if (!isInternal) return;
    let active = true;
    Promise.all([
      apiFetch<FiscalDepreciationGroupDto[]>("/masters/depreciation-groups"),
      apiFetch<AccountTypeDto[]>("/masters/account-types"),
      apiFetch<SptAccountMappingDto[]>("/masters/spt-mappings"),
    ])
      .then(([deps, types, spts]) => {
        if (!active) return;
        setDepGroups(deps);
        setAccountTypes(types);
        setSptMappings(spts);
      })
      .catch((err) => {
        if (active) setError(err instanceof Error ? err.message : "Error");
      });
    return () => {
      active = false;
    };
  }, [isInternal]);

  const tabOrder: MasterTab[] = ["regulations", "depreciation", "accountTypes", "sptMappings"];
  const handleTabKeyDown = (e: React.KeyboardEvent, idx: number) => {
    if (e.key === "ArrowRight") {
      e.preventDefault();
      const next = tabOrder[(idx + 1) % tabOrder.length];
      setActiveTab(next);
      document.getElementById(`tab-${next}`)?.focus();
    } else if (e.key === "ArrowLeft") {
      e.preventDefault();
      const prev = tabOrder[(idx - 1 + tabOrder.length) % tabOrder.length];
      setActiveTab(prev);
      document.getElementById(`tab-${prev}`)?.focus();
    }
  };

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-lg font-semibold text-[#0f172a]">{t.masters.title}</h1>
            <p className="text-xs text-[#475569] mt-0.5">{t.masters.desc}</p>
          </div>
          {isSupervisor && activeTab === "regulations" && (
            <AddTaxRuleDialog language={language} onCreated={() => loadRegulations(asOfDate)} />
          )}
        </div>

        {!isInternal ? (
          <AlertBanner tone="error">{t.common.forbidden}</AlertBanner>
        ) : (
          <>
            {error && <AlertBanner tone="error">{error}</AlertBanner>}

            <div
              role="tablist"
              aria-label={t.masters.title}
              className="flex overflow-x-auto border-b border-[#e2e8f0] bg-white rounded-t-md px-2"
            >
              {tabOrder.map((tab, idx) => {
                const selected = activeTab === tab;
                return (
                  <button
                    key={tab}
                    id={`tab-${tab}`}
                    type="button"
                    role="tab"
                    aria-selected={selected}
                    tabIndex={selected ? 0 : -1}
                    onClick={() => setActiveTab(tab)}
                    onKeyDown={(e) => handleTabKeyDown(e, idx)}
                    className={`relative shrink-0 px-4 py-2.5 text-xs font-medium whitespace-nowrap ${
                      selected
                        ? "text-[#1e3a8a] after:content-[''] after:absolute after:inset-x-0 after:bottom-0 after:border-b-[3px] after:border-[#1e3a8a]"
                        : "text-[#475569] hover:text-[#0f172a]"
                    }`}
                  >
                    {t.masters.tabs[tab]}
                  </button>
                );
              })}
            </div>

            <div
              role="tabpanel"
              aria-labelledby="tab-regulations"
              hidden={activeTab !== "regulations"}
            >
              <div className="space-y-3">
                <div className="bg-white border border-[#e2e8f0] rounded-md p-3 flex flex-wrap items-center gap-3 text-xs">
                  <label htmlFor="sim-date" className="font-medium text-[#334155]">
                    {t.masters.checkDateLabel}:
                  </label>
                  <input
                    id="sim-date"
                    type="date"
                    value={asOfDate}
                    onChange={(e) => setAsOfDate(e.target.value)}
                    className="h-8 px-2 border border-[#cbd5e1] rounded-md font-mono-num"
                  />
                  {asOfDate && (
                    <button
                      type="button"
                      onClick={() => setAsOfDate("")}
                      className="h-8 px-2.5 rounded-md border border-[#cbd5e1] text-[#334155] hover:bg-[#f1f5f9]"
                    >
                      {t.masters.showAllDates}
                    </button>
                  )}
                </div>

                <div tabIndex={0} role="region" aria-label={t.masters.tabs.regulations} className="table-wrapper">
                  <table className="fin-table fin-table-responsive">
                    <thead>
                      <tr>
                        <th scope="col">{t.masters.ruleCode}</th>
                        <th scope="col">{t.masters.ruleName}</th>
                        <th scope="col">{t.masters.regRef}</th>
                        <th scope="col">{t.masters.effectiveFrom}</th>
                        <th scope="col">{t.masters.effectiveTo}</th>
                        <th scope="col" className="text-right">{t.masters.rate}</th>
                        <th scope="col" className="text-right">{t.masters.dppFactor}</th>
                      </tr>
                    </thead>
                    <tbody>
                      {regulations.map((r) => (
                        <tr key={r.id}>
                          <td data-label={t.masters.ruleCode} className="font-mono-num font-semibold text-[#1e3a8a]">
                            {r.ruleCode}
                          </td>
                          <td data-label={t.masters.ruleName}>
                            <div className="font-medium text-[#0f172a]">
                              {language === "zh" ? r.nameZh : r.nameId}
                            </div>
                            {r.notes && <div className="text-[11px] text-[#475569]">{r.notes}</div>}
                          </td>
                          <td data-label={t.masters.regRef}>{r.regulationRef}</td>
                          <td data-label={t.masters.effectiveFrom} className="font-mono-num">{r.effectiveFrom}</td>
                          <td data-label={t.masters.effectiveTo} className="font-mono-num">
                            {r.effectiveTo ?? <span className="text-[#0f766e] font-medium">{t.masters.ongoing}</span>}
                          </td>
                          <td data-label={t.masters.rate} className="text-right font-mono-num font-semibold">
                            {r.standardRatePercent.toFixed(2)}%
                          </td>
                          <td data-label={t.masters.dppFactor} className="text-right font-mono-num">
                            {r.dppFactorNumerator}/{r.dppFactorDenominator}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>
            </div>

            <div role="tabpanel" aria-labelledby="tab-depreciation" hidden={activeTab !== "depreciation"}>
              <div tabIndex={0} role="region" aria-label={t.masters.tabs.depreciation} className="table-wrapper">
                <table className="fin-table fin-table-responsive">
                  <thead>
                    <tr>
                      <th scope="col">{t.coa.code}</th>
                      <th scope="col">{t.masters.ruleName}</th>
                      <th scope="col">{t.projects.category}</th>
                      <th scope="col" className="text-right">{t.masters.usefulLife}</th>
                      <th scope="col" className="text-right">{t.masters.slRate}</th>
                      <th scope="col" className="text-right">{t.masters.dbRate}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {depGroups.map((g) => (
                      <tr key={g.id}>
                        <td data-label={t.coa.code} className="font-mono-num font-semibold text-[#1e3a8a]">{g.code}</td>
                        <td data-label={t.masters.ruleName} className="font-medium text-[#0f172a]">
                          {language === "zh" ? g.nameZh : g.nameId}
                        </td>
                        <td data-label={t.projects.category}>{t.masters.assetKinds[g.assetKind]}</td>
                        <td data-label={t.masters.usefulLife} className="text-right font-mono-num">{g.usefulLifeYears}</td>
                        <td data-label={t.masters.slRate} className="text-right font-mono-num">
                          {g.straightLineRatePercent.toFixed(2)}%
                        </td>
                        <td data-label={t.masters.dbRate} className="text-right font-mono-num">
                          {g.decliningBalanceRatePercent ? `${g.decliningBalanceRatePercent.toFixed(2)}%` : "-"}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>

            <div role="tabpanel" aria-labelledby="tab-accountTypes" hidden={activeTab !== "accountTypes"}>
              <div tabIndex={0} role="region" aria-label={t.masters.tabs.accountTypes} className="table-wrapper">
                <table className="fin-table fin-table-responsive">
                  <thead>
                    <tr>
                      <th scope="col">{t.coa.code}</th>
                      <th scope="col">{t.coa.nameId}</th>
                      <th scope="col">{t.coa.nameZh}</th>
                      <th scope="col">{t.coa.normalBalance}</th>
                      <th scope="col">{t.coa.position}</th>
                      <th scope="col">{t.coa.fiscalCategory}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {accountTypes.map((at) => (
                      <tr key={at.id}>
                        <td data-label={t.coa.code} className="font-mono-num font-semibold text-[#1e3a8a]">{at.code}</td>
                        <td data-label={t.coa.nameId} className="font-medium text-[#0f172a]">{at.nameId}</td>
                        <td data-label={t.coa.nameZh}>{at.nameZh}</td>
                        <td data-label={t.coa.normalBalance}>
                          {at.normalBalance === "Debit" ? t.coa.debit : t.coa.credit}
                        </td>
                        <td data-label={t.coa.position}>
                          {at.reportPosition === "BalanceSheet" ? t.coa.balanceSheet : t.coa.incomeStatement}
                        </td>
                        <td data-label={t.coa.fiscalCategory}>{t.coa.fiscalLabels[at.defaultFiscalCategory]}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>

            <div role="tabpanel" aria-labelledby="tab-sptMappings" hidden={activeTab !== "sptMappings"}>
              <div tabIndex={0} role="region" aria-label={t.masters.tabs.sptMappings} className="table-wrapper">
                <table className="fin-table fin-table-responsive">
                  <thead>
                    <tr>
                      <th scope="col">{t.coa.code}</th>
                      <th scope="col">{t.coa.nameId}</th>
                      <th scope="col">{t.coa.nameZh}</th>
                      <th scope="col">{t.coa.position}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {sptMappings.map((s) => (
                      <tr key={s.id}>
                        <td data-label={t.coa.code} className="font-mono-num font-semibold text-[#1e3a8a]">{s.code}</td>
                        <td data-label={t.coa.nameId} className="font-medium text-[#0f172a]">{s.nameId}</td>
                        <td data-label={t.coa.nameZh}>{s.nameZh}</td>
                        <td data-label={t.coa.position}>
                          {s.reportPosition === "BalanceSheet" ? t.coa.balanceSheet : t.coa.incomeStatement}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          </>
        )}
      </div>
    </WorkspaceShell>
  );
}
