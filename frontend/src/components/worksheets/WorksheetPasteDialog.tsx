"use client";

import React, { useState } from "react";
import { ModalShell } from "@/components/ui/ModalShell";
import { defaultDateForFiscalYear, numberToIdrInput, parseAmountInput } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type { Language, WorksheetColumnDto } from "@/types/accounting";

export interface ParsedPasteRow {
  entryDate: string;
  referenceNo: string;
  description: string;
  cells: Record<string, string>;
}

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

  const handleApply = (e: React.FormEvent) => {
    e.preventDefault();
    const lines = rawText
      .split(/\r?\n/)
      .map((l) => l.trimEnd())
      .filter((l) => l.trim().length > 0);

    const parsed: ParsedPasteRow[] = lines.map((line) => {
      const parts = line.split("\t");
      const rawDate = (parts[0] ?? "").trim();
      const isoDate = /^\d{4}-\d{2}-\d{2}$/.test(rawDate) ? rawDate : fallbackDate;
      const cells: Record<string, string> = {};
      columns.forEach((col, i) => {
        const val = parts[3 + i] ?? "";
        const num = parseAmountInput(val);
        if (num > 0) cells[col.id] = numberToIdrInput(num);
      });
      return {
        entryDate: isoDate,
        referenceNo: (parts[1] ?? "").trim(),
        description: (parts[2] ?? "").trim(),
        cells,
      };
    });

    onApply(parsed);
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
          <button type="submit" form="ws-paste-form" className="h-9 px-3 rounded-md bg-[#1e3a8a] text-white font-semibold">
            {t.worksheets.applyPaste}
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
          rows={8}
          autoFocus
          value={rawText}
          onChange={(e) => setRawText(e.target.value)}
          placeholder={t.polish.pasteSamplePlaceholder}
          className="w-full p-2.5 border border-[#cbd5e1] rounded-md font-mono text-xs"
        />
      </form>
    </ModalShell>
  );
}
