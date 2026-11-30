"use client";

import React, { useMemo, useState } from "react";
import { ModalShell } from "@/components/ui/ModalShell";
import { defaultDateForFiscalYear } from "@/lib/format";
import { parseWorksheetPasteRows, type ParsedWorksheetRow } from "@/lib/tsv";
import { getDictionary } from "@/i18n";
import type { Language, WorksheetColumnDto } from "@/types/accounting";

export type ParsedPasteRow = ParsedWorksheetRow;

interface Props {
  open: boolean;
  fiscalYear: number;
  language: Language;
  columns: WorksheetColumnDto[];
  onClose: () => void;
  onApply: (rows: ParsedPasteRow[]) => void;
}

export function WorksheetPasteDialog({ open, fiscalYear, language, columns, onClose, onApply }: Props) {
  const t = getDictionary(language);
  const [rawText, setRawText] = useState("");
  const fallbackDate = defaultDateForFiscalYear(fiscalYear);

  const previewRows = useMemo(
    () => (rawText.trim() ? parseWorksheetPasteRows(rawText, columns, fallbackDate) : []),
    [rawText, columns, fallbackDate]
  );

  const handleApply = (e: React.FormEvent) => {
    e.preventDefault();
    if (previewRows.length === 0) return;
    onApply(previewRows);
    setRawText("");
    onClose();
  };

  return (
    <ModalShell
      open={open}
      onClose={onClose}
      size="lg"
      closeLabel={t.companies.cancel}
      title={t.worksheets.pasteExcel}
      footer={
        <>
          <button type="button" onClick={onClose} className="h-9 px-3 rounded-md border border-[#cbd5e1] bg-white">
            {t.companies.cancel}
          </button>
          <button
            type="submit"
            form="ws-paste-form"
            disabled={previewRows.length === 0}
            className="h-9 px-3 rounded-md bg-[#1e3a8a] text-white font-semibold disabled:opacity-50"
          >
            {t.worksheets.applyPaste}
            {previewRows.length > 0 ? ` (${previewRows.length})` : ""}
          </button>
        </>
      }
    >
      <form id="ws-paste-form" onSubmit={handleApply} className="space-y-3">
        <p className="text-[#475569]">{t.worksheets.pasteHint}</p>
        <div className="p-2 rounded bg-[#f8fafc] border border-[#e2e8f0] font-mono text-[11px] overflow-x-auto">
          {t.polish.pasteColsFormat}
          {columns.slice(0, 4).map((c) => `[TAB]${language === "zh" ? c.headerZh : c.headerId}`)}
        </div>
        <label htmlFor="tsv-paste-box" className="sr-only">
          {t.worksheets.pasteExcel}
        </label>
        <textarea
          id="tsv-paste-box"
          rows={9}
          autoFocus
          value={rawText}
          onChange={(e) => setRawText(e.target.value)}
          placeholder={t.polish.pasteSamplePlaceholder}
          className="w-full p-2.5 border border-[#cbd5e1] rounded-md font-mono text-xs"
        />
        <div className="text-[11px] text-[#475569]" role="status">
          {t.polish.pasteDetectedPrefix}{" "}
          <strong className="font-mono-num text-[#1e3a8a]">{previewRows.length}</strong>{" "}
          {t.polish.pasteDetectedSuffix}
        </div>
      </form>
    </ModalShell>
  );
}
