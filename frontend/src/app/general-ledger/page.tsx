"use client";

import React, { useEffect, useMemo, useState } from "react";
import { ChevronDown, ChevronsDownUp, ChevronsUpDown } from "lucide-react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { JournalDetailDialog } from "@/components/journals/JournalDetailDialog";
import { ReportExportToolbar } from "@/components/reports/ReportExportToolbar";
import { AccountCombobox } from "@/components/ui/AccountCombobox";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { SearchableSelect } from "@/components/ui/SearchableSelect";
import { useJournalQuickView } from "@/hooks/useJournalQuickView";
import { useUrlSearch } from "@/hooks/useUrlQueryParams";
import { apiFetch } from "@/lib/api";
import { formatIdr } from "@/lib/format";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { AccountDto, CompanyProjectDto, GeneralLedgerReportDto } from "@/types/accounting";

function parseMonthParam(raw: string | null, fallback: number): number {
  const n = Number(raw);
  return Number.isInteger(n) && n >= 1 && n <= 12 ? n : fallback;
}

export default function GeneralLedgerPage() {
  const { user, activeCompany, activeCompanyId, fiscalYear, language } = useWorkspace();
  const t = getDictionary(language);
  const isInternal = user?.originType === "InternalFirm";
  const urlSearch = useUrlSearch();
  const urlParams = useMemo(() => new URLSearchParams(urlSearch), [urlSearch]);

  const filterScope = `${activeCompanyId ?? ""}|${urlSearch}`;
  const [filterOverride, setFilterOverride] = useState<{
    scope: string;
    fromMonth?: number;
    toMonth?: number;
    accountId?: string;
    projectId?: string;
  }>({ scope: "" });
  const ov = filterOverride.scope === filterScope ? filterOverride : null;
  const fromMonth = ov?.fromMonth ?? parseMonthParam(urlParams.get("fromMonth"), 1);
  const toMonth = ov?.toMonth ?? parseMonthParam(urlParams.get("toMonth"), 12);
  const accountId = ov?.accountId ?? (urlParams.get("accountId") ?? "");
  const projectId = ov?.projectId ?? (urlParams.get("projectId") ?? "");
  const tm = Math.max(fromMonth, toMonth);

  const patchFilters = (patch: Partial<{ fromMonth: number; toMonth: number; accountId: string; projectId: string }>) =>
    setFilterOverride((prev) => ({ ...(prev.scope === filterScope ? prev : { scope: filterScope }), ...patch }));

  const [reloadTick, setReloadTick] = useState(0);
  const [meta, setMeta] = useState<{ co: string; accounts: AccountDto[]; projects: CompanyProjectDto[] }>({ co: "", accounts: [], projects: [] });
  const [loaded, setLoaded] = useState<{ key: string; report: GeneralLedgerReportDto; openIds: Set<string> } | null>(null);
  const [errorState, setErrorState] = useState<{ key: string; msg: string } | null>(null);

  const accounts = meta.co === (activeCompanyId ?? "") ? meta.accounts : [];
  const projects = meta.co === (activeCompanyId ?? "") ? meta.projects : [];
  const queryKey = activeCompanyId ? `${activeCompanyId}:${fiscalYear}:${fromMonth}:${tm}:${accountId}:${projectId}:${reloadTick}` : "";
  const report = loaded?.key === queryKey ? loaded.report : null;
  const openIds = useMemo(() => (loaded?.key === queryKey ? loaded.openIds : new Set<string>()), [loaded, queryKey]);
  const error = errorState?.key === queryKey ? errorState.msg : "";

  const { inspecting, openJournal, closeJournal } = useJournalQuickView(activeCompanyId, (msg) =>
    setErrorState({ key: queryKey, msg })
  );

  useEffect(() => {
    if (!activeCompanyId) return;
    let active = true;
    Promise.all([
      apiFetch<AccountDto[]>("/accounts", { companyId: activeCompanyId }),
      apiFetch<CompanyProjectDto[]>("/projects", { companyId: activeCompanyId }),
    ])
      .then(([accs, projs]) => active && setMeta({ co: activeCompanyId, accounts: accs, projects: projs }))
      .catch((err) => active && setErrorState({ key: queryKey, msg: err instanceof Error ? err.message : "Error" }));
    return () => { active = false; };
  }, [activeCompanyId, queryKey]);

  useEffect(() => {
    if (!activeCompanyId) return;
    let active = true;
    const params = new URLSearchParams({ year: String(fiscalYear), fromMonth: String(fromMonth), toMonth: String(tm) });
    if (accountId) params.set("accountId", accountId);
    if (projectId) params.set("projectId", projectId);

    apiFetch<GeneralLedgerReportDto>(`/reports/general-ledger?${params.toString()}`, { companyId: activeCompanyId })
      .then((data) => {
        if (!active) return;
        const nextOpen = data.accounts.length <= 12 ? new Set(data.accounts.map((a) => a.accountId)) : new Set<string>();
        setLoaded({ key: queryKey, report: data, openIds: nextOpen });
        setErrorState(null);
      })
      .catch((err) => active && setErrorState({ key: queryKey, msg: err instanceof Error ? err.message : "Error" }));
    return () => { active = false; };
  }, [activeCompanyId, fiscalYear, fromMonth, tm, accountId, projectId, queryKey]);

  const allExpanded = Boolean(report && report.accounts.length > 0 && openIds.size === report.accounts.length);
  const setOpenIdsForCurrent = (next: Set<string>) =>
    setLoaded((prev) => (prev && prev.key === queryKey ? { ...prev, openIds: next } : prev));

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-lg font-semibold text-[#0f172a]">{t.reports.glTitle}</h1>
            <p className="text-xs text-[#475569] mt-0.5">{t.reports.glDesc}</p>
          </div>
          {activeCompanyId && (
            <div data-tour="gl-export">
              <ReportExportToolbar
                companyId={activeCompanyId}
                companyCode={activeCompany?.code}
                reportType="general-ledger"
                year={fiscalYear}
                fromMonth={fromMonth}
                toMonth={tm}
                accountId={accountId || undefined}
                projectId={projectId || undefined}
                language={language}
                controlsId="gl-report-region"
              />
            </div>
          )}
        </div>

        <div data-tour="gl-filters" className="no-print bg-white border border-[#e2e8f0] rounded-md p-3 flex flex-wrap items-center justify-between gap-3 text-xs">
          <div className="flex flex-wrap items-center gap-3">
            <label className="flex items-center gap-1.5">
              <span>{t.reports.fromMonth}:</span>
              <select value={fromMonth} onChange={(e) => patchFilters({ fromMonth: Number(e.target.value) })} className="h-8 px-2 border border-[#cbd5e1] rounded-md bg-white">
                {t.periods.months.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}
              </select>
            </label>
            <label className="flex items-center gap-1.5">
              <span>{t.reports.toMonth}:</span>
              <select value={toMonth} onChange={(e) => patchFilters({ toMonth: Number(e.target.value) })} className="h-8 px-2 border border-[#cbd5e1] rounded-md bg-white">
                {t.periods.months.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}
              </select>
            </label>
            <AccountCombobox
              accounts={accounts}
              value={accountId}
              onChange={(v) => patchFilters({ accountId: v })}
              language={language}
              ariaLabel={t.journals.lineAccount}
              allowEmpty
              emptyLabel={t.reports.allAccounts}
              placeholder={t.reports.allAccounts}
              className="w-64"
            />
            <SearchableSelect
              size="sm"
              allowEmpty
              emptyLabel={t.reports.allProjects}
              placeholder={t.reports.allProjects}
              options={projects.map((p) => ({
                value: p.id, code: p.code, label: language === "zh" && p.nameZh ? p.nameZh : p.nameId, searchText: `${p.nameId} ${p.nameZh ?? ""}`,
              }))}
              value={projectId}
              onChange={(v) => patchFilters({ projectId: v })}
              language={language}
              ariaLabel={t.journals.lineProject}
              className="w-44"
              dropdownMinWidth={220}
            />
          </div>

          {report && report.accounts.length > 0 && (
            <button
              type="button"
              onClick={() => setOpenIdsForCurrent(allExpanded ? new Set() : new Set(report.accounts.map((a) => a.accountId)))}
              className="inline-flex items-center gap-1.5 h-8 px-2.5 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] font-medium text-[#0f172a]"
            >
              {allExpanded ? (
                <><ChevronsDownUp className="w-3.5 h-3.5 text-[#1e3a8a]" aria-hidden="true" /><span>{t.ux.collapseAll}</span></>
              ) : (
                <><ChevronsUpDown className="w-3.5 h-3.5 text-[#1e3a8a]" aria-hidden="true" /><span>{t.ux.expandAll}</span></>
              )}
            </button>
          )}
        </div>

        {error && <AlertBanner tone="error">{error}</AlertBanner>}

        {!report && !error ? (
          <div id="gl-report-region" data-tour="gl-region" className="bg-white border border-[#e2e8f0] rounded-md p-6 text-center text-xs text-[#475569]">
            {t.common.loading}
          </div>
        ) : report && report.accounts.length === 0 ? (
          <div id="gl-report-region" data-tour="gl-region" className="bg-white border border-[#e2e8f0] rounded-md p-6 text-center text-xs text-[#475569]">
            {t.reports.noMutations}
          </div>
        ) : (
          <div id="gl-report-region" data-tour="gl-region" className="space-y-3">
            {(report?.accounts ?? []).map((acc) => {
              const isOpen = openIds.has(acc.accountId);
              return (
                <details
                  key={acc.accountId}
                  open={isOpen}
                  onToggle={(e) => {
                    const nextOpen = (e.currentTarget as HTMLDetailsElement).open;
                    const copy = new Set(openIds);
                    if (nextOpen) copy.add(acc.accountId); else copy.delete(acc.accountId);
                    setOpenIdsForCurrent(copy);
                  }}
                  className="fin-details text-xs"
                >
                  <summary className="bg-[#f8fafc] border-b border-[#e2e8f0] font-medium">
                    <span className="flex items-center gap-2">
                      <ChevronDown className={`w-4 h-4 text-[#475569] transition-transform ${isOpen ? "" : "-rotate-90"}`} aria-hidden="true" />
                      <span className="font-mono-num font-semibold text-[#1e3a8a]">{acc.accountCode}</span>
                      <span className="font-semibold text-[#0f172a]">{language === "zh" ? acc.nameZh : acc.nameId}</span>
                    </span>
                    <span className="flex flex-wrap items-center gap-4 text-[11px] font-mono-num">
                      <span>{t.reports.openingBal}: {formatIdr(acc.openingBalance)}</span>
                      <span>{t.polish.debitShort}: {formatIdr(acc.totalDebit)}</span>
                      <span>{t.polish.creditShort}: {formatIdr(acc.totalCredit)}</span>
                      <span className={acc.endingBalance < 0 ? "text-[#b91c1c] font-semibold" : "text-[#0f766e] font-semibold"}>
                        {t.reports.endingBal}: {formatIdr(acc.endingBalance)}
                      </span>
                    </span>
                  </summary>

                  <div className="overflow-x-auto">
                    <table className="fin-table">
                      <thead>
                        <tr>
                          <th scope="col">{t.journals.date}</th>
                          <th scope="col">{t.journals.journalNo}</th>
                          <th scope="col">{t.journals.refNo}</th>
                          <th scope="col">{t.journals.lineProject}</th>
                          <th scope="col">{t.journals.description}</th>
                          <th scope="col" className="text-right">{t.journals.debit}</th>
                          <th scope="col" className="text-right">{t.journals.credit}</th>
                          <th scope="col" className="text-right">{t.reports.runningBal}</th>
                        </tr>
                      </thead>
                      <tbody>
                        {acc.mutations.map((m, i) => (
                          <tr key={`${m.journalEntryId}-${i}`}>
                            <td className="font-mono-num">{m.entryDate}</td>
                            <td>
                              <button type="button" onClick={() => void openJournal(m.journalEntryId)} className="font-mono-num font-semibold text-[#1e3a8a] hover:underline">
                                {m.journalNumber}
                              </button>
                            </td>
                            <td>{m.referenceNo}</td>
                            <td className="font-mono-num text-[#475569]">{m.projectCode ?? "-"}</td>
                            <td>{m.description}</td>
                            <td className="text-right font-mono-num">{m.debit > 0 ? formatIdr(m.debit) : "-"}</td>
                            <td className="text-right font-mono-num">{m.credit > 0 ? formatIdr(m.credit) : "-"}</td>
                            <td className={`text-right font-mono-num font-medium ${m.runningBalance < 0 ? "text-[#b91c1c]" : ""}`}>{formatIdr(m.runningBalance)}</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                </details>
              );
            })}
          </div>
        )}

        {activeCompanyId && (
          <JournalDetailDialog
            key={inspecting?.id ?? "none"}
            journal={inspecting}
            companyId={activeCompanyId}
            language={language}
            isInternal={Boolean(isInternal)}
            onClose={closeJournal}
            onUpdated={() => setReloadTick((v) => v + 1)}
          />
        )}
      </div>
    </WorkspaceShell>
  );
}
