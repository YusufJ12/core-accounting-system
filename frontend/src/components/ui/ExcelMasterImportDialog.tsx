"use client";

import React, { useRef, useState } from "react";
import { Download, UploadCloud } from "lucide-react";
import { ModalShell } from "@/components/ui/ModalShell";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { useToast } from "@/context/ToastContext";
import { apiDownloadFile, apiFetch } from "@/lib/api";
import { getDictionary } from "@/i18n";
import type { Language } from "@/types/accounting";

interface Props {
  open: boolean;
  mode: "coa" | "opening-balances";
  companyId: string;
  companyCode?: string;
  language: Language;
  onClose: () => void;
  onImported: () => Promise<void> | void;
}

export function ExcelMasterImportDialog({
  open,
  mode,
  companyId,
  companyCode = "PT",
  language,
  onClose,
  onImported,
}: Props) {
  const t = getDictionary(language);
  const { showToast } = useToast();
  const fileRef = useRef<HTMLInputElement>(null);

  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [partialResult, setPartialResult] = useState<{
    createdCount: number;
    updatedCount: number;
    errors: string[];
  } | null>(null);

  if (!open) return null;

  const isCoa = mode === "coa";
  const templatePath = isCoa
    ? `/imports/coa-template-xlsx?lang=${language}`
    : `/imports/opening-balance-template-xlsx?lang=${language}`;
  const templateFilename = isCoa
    ? `template-import-coa-${language}.xlsx`
    : `${companyCode}-saldo-awal-${language}.xlsx`;
  const uploadPath = isCoa ? "/imports/coa" : "/imports/opening-balances";

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    const file = fileRef.current?.files?.[0];
    if (!file) return;
    setBusy(true);
    setError("");
    setPartialResult(null);
    try {
      const form = new FormData();
      form.append("file", file);
      const res = await apiFetch<{
        createdCount?: number;
        updatedCount?: number;
        errors?: string[];
      } | null>(uploadPath, { method: "POST", companyId, body: form });
      if (fileRef.current) fileRef.current.value = "";
      await onImported();
      const errs = res?.errors ?? [];
      if (errs.length > 0) {
        setPartialResult({
          createdCount: res?.createdCount ?? 0,
          updatedCount: res?.updatedCount ?? 0,
          errors: errs,
        });
        return;
      }
      const summary =
        res && (res.createdCount !== undefined || res.updatedCount !== undefined)
          ? `${t.doc.importSuccess} (${t.rev29.importCreatedLabel}: ${res.createdCount ?? 0}, ${t.rev29.importUpdatedLabel}: ${res.updatedCount ?? 0})`
          : t.doc.importSuccess;
      showToast(summary);
      onClose();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setBusy(false);
    }
  };

  return (
    <ModalShell
      open={open}
      onClose={onClose}
      size="md"
      closeLabel={t.companies.cancel}
      title={isCoa ? t.doc.importCoaTitle : t.doc.importObTitle}
      footer={
        <>
          <button type="button" onClick={onClose} className="h-9 px-3 rounded-md border border-[#cbd5e1] bg-white">
            {t.companies.cancel}
          </button>
          <button
            type="submit"
            form="excel-master-import-form"
            disabled={busy}
            className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-[#1e3a8a] hover:bg-[#172554] disabled:opacity-50 text-white font-semibold"
          >
            <UploadCloud className="w-4 h-4" aria-hidden="true" />
            <span>{busy ? t.imports.uploading : t.doc.uploadProcessBtn}</span>
          </button>
        </>
      }
    >
      <form id="excel-master-import-form" onSubmit={handleSubmit} className="space-y-3">
        <p className="text-[#475569] leading-relaxed">{isCoa ? t.doc.importCoaHint : t.doc.importObHint}</p>

        <div>
          <button
            type="button"
            onClick={() => void apiDownloadFile(templatePath, templateFilename, companyId)}
            className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md border border-[#1e3a8a] text-[#1e3a8a] bg-white hover:bg-[#eff6ff] font-semibold"
          >
            <Download className="w-3.5 h-3.5" aria-hidden="true" />
            <span>{t.doc.downloadTemplateBtn}</span>
          </button>
        </div>

        {error && <AlertBanner tone="error">{error}</AlertBanner>}
        {partialResult && (
          <AlertBanner tone="warning">
            <div className="space-y-1.5">
              <div className="font-semibold">
                {t.rev29.importPartialErrorTitle} ({t.rev29.importCreatedLabel}: {partialResult.createdCount}, {t.rev29.importUpdatedLabel}: {partialResult.updatedCount})
              </div>
              <ul className="list-disc pl-4 space-y-0.5 max-h-40 overflow-y-auto text-[11px]">
                {partialResult.errors.map((errMsg, idx) => (
                  <li key={idx}>{errMsg}</li>
                ))}
              </ul>
            </div>
          </AlertBanner>
        )}

        <div>
          <label htmlFor="master-xlsx-input" className="block font-medium text-[#334155] mb-1">
            {t.imports.uploadLabel}
          </label>
          <input
            id="master-xlsx-input"
            ref={fileRef}
            type="file"
            accept=".xlsx"
            required
            className="block w-full text-xs text-[#334155] file:mr-3 file:py-1.5 file:px-3 file:rounded-md file:border file:border-[#cbd5e1] file:bg-[#f8fafc] file:text-xs file:font-medium"
          />
        </div>
      </form>
    </ModalShell>
  );
}
