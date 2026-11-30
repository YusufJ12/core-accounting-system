"use client";

import React, { useCallback, useEffect, useMemo, useState } from "react";
import { ChevronLeft, ChevronRight, Code2, RotateCcw } from "lucide-react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { ReportExportToolbar } from "@/components/reports/ReportExportToolbar";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { ModalShell } from "@/components/ui/ModalShell";
import { apiFetch } from "@/lib/api";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { AuditLogDto, AuditLogPageDto } from "@/types/accounting";

function formatDetailJson(raw: string | null): string {
  if (!raw) return "";
  try {
    return JSON.stringify(JSON.parse(raw), null, 2);
  } catch {
    return raw;
  }
}

export default function AuditLogsPage() {
  const { user, activeCompany, activeCompanyId, fiscalYear, language } = useWorkspace();
  const t = getDictionary(language);
  const isExternalClient = user?.originType === "ExternalClient";
  const coKey = activeCompanyId ?? "";
  const tzOffsetMinutes = useMemo(() => (typeof window !== "undefined" ? -new Date().getTimezoneOffset() : 0), []);

  const [filterState, setFilterState] = useState<{
    co: string;
    search: string;
    appliedSearch: string;
    fromDate: string;
    toDate: string;
    action: string;
    page: number;
    pageSize: number;
  }>({ co: "", search: "", appliedSearch: "", fromDate: "", toDate: "", action: "", page: 1, pageSize: 50 });

  const cur = filterState.co === coKey ? filterState : null;
  const search = cur?.search ?? "";
  const appliedSearch = cur?.appliedSearch ?? "";
  const fromDate = cur?.fromDate ?? "";
  const toDate = cur?.toDate ?? "";
  const action = cur?.action ?? "";
  const page = cur?.page ?? 1;
  const pageSize = cur?.pageSize ?? 50;

  const patchFilter = useCallback(
    (p: Partial<Omit<typeof filterState, "co">>) =>
      setFilterState((prev) => ({
        ...(prev.co === coKey
          ? prev
          : { co: coKey, search: "", appliedSearch: "", fromDate: "", toDate: "", action: "", page: 1, pageSize: 50 }),
        ...p,
      })),
    [coKey]
  );

  const [loaded, setLoaded] = useState<{ key: string; data: AuditLogPageDto } | null>(null);
  const [errorState, setErrorState] = useState<{ key: string; msg: string } | null>(null);
  const [inspecting, setInspecting] = useState<AuditLogDto | null>(null);

  useEffect(() => {
    if (search === appliedSearch) return;
    const timer = window.setTimeout(() => patchFilter({ appliedSearch: search, page: 1 }), 300);
    return () => window.clearTimeout(timer);
  }, [search, appliedSearch, patchFilter]);

  const queryString = useMemo(() => {
    const params = new URLSearchParams({
      page: String(page),
      pageSize: String(pageSize),
      tzOffsetMinutes: String(tzOffsetMinutes),
    });
    if (fromDate) params.set("fromDate", fromDate);
    if (toDate) params.set("toDate", toDate);
    if (action) params.set("action", action);
    if (appliedSearch.trim()) params.set("search", appliedSearch.trim());
    return params.toString();
  }, [page, pageSize, tzOffsetMinutes, fromDate, toDate, action, appliedSearch]);

  const queryKey = activeCompanyId ? `${activeCompanyId}|${queryString}` : "";
  const pageData = loaded?.key === queryKey ? loaded.data : null;
  const error = errorState?.key === queryKey ? errorState.msg : "";
  const loading = Boolean(queryKey && !isExternalClient && !pageData && !error);
  const logs = pageData?.items ?? [];
  const totalCount = pageData?.totalCount ?? 0;
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));
  const availableActions = pageData?.availableActions ?? [];
  const dateLocale = language === "zh" ? "zh-CN" : "id-ID";

  useEffect(() => {
    if (!activeCompanyId || isExternalClient) return;
    let active = true;
    apiFetch<AuditLogPageDto>(`/audit-logs/paged?${queryString}`, { companyId: activeCompanyId })
      .then((data) => active && (setLoaded({ key: queryKey, data }), setErrorState(null)))
      .catch((err) => active && setErrorState({ key: queryKey, msg: err instanceof Error ? err.message : "Error" }));
    return () => { active = false; };
  }, [activeCompanyId, isExternalClient, queryString, queryKey]);

  const hasFilters = Boolean(search || fromDate || toDate || action);

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-lg font-semibold text-[#0f172a]">{t.audit.title}</h1>
            <p className="text-xs text-[#475569] mt-0.5">{t.audit.desc}</p>
          </div>
          {!isExternalClient && activeCompanyId && (
            <div data-tour="aud-export">
              <ReportExportToolbar
                companyId={activeCompanyId}
                companyCode={activeCompany?.code}
                reportType="audit-logs"
                year={fiscalYear}
                fromDate={fromDate || undefined}
                toDate={toDate || undefined}
                action={action || undefined}
                search={appliedSearch.trim() || undefined}
                tzOffsetMinutes={tzOffsetMinutes}
                language={language}
              />
            </div>
          )}
        </div>

        {isExternalClient ? (
          <AlertBanner tone="error">{t.common.forbidden}</AlertBanner>
        ) : (
          <>
            <search data-tour="aud-filters" className="bg-white border border-[#e2e8f0] rounded-md p-3 flex flex-wrap items-end gap-2.5 text-xs">
              <div className="flex-1 min-w-[200px]">
                <label htmlFor="audit-search" className="sr-only">{t.crud.auditSearchPlaceholder}</label>
                <input
                  id="audit-search"
                  type="search"
                  value={search}
                  onChange={(e) => {
                    const v = e.target.value;
                    patchFilter(v ? { search: v } : { search: "", appliedSearch: "", page: 1 });
                  }}
                  placeholder={t.crud.auditSearchPlaceholder}
                  className="w-full h-9 px-3 border border-[#cbd5e1] rounded-md"
                />
              </div>
              <div>
                <label htmlFor="audit-from" className="block text-[11px] text-[#475569] mb-0.5">{t.crud.auditFromDate}</label>
                <input id="audit-from" type="date" value={fromDate} onChange={(e) => patchFilter({ fromDate: e.target.value, page: 1 })} className="h-9 px-2 border border-[#cbd5e1] rounded-md font-mono-num" />
              </div>
              <div>
                <label htmlFor="audit-to" className="block text-[11px] text-[#475569] mb-0.5">{t.crud.auditToDate}</label>
                <input id="audit-to" type="date" value={toDate} onChange={(e) => patchFilter({ toDate: e.target.value, page: 1 })} className="h-9 px-2 border border-[#cbd5e1] rounded-md font-mono-num" />
              </div>
              <div>
                <label htmlFor="audit-action" className="block text-[11px] text-[#475569] mb-0.5">{t.audit.action}</label>
                <select id="audit-action" value={action} onChange={(e) => patchFilter({ action: e.target.value, page: 1 })} className="h-9 px-2 border border-[#cbd5e1] rounded-md bg-white max-w-[200px]">
                  <option value="">{t.crud.auditAllActions}</option>
                  {availableActions.map((act) => <option key={act} value={act}>{act}</option>)}
                </select>
              </div>
              {hasFilters && (
                <button type="button" onClick={() => patchFilter({ search: "", appliedSearch: "", fromDate: "", toDate: "", action: "", page: 1 })} className="inline-flex items-center gap-1 h-9 px-2.5 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-[#334155]">
                  <RotateCcw className="w-3.5 h-3.5" aria-hidden="true" />
                  <span>{t.crud.resetFilterBtn}</span>
                </button>
              )}
            </search>

            {error && <AlertBanner tone="error">{error}</AlertBanner>}

            <div data-tour="aud-table" tabIndex={0} role="region" aria-labelledby="audit-table-title" className="table-wrapper">
              <table className="fin-table fin-table-responsive">
                <caption id="audit-table-title" className="sr-only">{t.audit.title}</caption>
                <thead>
                  <tr>
                    <th scope="col">{t.audit.time}</th>
                    <th scope="col">{t.audit.actor}</th>
                    <th scope="col">{t.audit.action}</th>
                    <th scope="col">{t.crud.auditEntity}</th>
                    <th scope="col">{t.audit.summary}</th>
                    <th scope="col" className="w-20">{t.crud.auditDetailBtn}</th>
                  </tr>
                </thead>
                <tbody>
                  {loading ? (
                    <tr><td colSpan={6} className="text-center py-6 text-[#475569]">{t.common.loading}</td></tr>
                  ) : logs.length === 0 ? (
                    <tr><td colSpan={6} className="text-center py-6 text-[#475569]">{t.audit.empty}</td></tr>
                  ) : (
                    logs.map((row) => (
                      <tr key={row.id}>
                        <td data-label={t.audit.time} className="font-mono-num text-[#475569] whitespace-nowrap">{new Date(row.createdAt).toLocaleString(dateLocale)}</td>
                        <td data-label={t.audit.actor}>
                          <div className="font-medium text-[#0f172a]">{row.actorName}</div>
                          <div className="text-[11px] text-[#475569]">{t.roles[row.actorOrigin]}</div>
                        </td>
                        <td data-label={t.audit.action} className="font-mono-num text-[#1e3a8a] font-medium">{row.action}</td>
                        <td data-label={t.crud.auditEntity} className="text-[#334155]">{row.entityName}</td>
                        <td data-label={t.audit.summary}>{row.summary}</td>
                        <td data-label={t.crud.auditDetailBtn}>
                          {row.detailJson ? (
                            <button type="button" onClick={() => setInspecting(row)} className="inline-flex items-center gap-1 px-2 py-1 rounded text-[11px] font-medium border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-[#1e3a8a]">
                              <Code2 className="w-3 h-3" aria-hidden="true" />
                              <span>{t.crud.auditDetailBtn}</span>
                            </button>
                          ) : <span className="text-[#94a3b8]">-</span>}
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>

            {pageData && (
              <div className="flex flex-wrap items-center justify-between gap-2 text-xs text-[#475569] bg-white border border-[#e2e8f0] rounded-md px-3 py-2">
                <span>{t.crud.auditTotalRecords}: <strong className="font-mono-num text-[#0f172a]">{totalCount}</strong></span>
                <div className="flex items-center gap-2">
                  <select aria-label="Page size" value={pageSize} onChange={(e) => patchFilter({ pageSize: Number(e.target.value), page: 1 })} className="h-8 px-2 border border-[#cbd5e1] rounded bg-white font-mono-num">
                    <option value={25}>25</option>
                    <option value={50}>50</option>
                    <option value={100}>100</option>
                  </select>
                  <button type="button" disabled={page <= 1} onClick={() => patchFilter({ page: page - 1 })} className="h-8 px-2 rounded border border-[#cbd5e1] bg-white disabled:opacity-40"><ChevronLeft className="w-4 h-4" aria-hidden="true" /></button>
                  <span className="font-mono-num">{page} / {totalPages}</span>
                  <button type="button" disabled={page >= totalPages} onClick={() => patchFilter({ page: page + 1 })} className="h-8 px-2 rounded border border-[#cbd5e1] bg-white disabled:opacity-40"><ChevronRight className="w-4 h-4" aria-hidden="true" /></button>
                </div>
              </div>
            )}

            <ModalShell open={inspecting !== null} onClose={() => setInspecting(null)} size="lg" closeLabel={t.companies.cancel} title={`${t.crud.auditDetailTitle} (${inspecting?.action ?? ""})`}>
              {inspecting && (
                <div className="space-y-2 text-xs">
                  <div className="text-[#334155]"><strong>{inspecting.entityName}</strong> ({inspecting.entityId ?? "-"}): {inspecting.summary}</div>
                  {inspecting.detailJson ? (
                    <pre className="p-3 rounded-md bg-[#0f172a] text-[#e2e8f0] font-mono-num text-[11px] overflow-x-auto max-h-96">{formatDetailJson(inspecting.detailJson)}</pre>
                  ) : (
                    <div className="text-[#475569]">{t.crud.auditNoDetail}</div>
                  )}
                </div>
              )}
            </ModalShell>
          </>
        )}
      </div>
    </WorkspaceShell>
  );
}
