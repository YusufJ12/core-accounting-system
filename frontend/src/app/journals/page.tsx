"use client";

import React, { useCallback, useEffect, useState } from "react";
import { Plus } from "lucide-react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { JournalFormModal } from "@/components/journals/JournalFormModal";
import { JournalDetailDialog } from "@/components/journals/JournalDetailDialog";
import { JournalListTable } from "@/components/journals/JournalListTable";
import { ReportExportToolbar } from "@/components/reports/ReportExportToolbar";
import { CompanySetupBanner } from "@/components/shell/CompanySetupBanner";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { apiFetch } from "@/lib/api";
import { formatIdr, isImeComposingKey } from "@/lib/format";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { AccountDto, CompanyProjectDto, JournalEntryDto, JournalListSummaryDto } from "@/types/accounting";

export default function JournalsPage() {
  const { user, activeCompany, activeCompanyId, fiscalYear, language, refreshCompanies } = useWorkspace();
  const t = getDictionary(language);
  const isInternal = user?.originType === "InternalFirm";
  const canMutate = activeCompany?.effectiveRole !== "ClientViewer";

  const [summary, setSummary] = useState<JournalListSummaryDto | null>(null);
  const [accounts, setAccounts] = useState<AccountDto[]>([]);
  const [projects, setProjects] = useState<CompanyProjectDto[]>([]);
  const [monthFilter, setMonthFilter] = useState<string>("ALL");
  const [statusFilter, setStatusFilter] = useState<string>("ALL");
  const [searchTerm, setSearchTerm] = useState("");
  const [appliedSearch, setAppliedSearch] = useState("");
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(100);
  const [error, setError] = useState("");

  const [formOpen, setFormOpen] = useState(false);
  const [editing, setEditing] = useState<JournalEntryDto | null>(null);
  const [inspecting, setInspecting] = useState<JournalEntryDto | null>(null);

  const buildQueryParams = useCallback(() => {
    const params = new URLSearchParams({
      year: String(fiscalYear),
      page: String(page),
      pageSize: String(pageSize),
    });
    if (monthFilter !== "ALL") params.set("month", monthFilter);
    if (statusFilter !== "ALL") params.set("status", statusFilter);
    if (appliedSearch.trim()) params.set("search", appliedSearch.trim());
    return params;
  }, [fiscalYear, page, pageSize, monthFilter, statusFilter, appliedSearch]);

  const loadJournals = useCallback(async () => {
    if (!activeCompanyId) return;
    try {
      const data = await apiFetch<JournalListSummaryDto>(`/journals?${buildQueryParams().toString()}`, {
        companyId: activeCompanyId,
      });
      setSummary(data);
      setError("");
      await refreshCompanies();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    }
  }, [activeCompanyId, buildQueryParams, refreshCompanies]);

  useEffect(() => {
    if (searchTerm === appliedSearch) return;
    const timer = window.setTimeout(() => {
      setAppliedSearch(searchTerm);
      setPage(1);
    }, 300);
    return () => window.clearTimeout(timer);
  }, [searchTerm, appliedSearch]);

  useEffect(() => {
    if (!activeCompanyId) return;
    let active = true;
    Promise.all([
      apiFetch<AccountDto[]>("/accounts", { companyId: activeCompanyId }),
      apiFetch<CompanyProjectDto[]>("/projects", { companyId: activeCompanyId }),
    ])
      .then(([accs, projs]) => {
        if (!active) return;
        setAccounts(accs);
        setProjects(projs);
      })
      .catch((err) => {
        if (active) setError(err instanceof Error ? err.message : "Error");
      });
    return () => {
      active = false;
    };
  }, [activeCompanyId]);

  useEffect(() => {
    if (!activeCompanyId) return;
    let active = true;
    apiFetch<JournalListSummaryDto>(`/journals?${buildQueryParams().toString()}`, { companyId: activeCompanyId })
      .then((data) => {
        if (active) {
          setSummary(data);
          setError("");
        }
      })
      .catch((err) => active && setError(err instanceof Error ? err.message : "Error"));
    return () => {
      active = false;
    };
  }, [activeCompanyId, buildQueryParams]);

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-lg font-semibold text-[#0f172a]">{t.journals.title}</h1>
            <p className="text-xs text-[#475569] mt-0.5">{t.journals.desc}</p>
          </div>
          <div className="flex flex-wrap items-center gap-2">
            {activeCompanyId && (
              <ReportExportToolbar
                companyId={activeCompanyId}
                companyCode={activeCompany?.code}
                reportType="journals"
                year={fiscalYear}
                month={monthFilter !== "ALL" ? Number(monthFilter) : undefined}
                status={statusFilter !== "ALL" ? statusFilter : undefined}
                search={appliedSearch.trim() || undefined}
                language={language}
              />
            )}
            {canMutate && activeCompanyId && (
              <button
                type="button"
                onClick={() => {
                  setEditing(null);
                  setFormOpen(true);
                }}
                className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white text-xs font-semibold"
              >
                <Plus className="w-4 h-4" aria-hidden="true" />
                <span>{t.journals.newJournal}</span>
              </button>
            )}
          </div>
        </div>

        {summary && (
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3 text-xs">
            <div className="bg-white border border-[#e2e8f0] rounded-md p-3">
              <div className="text-[#475569]">{t.journals.postedDebit}</div>
              <div className="text-base font-mono-num font-semibold text-[#0f172a] mt-0.5">{formatIdr(summary.totalPostedDebit)}</div>
            </div>
            <div className="bg-white border border-[#e2e8f0] rounded-md p-3">
              <div className="text-[#475569]">{t.journals.postedCredit}</div>
              <div className="text-base font-mono-num font-semibold text-[#0f172a] mt-0.5">{formatIdr(summary.totalPostedCredit)}</div>
            </div>
            <div className="bg-white border border-[#e2e8f0] rounded-md p-3">
              <div className="text-[#475569]">{t.journals.pendingQueue}</div>
              <div className="text-base font-mono-num font-semibold text-[#1e3a8a] mt-0.5">{summary.pendingReviewCount}</div>
            </div>
          </div>
        )}

        <search className="bg-white border border-[#e2e8f0] rounded-md p-3 flex flex-wrap items-center gap-3 text-xs">
          <div className="flex-1 min-w-[200px]">
            <label htmlFor="jv-search" className="sr-only">{t.journals.searchPlaceholder}</label>
            <input
              id="jv-search"
              type="search"
              value={searchTerm}
              onChange={(e) => {
                setSearchTerm(e.target.value);
                if (!e.target.value) {
                  setAppliedSearch("");
                  setPage(1);
                }
              }}
              onKeyDown={(e) => {
                if (e.key === "Enter") {
                  e.preventDefault();
                  if (!isImeComposingKey(e)) {
                    setAppliedSearch(searchTerm);
                    setPage(1);
                  }
                }
              }}
              placeholder={t.journals.searchPlaceholder}
              className="w-full h-9 px-3 border border-[#cbd5e1] rounded-md"
            />
          </div>
          <select aria-label={t.periods.month} value={monthFilter} onChange={(e) => { setMonthFilter(e.target.value); setPage(1); }} className="h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
            <option value="ALL">{t.journals.allMonths}</option>
            {t.periods.months.map((mName, idx) => (
              <option key={mName} value={String(idx + 1)}>{mName}</option>
            ))}
          </select>
          <select aria-label={t.journals.status} value={statusFilter} onChange={(e) => { setStatusFilter(e.target.value); setPage(1); }} className="h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
            <option value="ALL">{t.journals.allStatuses}</option>
            <option value="Posted">{t.journals.statuses.Posted}</option>
            <option value="PendingReview">{t.journals.statuses.PendingReview}</option>
            <option value="Draft">{t.journals.statuses.Draft}</option>
            <option value="Rejected">{t.journals.statuses.Rejected}</option>
          </select>
        </search>

        {error && <AlertBanner tone="error">{error}</AlertBanner>}

        {activeCompany && activeCompany.accountsCount === 0 && (
          <CompanySetupBanner company={activeCompany} language={language} />
        )}

        <JournalListTable
          items={summary?.items ?? []}
          hasLoaded={Boolean(summary)}
          totalFiltered={summary?.filteredCount ?? summary?.totalCount ?? 0}
          page={page}
          pageSize={pageSize}
          language={language}
          canMutate={canMutate}
          isInternal={Boolean(isInternal)}
          onInspect={setInspecting}
          onEdit={(j) => {
            setEditing(j);
            setFormOpen(true);
          }}
          onPageChange={setPage}
          onPageSizeChange={(sz) => {
            setPageSize(sz);
            setPage(1);
          }}
        />

        {activeCompanyId && canMutate && (
          <JournalFormModal
            key={`${formOpen}-${editing?.id ?? "new"}-${fiscalYear}`}
            open={formOpen}
            editing={editing}
            companyId={activeCompanyId}
            fiscalYear={fiscalYear}
            language={language}
            accounts={accounts}
            projects={projects}
            onClose={() => setFormOpen(false)}
            onSaved={loadJournals}
          />
        )}

        {activeCompanyId && (
          <JournalDetailDialog
            journal={inspecting}
            companyId={activeCompanyId}
            language={language}
            isInternal={Boolean(isInternal)}
            onClose={() => setInspecting(null)}
            onUpdated={loadJournals}
          />
        )}
      </div>
    </WorkspaceShell>
  );
}
