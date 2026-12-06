"use client";

import React, { useCallback, useEffect, useMemo, useState } from "react";
import { Plus } from "lucide-react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { JournalFormModal } from "@/components/journals/JournalFormModal";
import { JournalDetailDialog } from "@/components/journals/JournalDetailDialog";
import { JournalListTable } from "@/components/journals/JournalListTable";
import { ReportExportToolbar } from "@/components/reports/ReportExportToolbar";
import { CompanySetupBanner } from "@/components/shell/CompanySetupBanner";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { useUrlSearch } from "@/hooks/useUrlQueryParams";
import { apiFetch } from "@/lib/api";
import { formatIdr, isImeComposingKey } from "@/lib/format";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { AccountDto, CompanyProjectDto, JournalEntryDto, JournalListSummaryDto } from "@/types/accounting";

const VALID_STATUSES = new Set(["Posted", "PendingReview", "Draft", "Rejected"]);
const VALID_SOURCES = new Set(["GeneralJournal", "OpeningBalance", "CashBankWorksheet", "BulkImport", "DepreciationAuto", "InventoryClosing", "YearEndRollover"]);

export default function JournalsPage() {
  const { user, activeCompany, activeCompanyId, fiscalYear, language, refreshCompanies } = useWorkspace();
  const t = getDictionary(language);
  const isInternal = user?.originType === "InternalFirm";
  const canMutate = activeCompany?.effectiveRole !== "ClientViewer";
  const urlSearch = useUrlSearch();
  const urlParams = useMemo(() => new URLSearchParams(urlSearch), [urlSearch]);

  const filterScope = `${activeCompanyId ?? ""}|${urlSearch}`;
  const [ov, setOv] = useState<{
    scope: string;
    month?: string;
    status?: string;
    source?: string;
    search?: string;
    appliedSearch?: string;
    page?: number;
    pageSize?: number;
    formOpen?: boolean;
    editing?: JournalEntryDto | null;
    inspecting?: JournalEntryDto | null;
  }>({ scope: "" });
  const cur = ov.scope === filterScope ? ov : null;
  const patch = useCallback(
    (p: Omit<typeof ov, "scope">) => setOv((prev) => ({ ...(prev.scope === filterScope ? prev : { scope: filterScope }), ...p })),
    [filterScope]
  );

  const rawStatus = urlParams.get("status");
  const rawMonth = urlParams.get("month");
  const rawSource = urlParams.get("sourceType");
  const rawSearch = urlParams.get("search") ?? "";
  const monthFilter = cur?.month ?? (rawMonth && Number(rawMonth) >= 1 && Number(rawMonth) <= 12 ? String(Number(rawMonth)) : "ALL");
  const statusFilter = cur?.status ?? (rawStatus && VALID_STATUSES.has(rawStatus) ? rawStatus : "ALL");
  const sourceFilter = cur?.source ?? (rawSource && VALID_SOURCES.has(rawSource) ? rawSource : "ALL");
  const searchTerm = cur?.search ?? rawSearch;
  const appliedSearch = cur?.appliedSearch ?? rawSearch;
  const page = cur?.page ?? 1;
  const pageSize = cur?.pageSize ?? 100;
  const formOpen = cur?.formOpen ?? (canMutate && urlParams.get("action") === "new");
  const editing = cur?.editing ?? null;
  const inspecting = cur?.inspecting ?? null;

  const [meta, setMeta] = useState<{ co: string; accounts: AccountDto[]; projects: CompanyProjectDto[] }>({ co: "", accounts: [], projects: [] });
  const [loaded, setLoaded] = useState<{ key: string; summary: JournalListSummaryDto } | null>(null);
  const [errorState, setErrorState] = useState<{ key: string; msg: string } | null>(null);
  const [reloadTick, setReloadTick] = useState(0);

  const accounts = meta.co === (activeCompanyId ?? "") ? meta.accounts : [];
  const projects = meta.co === (activeCompanyId ?? "") ? meta.projects : [];

  const queryString = useMemo(() => {
    const params = new URLSearchParams({ year: String(fiscalYear), page: String(page), pageSize: String(pageSize) });
    if (monthFilter !== "ALL") params.set("month", monthFilter);
    if (statusFilter !== "ALL") params.set("status", statusFilter);
    if (sourceFilter !== "ALL") params.set("sourceType", sourceFilter);
    if (appliedSearch.trim()) params.set("search", appliedSearch.trim());
    return params.toString();
  }, [fiscalYear, page, pageSize, monthFilter, statusFilter, sourceFilter, appliedSearch]);

  const queryKey = activeCompanyId ? `${activeCompanyId}|${queryString}|${reloadTick}` : "";
  const summary = loaded?.key === queryKey ? loaded.summary : null;
  const error = errorState?.key === queryKey ? errorState.msg : "";

  const loadJournals = useCallback(async () => {
    setReloadTick((v) => v + 1);
    await refreshCompanies();
  }, [refreshCompanies]);

  useEffect(() => {
    if (searchTerm === appliedSearch) return;
    const timer = window.setTimeout(() => patch({ appliedSearch: searchTerm, page: 1 }), 300);
    return () => window.clearTimeout(timer);
  }, [searchTerm, appliedSearch, patch]);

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
    apiFetch<JournalListSummaryDto>(`/journals?${queryString}`, { companyId: activeCompanyId })
      .then((data) => active && (setLoaded({ key: queryKey, summary: data }), setErrorState(null)))
      .catch((err) => active && setErrorState({ key: queryKey, msg: err instanceof Error ? err.message : "Error" }));
    return () => { active = false; };
  }, [activeCompanyId, queryString, queryKey]);

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-lg font-semibold text-[#0f172a]">{t.journals.title}</h1>
            <p className="text-xs text-[#475569] mt-0.5">{t.journals.desc}</p>
          </div>
          <div data-tour="jv-actions" className="flex flex-wrap items-center gap-2">
            {activeCompanyId && (
              <ReportExportToolbar
                companyId={activeCompanyId}
                companyCode={activeCompany?.code}
                reportType="journals"
                year={fiscalYear}
                month={monthFilter !== "ALL" ? Number(monthFilter) : undefined}
                status={statusFilter !== "ALL" ? statusFilter : undefined}
                sourceType={sourceFilter !== "ALL" ? sourceFilter : undefined}
                search={appliedSearch.trim() || undefined}
                showNotesToggle={Boolean(isInternal)}
                language={language}
              />
            )}
            {canMutate && activeCompanyId && (
              <button
                type="button"
                onClick={() => patch({ editing: null, formOpen: true })}
                className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white text-xs font-semibold"
              >
                <Plus className="w-4 h-4" aria-hidden="true" />
                <span>{t.journals.newJournal}</span>
              </button>
            )}
          </div>
        </div>

        {summary && (
          <div data-tour="jv-kpi-cards" className="grid grid-cols-1 sm:grid-cols-3 gap-3 text-xs">
            <div className="bg-white border border-[#e2e8f0] rounded-md p-3">
              <div className="text-[#475569]">{t.journals.postedDebit}</div>
              <div className="text-base font-mono-num font-semibold text-[#0f172a] mt-0.5">{formatIdr(summary.totalPostedDebit)}</div>
            </div>
            <div className="bg-white border border-[#e2e8f0] rounded-md p-3">
              <div className="text-[#475569]">{t.journals.postedCredit}</div>
              <div className="text-base font-mono-num font-semibold text-[#0f172a] mt-0.5">{formatIdr(summary.totalPostedCredit)}</div>
            </div>
            <button
              type="button"
              title={t.auditUx.clickToFilterPending}
              onClick={() => patch({ status: statusFilter === "PendingReview" ? "ALL" : "PendingReview", page: 1 })}
              className={`text-left border rounded-md p-3 transition-colors ${
                statusFilter === "PendingReview"
                  ? "bg-[#eff6ff] border-[#1e3a8a]"
                  : "bg-white border-[#e2e8f0] hover:border-[#94a3b8]"
              }`}
            >
              <div className="text-[#475569]">{t.journals.pendingQueue}</div>
              <div className="text-base font-mono-num font-semibold text-[#1e3a8a] mt-0.5">{summary.pendingReviewCount}</div>
            </button>
          </div>
        )}

        <search data-tour="jv-filters" className="bg-white border border-[#e2e8f0] rounded-md p-3 flex flex-wrap items-center gap-3 text-xs">
          <div className="flex-1 min-w-[200px]">
            <label htmlFor="jv-search" className="sr-only">{t.journals.searchPlaceholder}</label>
            <input
              id="jv-search"
              type="search"
              value={searchTerm}
              onChange={(e) => {
                const v = e.target.value;
                patch(v ? { search: v } : { search: "", appliedSearch: "", page: 1 });
              }}
              onKeyDown={(e) => {
                if (e.key === "Enter") {
                  e.preventDefault();
                  if (!isImeComposingKey(e)) patch({ appliedSearch: searchTerm, page: 1 });
                }
              }}
              placeholder={t.journals.searchPlaceholder}
              className="w-full h-9 px-3 border border-[#cbd5e1] rounded-md"
            />
          </div>
          <select aria-label={t.periods.month} value={monthFilter} onChange={(e) => patch({ month: e.target.value, page: 1 })} className="h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
            <option value="ALL">{t.journals.allMonths}</option>
            {t.periods.months.map((mName, idx) => <option key={mName} value={String(idx + 1)}>{mName}</option>)}
          </select>
          <select aria-label={t.journals.status} value={statusFilter} onChange={(e) => patch({ status: e.target.value, page: 1 })} className="h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
            <option value="ALL">{t.journals.allStatuses}</option>
            <option value="Posted">{t.journals.statuses.Posted}</option>
            <option value="PendingReview">{t.journals.statuses.PendingReview}</option>
            <option value="Draft">{t.journals.statuses.Draft}</option>
            <option value="Rejected">{t.journals.statuses.Rejected}</option>
          </select>
          <select aria-label={t.journals.source} value={sourceFilter} onChange={(e) => patch({ source: e.target.value, page: 1 })} className="h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
            <option value="ALL">{t.journals.allSources}</option>
            <option value="GeneralJournal">{t.journals.sources.GeneralJournal}</option>
            <option value="OpeningBalance">{t.journals.sources.OpeningBalance}</option>
            <option value="CashBankWorksheet">{t.journals.sources.CashBankWorksheet}</option>
            <option value="BulkImport">{t.journals.sources.BulkImport}</option>
            <option value="DepreciationAuto">{t.journals.sources.DepreciationAuto}</option>
            <option value="InventoryClosing">{t.journals.sources.InventoryClosing}</option>
            <option value="YearEndRollover">{t.journals.sources.YearEndRollover}</option>
          </select>
        </search>

        {error && <AlertBanner tone="error">{error}</AlertBanner>}
        {activeCompany && activeCompany.accountsCount === 0 && <CompanySetupBanner company={activeCompany} language={language} />}

        <div data-tour="jv-table">
          <JournalListTable
            items={summary?.items ?? []}
            hasLoaded={Boolean(summary)}
            totalFiltered={summary?.filteredCount ?? summary?.totalCount ?? 0}
            page={page}
            pageSize={pageSize}
            language={language}
            canMutate={canMutate}
            isInternal={Boolean(isInternal)}
            onInspect={(j) => patch({ inspecting: j })}
            onEdit={(j) => patch({ editing: j, formOpen: true })}
            onPageChange={(p) => patch({ page: p })}
            onPageSizeChange={(sz) => patch({ pageSize: sz, page: 1 })}
          />
        </div>

        {activeCompanyId && canMutate && (
          <JournalFormModal
            key={`${formOpen}-${editing?.id ?? "new"}-${fiscalYear}`}
            open={formOpen}
            editing={editing}
            companyId={activeCompanyId}
            fiscalYear={fiscalYear}
            language={language}
            isInternal={Boolean(isInternal)}
            accounts={accounts}
            projects={projects}
            onClose={() => patch({ formOpen: false })}
            onSaved={loadJournals}
          />
        )}

        {activeCompanyId && (
          <JournalDetailDialog
            key={inspecting?.id ?? "none"}
            journal={inspecting}
            companyId={activeCompanyId}
            language={language}
            isInternal={Boolean(isInternal)}
            currentUserId={user?.id}
            onClose={() => patch({ inspecting: null })}
            onUpdated={loadJournals}
          />
        )}
      </div>
    </WorkspaceShell>
  );
}
