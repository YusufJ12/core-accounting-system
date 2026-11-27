"use client";

import React, { useEffect, useRef, useState } from "react";
import { Download, Printer, X } from "lucide-react";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { apiFetchBlob } from "@/lib/api";
import { getDictionary } from "@/i18n";
import type { Language } from "@/types/accounting";

interface Props {
  open: boolean;
  companyId: string;
  pdfPath: string;
  fileName: string;
  title: string;
  language: Language;
  onClose: () => void;
}

export function DocumentPreviewModal({
  open,
  companyId,
  pdfPath,
  fileName,
  title,
  language,
  onClose,
}: Props) {
  const t = getDictionary(language);
  const dialogRef = useRef<HTMLDialogElement>(null);
  const iframeRef = useRef<HTMLIFrameElement>(null);

  const [docState, setDocState] = useState<{
    key: string;
    blobUrl: string | null;
    error: string;
  }>({ key: "", blobUrl: null, error: "" });

  const requestKey = open && pdfPath ? `${companyId}:${pdfPath}` : "";
  const loading = Boolean(requestKey && docState.key !== requestKey);
  const blobUrl = docState.key === requestKey ? docState.blobUrl : null;
  const error = docState.key === requestKey ? docState.error : "";

  useEffect(() => {
    const dlg = dialogRef.current;
    if (!dlg) return;
    if (open && !dlg.open) dlg.showModal();
    else if (!open && dlg.open) dlg.close();
  }, [open]);

  useEffect(() => {
    if (!open || !pdfPath) return;
    let active = true;
    let createdUrl: string | null = null;
    const key = `${companyId}:${pdfPath}`;

    apiFetchBlob(pdfPath, companyId)
      .then((blob) => {
        if (!active) return;
        createdUrl = URL.createObjectURL(blob);
        setDocState({ key, blobUrl: createdUrl, error: "" });
      })
      .catch((err) => {
        if (active) {
          setDocState({
            key,
            blobUrl: null,
            error: err instanceof Error ? err.message : t.exports.failed,
          });
        }
      });

    return () => {
      active = false;
      if (createdUrl) URL.revokeObjectURL(createdUrl);
    };
  }, [open, pdfPath, companyId, t.exports.failed]);

  const handlePrintFrame = () => {
    const win = iframeRef.current?.contentWindow;
    if (win) {
      win.focus();
      win.print();
    }
  };

  const handleDownload = () => {
    if (!blobUrl) return;
    const a = document.createElement("a");
    a.href = blobUrl;
    a.download = fileName;
    a.click();
  };

  if (!open) return null;

  return (
    <dialog
      ref={dialogRef}
      onClose={onClose}
      aria-labelledby="doc-preview-title"
      className="m-auto w-[95vw] max-w-5xl h-[90vh] rounded-md border border-[#cbd5e1] bg-white p-0 shadow-lg flex flex-col"
    >
      <div className="flex flex-wrap items-center justify-between gap-2 px-4 py-2.5 border-b border-[#e2e8f0] bg-[#f8fafc]">
        <div className="min-w-0">
          <h2 id="doc-preview-title" className="text-sm font-semibold text-[#0f172a] truncate">
            {title}
          </h2>
          <p className="text-[11px] text-[#475569]">{t.doc.previewModalTitle}</p>
        </div>

        <div className="flex items-center gap-2">
          <button
            type="button"
            disabled={!blobUrl || loading}
            onClick={handlePrintFrame}
            className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md bg-[#1e3a8a] hover:bg-[#172554] disabled:opacity-50 text-white text-xs font-semibold"
          >
            <Printer className="w-3.5 h-3.5" aria-hidden="true" />
            <span>{t.doc.printNowBtn}</span>
          </button>
          <button
            type="button"
            disabled={!blobUrl || loading}
            onClick={handleDownload}
            className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] disabled:opacity-50 text-[#0f172a] text-xs font-medium"
          >
            <Download className="w-3.5 h-3.5" aria-hidden="true" />
            <span>{t.doc.downloadPdfBtn}</span>
          </button>
          <button
            type="button"
            onClick={onClose}
            aria-label={t.companies.cancel}
            className="p-1.5 rounded-md border border-[#cbd5e1] bg-white text-[#475569] hover:text-[#0f172a]"
          >
            <X className="w-4 h-4" aria-hidden="true" />
          </button>
        </div>
      </div>

      <div className="flex-1 min-h-0 p-3 bg-[#e2e8f0] flex flex-col">
        {loading && (
          <div className="flex-1 flex items-center justify-center bg-white rounded text-xs text-[#475569]">
            {t.doc.loadingDoc}
          </div>
        )}
        {error && <AlertBanner tone="error">{error}</AlertBanner>}
        {!loading && !error && blobUrl && (
          <iframe
            ref={iframeRef}
            src={blobUrl}
            title={title}
            className="w-full flex-1 rounded border border-[#cbd5e1] bg-white"
          />
        )}
      </div>
    </dialog>
  );
}
