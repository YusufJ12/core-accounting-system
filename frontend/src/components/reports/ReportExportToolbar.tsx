"use client";

import React, { useEffect, useRef, useState } from "react";
import { FileSpreadsheet, FileText, Printer } from "lucide-react";
import { DocumentPreviewModal } from "@/components/reports/DocumentPreviewModal";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { ToggleSwitch } from "@/components/ui/ToggleSwitch";
import { apiDownloadFile } from "@/lib/api";
import { getDictionary } from "@/i18n";
import { useWorkspace } from "@/context/WorkspaceContext";
import type { Language } from "@/types/accounting";

export type ExportLang = "id" | "zh" | "bilingual";

export type ExportReportType =
  | "income-statement"
  | "income-statement-12m"
  | "balance-sheet"
  | "worksheet-10col"
  | "tax-reconciliation"
  | "general-ledger"
  | "journals"
  | "coa"
  | "opening-balances"
  | "fixed-assets"
  | "audit-logs";

interface Props {
  companyId: string;
  companyCode?: string;
  reportType: ExportReportType;
  year: number;
  fromMonth?: number;
  toMonth?: number;
  asOfMonth?: number;
  month?: number;
  status?: string;
  sourceType?: string;
  position?: string;
  fiscalCategory?: string;
  hideZero?: boolean;
  search?: string;
  fromDate?: string;
  toDate?: string;
  action?: string;
  tzOffsetMinutes?: number;
  accountId?: string;
  projectId?: string;
  showNotesToggle?: boolean;
  excludeOpeningBalance?: boolean;
  language: Language;
  controlsId?: string;
}

export function ReportExportToolbar({
  companyId,
  companyCode = "RPT",
  reportType,
  year,
  fromMonth = 1,
  toMonth = 12,
  asOfMonth = 12,
  month,
  status,
  sourceType,
  position,
  fiscalCategory,
  hideZero,
  search,
  fromDate,
  toDate,
  action,
  tzOffsetMinutes,
  accountId,
  projectId,
  showNotesToggle = false,
  excludeOpeningBalance,
  language,
  controlsId,
}: Props) {
  const t = getDictionary(language);
  const { user, systemSettings } = useWorkspace();
  const isInternal = user?.originType === "InternalFirm";
  const toolbarRef = useRef<HTMLDivElement>(null);
  const [includeNotes, setIncludeNotes] = useState(true);

  const defaultChosen: ExportLang =
    systemSettings.defaultExportLangMode === "bilingual" ? "bilingual" : language;
  const [langState, setLangState] = useState<{
    base: Language;
    baseMode: string;
    chosen: ExportLang;
  }>({
    base: language,
    baseMode: systemSettings.defaultExportLangMode,
    chosen: defaultChosen,
  });
  const exportLang: ExportLang =
    langState.base === language && langState.baseMode === systemSettings.defaultExportLangMode
      ? langState.chosen
      : defaultChosen;
  const setExportLang = (chosen: ExportLang) =>
    setLangState({ base: language, baseMode: systemSettings.defaultExportLangMode, chosen });

  const [busy, setBusy] = useState(false);
  const [statusState, setStatusState] = useState<{ msg: string; isError: boolean } | null>(null);
  const [previewOpen, setPreviewOpen] = useState(false);

  useEffect(() => {
    const bar = toolbarRef.current;
    if (!bar || "focusGroup" in HTMLElement.prototype) return;

    const items = Array.from(bar.querySelectorAll<HTMLButtonElement>("button"));
    if (items.length === 0) return;
    items.forEach((b, i) => {
      b.tabIndex = i === 0 ? 0 : -1;
    });

    const onFocusIn = ({ target }: FocusEvent) => {
      if (target instanceof HTMLButtonElement && items.includes(target)) {
        items.forEach((b) => {
          b.tabIndex = b === target ? 0 : -1;
        });
      }
    };

    const onKeyDown = (e: KeyboardEvent) => {
      const idx = items.indexOf(document.activeElement as HTMLButtonElement);
      if (idx === -1) return;
      const rtl = getComputedStyle(bar).direction === "rtl";
      const nextStep = e.key === "ArrowRight" ? (rtl ? -1 : 1) : e.key === "ArrowLeft" ? (rtl ? 1 : -1) : 0;

      if (nextStep !== 0) {
        e.preventDefault();
        items[(idx + nextStep + items.length) % items.length].focus();
      } else if (e.key === "Home") {
        e.preventDefault();
        items[0].focus();
      } else if (e.key === "End") {
        e.preventDefault();
        items[items.length - 1].focus();
      }
    };

    bar.addEventListener("focusin", onFocusIn);
    bar.addEventListener("keydown", onKeyDown);
    return () => {
      bar.removeEventListener("focusin", onFocusIn);
      bar.removeEventListener("keydown", onKeyDown);
    };
  }, []);

  const buildExportPath = (format: "pdf" | "xlsx") => {
    const params = new URLSearchParams({
      year: String(year),
      fromMonth: String(fromMonth),
      toMonth: String(toMonth),
      asOfMonth: String(asOfMonth),
      lang: exportLang,
    });
    if (month !== undefined) params.set("month", String(month));
    if (status) params.set("status", status);
    if (sourceType) params.set("sourceType", sourceType);
    if (position) params.set("position", position);
    if (fiscalCategory) params.set("fiscalCategory", fiscalCategory);
    if (hideZero !== undefined) params.set("hideZero", String(hideZero));
    if (search) params.set("search", search);
    if (fromDate) params.set("fromDate", fromDate);
    if (toDate) params.set("toDate", toDate);
    if (action) params.set("action", action);
    if (tzOffsetMinutes !== undefined) params.set("tzOffsetMinutes", String(tzOffsetMinutes));
    if (accountId) params.set("accountId", accountId);
    if (projectId) params.set("projectId", projectId);
    if (showNotesToggle) params.set("includeNotes", String(isInternal ? includeNotes : false));
    if (excludeOpeningBalance !== undefined) params.set("excludeOpeningBalance", String(excludeOpeningBalance));
    return `/exports/${reportType}/${format}?${params.toString()}`;
  };

  const buildFileName = (format: "pdf" | "xlsx") =>
    `${companyCode}-${reportType}-${year}-${exportLang}.${format}`;

  const triggerDownload = async (format: "pdf" | "xlsx") => {
    if (busy) return;
    setBusy(true);
    setStatusState(null);
    try {
      await apiDownloadFile(buildExportPath(format), buildFileName(format), companyId);
      setStatusState({ msg: format === "pdf" ? t.exports.donePdf : t.exports.doneExcel, isError: false });
    } catch (err) {
      setStatusState({ msg: err instanceof Error && err.message ? err.message : t.exports.failed, isError: true });
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="no-print flex flex-wrap items-center gap-2">
      {showNotesToggle && isInternal && (
        <ToggleSwitch
          checked={includeNotes}
          onChange={setIncludeNotes}
          label={t.rev29.includeNotesLabel}
        />
      )}
      <div
        ref={toolbarRef}
        role="toolbar"
        aria-label={t.exports.toolbarLabel}
        aria-controls={controlsId}
        className="export-toolbar"
        {...({ focusgroup: "toolbar wrap" } as Record<string, string>)}
      >
        <div role="group" aria-label={t.exports.langGroup}>
          <button type="button" aria-pressed={exportLang === "id"} onClick={() => setExportLang("id")}>
            ID
          </button>
          <button type="button" aria-pressed={exportLang === "zh"} onClick={() => setExportLang("zh")}>
            中文
          </button>
          <button type="button" aria-pressed={exportLang === "bilingual"} onClick={() => setExportLang("bilingual")}>
            {t.exports.bilingual}
          </button>
        </div>

        <span role="separator" aria-orientation="vertical" />

        <div role="group" aria-label={t.exports.actionGroup}>
          <button type="button" aria-disabled={busy ? "true" : undefined} onClick={() => void triggerDownload("pdf")}>
            <FileText className="w-3.5 h-3.5 text-[#b91c1c]" aria-hidden="true" />
            <span>{t.exports.pdfBtn}</span>
          </button>
          <button type="button" aria-disabled={busy ? "true" : undefined} onClick={() => void triggerDownload("xlsx")}>
            <FileSpreadsheet className="w-3.5 h-3.5 text-[#0f766e]" aria-hidden="true" />
            <span>{t.exports.excelBtn}</span>
          </button>
          <button type="button" onClick={() => setPreviewOpen(true)}>
            <Printer className="w-3.5 h-3.5 text-[#1e3a8a]" aria-hidden="true" />
            <span>{t.doc.previewPrintBtn}</span>
          </button>
        </div>
      </div>

      {statusState && <AlertBanner tone={statusState.isError ? "error" : "success"}>{statusState.msg}</AlertBanner>}

      <DocumentPreviewModal
        open={previewOpen}
        companyId={companyId}
        pdfPath={buildExportPath("pdf")}
        fileName={buildFileName("pdf")}
        title={`${companyCode} - ${reportType} (${exportLang.toUpperCase()})`}
        language={language}
        onClose={() => setPreviewOpen(false)}
      />
    </div>
  );
}
