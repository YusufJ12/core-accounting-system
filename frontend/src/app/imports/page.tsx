"use client";

import React, { useCallback, useEffect, useMemo, useRef, useState } from "react";
import Link from "next/link";
import { ArrowRight, Download, Trash2, UploadCloud } from "lucide-react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { ConfirmDialog } from "@/components/ui/ConfirmDialog";
import { ForbiddenView } from "@/components/ui/ForbiddenView";
import { useToast } from "@/context/ToastContext";
import { apiDownloadFile, apiFetch } from "@/lib/api";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { ImportJobDto } from "@/types/accounting";

export default function ImportsPage() {
  const { user, activeCompany, activeCompanyId, fiscalYear, language, refreshCompanies } = useWorkspace();
  const { showToast } = useToast();
  const t = getDictionary(language);
  const fileRef = useRef<HTMLInputElement>(null);
  const isBlocked = user?.originType === "ExternalClient" || activeCompany?.effectiveRole === "ClientViewer";
  const coKey = activeCompanyId ?? "";

  const [loaded, setLoaded] = useState<{ co: string; jobs: ImportJobDto[] }>({ co: "", jobs: [] });
  const [uploading, setUploading] = useState(false);
  const [expandedErrIds, setExpandedErrIds] = useState<Record<string, boolean>>({});
  const [pendingDelete, setPendingDelete] = useState<ImportJobDto | null>(null);
  const [deleting, setDeleting] = useState(false);
  const [errorState, setErrorState] = useState<{ co: string; msg: string } | null>(null);
  const [announceState, setAnnounceState] = useState<{ co: string; msg: string } | null>(null);
  const prevActiveCountRef = useRef<{ co: string; count: number }>({ co: "", count: 0 });

  const jobs = useMemo(() => (loaded.co === coKey ? loaded.jobs : []), [loaded, coKey]);
  const error = errorState?.co === coKey ? errorState.msg : "";
  const statusAnnouncement = announceState?.co === coKey ? announceState.msg : "";

  const loadJobs = useCallback(async () => {
    if (!activeCompanyId) return;
    try {
      const data = await apiFetch<ImportJobDto[]>("/imports", { companyId: activeCompanyId });
      setLoaded({ co: activeCompanyId, jobs: data });
      const activeCount = data.filter((j) => j.status === "Queued" || j.status === "Processing").length;
      if (prevActiveCountRef.current.co === activeCompanyId && prevActiveCountRef.current.count > 0 && activeCount === 0) {
        setAnnounceState({ co: activeCompanyId, msg: t.imports.completedAlert });
        await refreshCompanies();
      }
      prevActiveCountRef.current = { co: activeCompanyId, count: activeCount };
    } catch (err) {
      setErrorState({ co: activeCompanyId, msg: err instanceof Error ? err.message : "Error" });
    }
  }, [activeCompanyId, t.imports.completedAlert, refreshCompanies]);

  useEffect(() => {
    if (!activeCompanyId || isBlocked) return;
    let active = true;
    apiFetch<ImportJobDto[]>("/imports", { companyId: activeCompanyId })
      .then((data) => {
        if (!active) return;
        setLoaded({ co: activeCompanyId, jobs: data });
        setErrorState(null);
        prevActiveCountRef.current = {
          co: activeCompanyId,
          count: data.filter((j) => j.status === "Queued" || j.status === "Processing").length,
        };
      })
      .catch((err) => active && setErrorState({ co: activeCompanyId, msg: err instanceof Error ? err.message : "Error" }));
    return () => { active = false; };
  }, [activeCompanyId, isBlocked]);

  const hasActive = jobs.some((j) => j.status === "Queued" || j.status === "Processing");
  useEffect(() => {
    if (!hasActive || !activeCompanyId || isBlocked) return;
    const id = setInterval(() => { void loadJobs(); }, 1500);
    return () => clearInterval(id);
  }, [hasActive, activeCompanyId, isBlocked, loadJobs]);

  const handleUpload = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!activeCompanyId) return;
    const file = fileRef.current?.files?.[0];
    if (!file) return;

    setUploading(true);
    setErrorState(null);
    setAnnounceState(null);
    try {
      const form = new FormData();
      form.append("file", file);
      await apiFetch<ImportJobDto>("/imports/journals", { method: "POST", companyId: activeCompanyId, body: form });
      if (fileRef.current) fileRef.current.value = "";
      await loadJobs();
    } catch (err) {
      setErrorState({ co: activeCompanyId, msg: err instanceof Error ? err.message : "Error" });
    } finally {
      setUploading(false);
    }
  };

  if (isBlocked) return <ForbiddenView language={language} />;

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-lg font-semibold text-[#0f172a]">{t.imports.title}</h1>
            <p className="text-xs text-[#475569] mt-0.5">{t.imports.desc}</p>
          </div>
          {activeCompanyId && (
            <div data-tour="imp-templates" className="flex flex-wrap gap-2">
              <Link href="/journals?sourceType=BulkImport" className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-xs font-medium text-[#1e3a8a]">
                <span>{t.auditUx.openJournalsLink}</span>
                <ArrowRight className="w-3.5 h-3.5" aria-hidden="true" />
              </Link>
              <button
                type="button"
                onClick={() => void apiDownloadFile(`/imports/template-xlsx?lang=${language}&year=${fiscalYear}`, `${activeCompany?.code ?? "PT"}-template-import-jurnal-${language}.xlsx`, activeCompanyId)}
                className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-xs font-medium"
              >
                <Download className="w-3.5 h-3.5" aria-hidden="true" />
                <span>{t.imports.downloadXlsx}</span>
              </button>
              <button
                type="button"
                onClick={() => void apiDownloadFile(`/imports/template-csv?lang=${language}&year=${fiscalYear}`, `${activeCompany?.code ?? "PT"}-template-import-jurnal-${language}.csv`, activeCompanyId)}
                className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-xs font-medium"
              >
                <Download className="w-3.5 h-3.5" aria-hidden="true" />
                <span>{t.imports.downloadCsv}</span>
              </button>
            </div>
          )}
        </div>

        <form data-tour="imp-upload-form" onSubmit={handleUpload} className="bg-white border border-[#e2e8f0] rounded-md p-4 flex flex-wrap items-end gap-3 text-xs">
          <div className="flex-1 min-w-[240px]">
            <label htmlFor="import-file-input" className="block font-medium text-[#334155] mb-1">{t.imports.uploadLabel}</label>
            <input id="import-file-input" ref={fileRef} type="file" accept=".xlsx,.csv,.tsv" required className="block w-full text-xs text-[#334155] file:mr-3 file:py-1.5 file:px-3 file:rounded-md file:border file:border-[#cbd5e1] file:bg-[#f8fafc] file:text-xs file:font-medium" />
          </div>
          <button type="submit" disabled={uploading || !activeCompanyId} className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-[#1e3a8a] hover:bg-[#172554] disabled:opacity-50 text-white font-semibold">
            <UploadCloud className="w-4 h-4" aria-hidden="true" />
            <span>{uploading ? t.imports.uploading : t.imports.uploadBtn}</span>
          </button>
        </form>

        <AlertBanner tone="info">{t.rev29.journalProjectOptionalNote}</AlertBanner>

        {statusAnnouncement && (
          <AlertBanner tone="info">
            <span className="inline-flex flex-wrap items-center gap-2">
              <span>{statusAnnouncement}</span>
              <Link href="/journals?sourceType=BulkImport" className="font-semibold underline text-[#1e3a8a]">
                {t.auditUx.openJournalsLink}
              </Link>
            </span>
          </AlertBanner>
        )}
        {error && <AlertBanner tone="error">{error}</AlertBanner>}

        <div data-tour="imp-jobs-table" className="table-wrapper">
          <table className="fin-table fin-table-responsive">
            <thead>
              <tr>
                <th scope="col">{t.imports.fileName}</th>
                <th scope="col">{t.journals.status}</th>
                <th scope="col">{t.imports.progress}</th>
                <th scope="col" className="text-right">{t.imports.createdJournals}</th>
                <th scope="col">{t.imports.errorsCol}</th>
                <th scope="col">{t.periods.action}</th>
              </tr>
            </thead>
            <tbody>
              {jobs.length === 0 ? (
                <tr><td colSpan={6} className="text-center py-6 text-[#475569]">{t.imports.noJobs}</td></tr>
              ) : (
                jobs.map((job) => {
                  const isIndeterminate = job.status === "Queued" || job.totalRows === 0;
                  const canDeleteJob = job.status !== "Queued" && job.status !== "Processing";
                  const expanded = Boolean(expandedErrIds[job.id]);
                  const visibleErrors = expanded ? job.errors : job.errors.slice(0, 4);
                  return (
                    <tr key={job.id}>
                      <td data-label={t.imports.fileName}>
                        <div className="font-medium text-[#0f172a]">{job.fileName}</div>
                        <div className="text-[11px] text-[#475569]">{job.uploadedByName}</div>
                      </td>
                      <td data-label={t.journals.status}>
                        <span className={`px-2 py-0.5 rounded text-[11px] font-medium border ${job.status === "Completed" ? "bg-teal-50 text-[#0f766e] border-teal-200" : job.status === "Failed" ? "bg-red-50 text-[#b91c1c] border-red-200" : "bg-amber-50 text-amber-900 border-amber-200"}`}>
                          {t.imports.statuses[job.status]}
                        </span>
                      </td>
                      <td data-label={t.imports.progress} className="min-w-[180px]">
                        <div className="space-y-1">
                          <progress className="fin-progress" aria-label={`${job.fileName} ${t.imports.progress}`} {...(isIndeterminate ? {} : { value: job.processedRows, max: job.totalRows })} />
                          <div className="text-[11px] font-mono-num text-[#475569]">{job.processedRows} / {job.totalRows}</div>
                        </div>
                      </td>
                      <td data-label={t.imports.createdJournals} className="text-right font-mono-num font-semibold">
                        {job.createdJournalsCount > 0 ? (
                          <Link href="/journals?sourceType=BulkImport" className="text-[#1e3a8a] hover:underline">{job.createdJournalsCount}</Link>
                        ) : job.createdJournalsCount}
                      </td>
                      <td data-label={t.imports.errorsCol}>
                        {job.errors.length === 0 ? (
                          <span className="text-[#0f766e]">-</span>
                        ) : (
                          <div className="space-y-1">
                            <ul className="space-y-0.5 text-[11px] text-[#b91c1c] max-w-sm">
                              {visibleErrors.map((e, i) => (
                                <li key={i}>{t.polish.importRowPrefix} {e.rowNumber}{t.polish.importRowSuffix}: {e.message}</li>
                              ))}
                            </ul>
                            {job.errors.length > 4 && (
                              <button
                                type="button"
                                onClick={() => setExpandedErrIds((p) => ({ ...p, [job.id]: !p[job.id] }))}
                                className="text-[11px] font-semibold text-[#1e3a8a] hover:underline"
                              >
                                {expanded ? t.crud.hideErrors : `${t.crud.showAllErrors} (${job.errors.length})`}
                              </button>
                            )}
                          </div>
                        )}
                      </td>
                      <td data-label={t.periods.action}>
                        {canDeleteJob && (
                          <button
                            type="button"
                            aria-label={`${t.crud.deleteBtn} ${job.fileName}`}
                            onClick={() => setPendingDelete(job)}
                            className="p-1 rounded border border-red-200 text-[#b91c1c] bg-white hover:bg-red-50"
                          >
                            <Trash2 className="w-3.5 h-3.5" aria-hidden="true" />
                          </button>
                        )}
                      </td>
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>

        <ConfirmDialog
          open={pendingDelete !== null}
          title={t.crud.confirmDeleteImportTitle}
          message={pendingDelete ? `${pendingDelete.fileName}. ${t.crud.confirmDeleteImportMsg}` : t.crud.confirmDeleteImportMsg}
          confirmLabel={t.ux.confirmProceed}
          cancelLabel={t.companies.cancel}
          busy={deleting}
          onCancel={() => setPendingDelete(null)}
          onConfirm={async () => {
            if (!activeCompanyId || !pendingDelete) return;
            setDeleting(true);
            try {
              await apiFetch(`/imports/${pendingDelete.id}`, { method: "DELETE", companyId: activeCompanyId });
              setPendingDelete(null);
              showToast(t.crud.toastImportDeleted, "success");
              await loadJobs();
            } catch (err) {
              setPendingDelete(null);
              setErrorState({ co: activeCompanyId, msg: err instanceof Error ? err.message : "Error" });
            } finally { setDeleting(false); }
          }}
        />
      </div>
    </WorkspaceShell>
  );
}
