"use client";

import React, { useCallback, useEffect, useRef, useState } from "react";
import { Download, UploadCloud } from "lucide-react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { apiDownloadFile, apiFetch } from "@/lib/api";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { ImportJobDto } from "@/types/accounting";

export default function ImportsPage() {
  const { activeCompany, activeCompanyId, fiscalYear, language } = useWorkspace();
  const t = getDictionary(language);
  const fileRef = useRef<HTMLInputElement>(null);

  const [jobs, setJobs] = useState<ImportJobDto[]>([]);
  const [uploading, setUploading] = useState(false);
  const [error, setError] = useState("");
  const [statusAnnouncement, setStatusAnnouncement] = useState("");
  const prevActiveCountRef = useRef(0);

  const loadJobs = useCallback(async () => {
    if (!activeCompanyId) return;
    try {
      const data = await apiFetch<ImportJobDto[]>("/imports", { companyId: activeCompanyId });
      setJobs(data);
      const activeCount = data.filter((j) => j.status === "Queued" || j.status === "Processing").length;
      if (prevActiveCountRef.current > 0 && activeCount === 0) {
        setStatusAnnouncement(t.imports.completedAlert);
      }
      prevActiveCountRef.current = activeCount;
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    }
  }, [activeCompanyId, t.imports.completedAlert]);

  useEffect(() => {
    if (!activeCompanyId) return;
    let active = true;
    apiFetch<ImportJobDto[]>("/imports", { companyId: activeCompanyId })
      .then((data) => {
        if (!active) return;
        setJobs(data);
        prevActiveCountRef.current = data.filter((j) => j.status === "Queued" || j.status === "Processing").length;
      })
      .catch((err) => active && setError(err instanceof Error ? err.message : "Error"));
    return () => {
      active = false;
    };
  }, [activeCompanyId]);

  const hasActive = jobs.some((j) => j.status === "Queued" || j.status === "Processing");
  useEffect(() => {
    if (!hasActive || !activeCompanyId) return;
    const id = setInterval(() => {
      void loadJobs();
    }, 1500);
    return () => clearInterval(id);
  }, [hasActive, activeCompanyId, loadJobs]);

  const handleUpload = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!activeCompanyId) return;
    const file = fileRef.current?.files?.[0];
    if (!file) return;

    setUploading(true);
    setError("");
    setStatusAnnouncement("");
    try {
      const form = new FormData();
      form.append("file", file);
      await apiFetch<ImportJobDto>("/imports/journals", {
        method: "POST",
        companyId: activeCompanyId,
        body: form,
      });
      if (fileRef.current) fileRef.current.value = "";
      await loadJobs();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setUploading(false);
    }
  };

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-lg font-semibold text-[#0f172a]">{t.imports.title}</h1>
            <p className="text-xs text-[#475569] mt-0.5">{t.imports.desc}</p>
          </div>
          {activeCompanyId && (
            <div className="flex flex-wrap gap-2">
              <button
                type="button"
                onClick={() =>
                  void apiDownloadFile(
                    `/imports/template-xlsx?lang=${language}&year=${fiscalYear}`,
                    `${activeCompany?.code ?? "PT"}-template-import-jurnal-${language}.xlsx`,
                    activeCompanyId
                  )
                }
                className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-xs font-medium"
              >
                <Download className="w-3.5 h-3.5" aria-hidden="true" />
                <span>{t.imports.downloadXlsx}</span>
              </button>
              <button
                type="button"
                onClick={() =>
                  void apiDownloadFile(
                    `/imports/template-csv?lang=${language}&year=${fiscalYear}`,
                    `${activeCompany?.code ?? "PT"}-template-import-jurnal-${language}.csv`,
                    activeCompanyId
                  )
                }
                className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-xs font-medium"
              >
                <Download className="w-3.5 h-3.5" aria-hidden="true" />
                <span>{t.imports.downloadCsv}</span>
              </button>
            </div>
          )}
        </div>

        <form onSubmit={handleUpload} className="bg-white border border-[#e2e8f0] rounded-md p-4 flex flex-wrap items-end gap-3 text-xs">
          <div className="flex-1 min-w-[240px]">
            <label htmlFor="import-file-input" className="block font-medium text-[#334155] mb-1">
              {t.imports.uploadLabel}
            </label>
            <input
              id="import-file-input"
              ref={fileRef}
              type="file"
              accept=".xlsx,.csv,.tsv"
              required
              className="block w-full text-xs text-[#334155] file:mr-3 file:py-1.5 file:px-3 file:rounded-md file:border file:border-[#cbd5e1] file:bg-[#f8fafc] file:text-xs file:font-medium"
            />
          </div>
          <button
            type="submit"
            disabled={uploading || !activeCompanyId}
            className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-[#1e3a8a] hover:bg-[#172554] disabled:opacity-50 text-white font-semibold"
          >
            <UploadCloud className="w-4 h-4" aria-hidden="true" />
            <span>{uploading ? t.imports.uploading : t.imports.uploadBtn}</span>
          </button>
        </form>

        {statusAnnouncement && <AlertBanner tone="info">{statusAnnouncement}</AlertBanner>}
        {error && <AlertBanner tone="error">{error}</AlertBanner>}

        <div className="table-wrapper">
          <table className="fin-table fin-table-responsive">
            <thead>
              <tr>
                <th scope="col">{t.imports.fileName}</th>
                <th scope="col">{t.journals.status}</th>
                <th scope="col">{t.imports.progress}</th>
                <th scope="col" className="text-right">{t.imports.createdJournals}</th>
                <th scope="col">{t.imports.errorsCol}</th>
              </tr>
            </thead>
            <tbody>
              {jobs.length === 0 ? (
                <tr>
                  <td colSpan={5} className="text-center py-6 text-[#475569]">{t.imports.noJobs}</td>
                </tr>
              ) : (
                jobs.map((job) => {
                  const isIndeterminate = job.status === "Queued" || job.totalRows === 0;
                  return (
                    <tr key={job.id}>
                      <td data-label={t.imports.fileName}>
                        <div className="font-medium text-[#0f172a]">{job.fileName}</div>
                        <div className="text-[11px] text-[#475569]">{job.uploadedByName}</div>
                      </td>
                      <td data-label={t.journals.status}>
                        <span
                          className={`px-2 py-0.5 rounded text-[11px] font-medium border ${
                            job.status === "Completed"
                              ? "bg-teal-50 text-[#0f766e] border-teal-200"
                              : job.status === "Failed"
                              ? "bg-red-50 text-[#b91c1c] border-red-200"
                              : "bg-amber-50 text-amber-900 border-amber-200"
                          }`}
                        >
                          {t.imports.statuses[job.status]}
                        </span>
                      </td>
                      <td data-label={t.imports.progress} className="min-w-[180px]">
                        <div className="space-y-1">
                          <progress
                            className="fin-progress"
                            aria-label={`${job.fileName} ${t.imports.progress}`}
                            {...(isIndeterminate ? {} : { value: job.processedRows, max: job.totalRows })}
                          />
                          <div className="text-[11px] font-mono-num text-[#475569]">
                            {job.processedRows} / {job.totalRows}
                          </div>
                        </div>
                      </td>
                      <td data-label={t.imports.createdJournals} className="text-right font-mono-num font-semibold">
                        {job.createdJournalsCount}
                      </td>
                      <td data-label={t.imports.errorsCol}>
                        {job.errors.length === 0 ? (
                          <span className="text-[#0f766e]">-</span>
                        ) : (
                          <ul className="space-y-0.5 text-[11px] text-[#b91c1c] max-w-sm">
                            {job.errors.slice(0, 4).map((e, i) => (
                              <li key={i}>
                                Row {e.rowNumber}: {e.message}
                              </li>
                            ))}
                          </ul>
                        )}
                      </td>
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>
      </div>
    </WorkspaceShell>
  );
}
