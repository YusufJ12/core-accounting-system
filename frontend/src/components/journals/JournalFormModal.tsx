"use client";

import React, { useCallback, useEffect, useMemo, useState } from "react";
import { Plus, Scale } from "lucide-react";
import { ModalShell } from "@/components/ui/ModalShell";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { JournalLinesGrid, type JournalLineDraft } from "@/components/journals/JournalLinesGrid";
import { useToast } from "@/context/ToastContext";
import { apiFetch } from "@/lib/api";
import { defaultDateForFiscalYear, formatIdr, isImeComposingKey, numberToIdrInput, parseAmountInput } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type { AccountDto, CompanyProjectDto, JournalEntryDto, Language } from "@/types/accounting";

interface CachedJournalDraft {
  entryDate?: string;
  referenceNo?: string;
  description?: string;
  lines?: JournalLineDraft[];
}

interface Props {
  open: boolean;
  editing: JournalEntryDto | null;
  companyId: string;
  fiscalYear: number;
  language: Language;
  isInternal?: boolean;
  accounts: AccountDto[];
  projects: CompanyProjectDto[];
  onClose: () => void;
  onSaved: () => void;
}

const newEmptyLine = (seed: number): JournalLineDraft => ({
  key: `${Date.now()}-${seed}`,
  accountId: "",
  projectId: "",
  description: "",
  debit: "",
  credit: "",
  fiscalOverrideCategory: "",
});

function draftHasContent(referenceNo?: string, description?: string, lines?: JournalLineDraft[]): boolean {
  return (
    Boolean(referenceNo?.trim()) ||
    Boolean(description?.trim()) ||
    Boolean(
      lines?.some(
        (l) =>
          Boolean(l.accountId) ||
          Boolean(l.projectId) ||
          Boolean(l.description?.trim()) ||
          Boolean(l.debit?.trim()) ||
          Boolean(l.credit?.trim())
      )
    )
  );
}

function readCachedDraft(draftKey: string): CachedJournalDraft | null {
  if (typeof window === "undefined") return null;
  try {
    const raw = localStorage.getItem(draftKey);
    if (!raw) return null;
    const parsed = JSON.parse(raw) as CachedJournalDraft;
    return draftHasContent(parsed.referenceNo, parsed.description, parsed.lines) ? parsed : null;
  } catch {
    return null;
  }
}

export function JournalFormModal({ open, editing, companyId, fiscalYear, language, isInternal = false, accounts, projects, onClose, onSaved }: Props) {
  const t = getDictionary(language);
  const { showToast } = useToast();
  const draftKey = `coreacc_jvdraft_${companyId}`;
  const initialCache = useMemo(() => (!editing ? readCachedDraft(draftKey) : null), [editing, draftKey]);

  const [entryDate, setEntryDate] = useState(editing?.entryDate ?? initialCache?.entryDate ?? defaultDateForFiscalYear(fiscalYear));
  const [referenceNo, setReferenceNo] = useState(editing?.referenceNo ?? initialCache?.referenceNo ?? "");
  const [description, setDescription] = useState(editing?.description ?? initialCache?.description ?? "");
  const [lines, setLines] = useState<JournalLineDraft[]>(() => {
    if (editing && editing.lines.length > 0) {
      return editing.lines.map((l) => ({
        key: l.id, accountId: l.accountId, projectId: l.projectId ?? "", description: l.description,
        debit: numberToIdrInput(l.debit), credit: numberToIdrInput(l.credit),
        fiscalOverrideCategory: l.fiscalOverrideCategory ?? "",
      }));
    }
    return initialCache?.lines && initialCache.lines.length >= 2 ? initialCache.lines : [newEmptyLine(1), newEmptyLine(2)];
  });

  const [restoredFromCache, setRestoredFromCache] = useState(Boolean(initialCache));
  const [error, setError] = useState("");
  const [submitting, setSubmitting] = useState(false);

  useEffect(() => {
    if (!open || editing) return;
    if (draftHasContent(referenceNo, description, lines)) {
      localStorage.setItem(draftKey, JSON.stringify({ entryDate, referenceNo, description, lines }));
    } else {
      localStorage.removeItem(draftKey);
    }
  }, [open, editing, draftKey, entryDate, referenceNo, description, lines]);

  const totals = useMemo(() => {
    let d = 0, c = 0;
    for (const l of lines) { d += parseAmountInput(l.debit); c += parseAmountInput(l.credit); }
    return { debit: d, credit: c, diff: Math.round((d - c) * 10000) / 10000 };
  }, [lines]);

  const applyAutoBalance = useCallback(() => {
    if (totals.diff === 0) return;
    setLines((prev) => {
      const next = [...prev];
      const lastIdx = next.length - 1;
      const last = next[lastIdx];
      const needCredit = totals.diff > 0;
      const amtStr = numberToIdrInput(Math.abs(totals.diff));
      if (!last.debit && !last.credit) {
        next[lastIdx] = { ...last, debit: needCredit ? "" : amtStr, credit: needCredit ? amtStr : "" };
      } else {
        next.push({ ...newEmptyLine(next.length + 1), debit: needCredit ? "" : amtStr, credit: needCredit ? amtStr : "" });
      }
      return next;
    });
  }, [totals.diff]);

  const handleSave = useCallback(
    async (submitForPosting: boolean) => {
      if (submitting) return;
      const hasMissingAccountLine = lines.some(
        (l) => !l.accountId && (parseAmountInput(l.debit) > 0 || parseAmountInput(l.credit) > 0)
      );
      if (hasMissingAccountLine) {
        setError(t.auditUx.jvMissingAccountErr);
        showToast(t.auditUx.jvMissingAccountErr, "error");
        return;
      }

      const validLines = lines
        .filter((l) => l.accountId && (parseAmountInput(l.debit) > 0 || parseAmountInput(l.credit) > 0))
        .map((l) => ({
          accountId: l.accountId, projectId: l.projectId || null, description: l.description || description,
          debit: parseAmountInput(l.debit), credit: parseAmountInput(l.credit),
          fiscalOverrideCategory: isInternal ? (l.fiscalOverrideCategory || null) : null,
        }));

      if (submitForPosting) {
        if (validLines.length < 2 || totals.debit <= 0) {
          setError(t.auditUx.jvEmptyLinesErr);
          showToast(t.auditUx.jvEmptyLinesErr, "error");
          return;
        }
        if (totals.diff !== 0) {
          setError(`${t.auditUx.jvUnbalancedErr} (${formatIdr(totals.diff)})`);
          showToast(t.auditUx.jvUnbalancedErr, "error");
          return;
        }
      }

      setError("");
      setSubmitting(true);
      try {
        await apiFetch(editing ? `/journals/${editing.id}` : "/journals", {
          method: editing ? "PUT" : "POST",
          companyId,
          body: JSON.stringify({ entryDate, referenceNo, description, submitForPosting, lines: validLines }),
        });
        if (!editing) localStorage.removeItem(draftKey);
        setRestoredFromCache(false);
        showToast(submitForPosting ? t.ux.toastSubmitted : t.ux.toastSavedDraft);
        onSaved();
        onClose();
      } catch (err) {
        setError(err instanceof Error ? err.message : "Error");
      } finally {
        setSubmitting(false);
      }
    },
    [submitting, lines, totals.debit, totals.diff, entryDate, referenceNo, description, isInternal, editing, companyId, draftKey, showToast, t.ux, t.auditUx, onSaved, onClose]
  );

  const handleDiscardDraft = () => {
    localStorage.removeItem(draftKey);
    setEntryDate(defaultDateForFiscalYear(fiscalYear));
    setReferenceNo("");
    setDescription("");
    setLines([newEmptyLine(1), newEmptyLine(2)]);
    setRestoredFromCache(false);
  };

  const handleFormKeyDown = (e: React.KeyboardEvent<HTMLFormElement>) => {
    if (isImeComposingKey(e)) return;
    if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === "s") { e.preventDefault(); void handleSave(false); }
    else if ((e.ctrlKey || e.metaKey) && e.key === "Enter") { e.preventDefault(); void handleSave(true); }
    else if (e.altKey && e.key.toLowerCase() === "n") { e.preventDefault(); setLines((p) => [...p, newEmptyLine(p.length + 1)]); }
    else if (e.altKey && e.key.toLowerCase() === "b") { e.preventDefault(); applyAutoBalance(); }
  };

  const handleLineEnter = (e: React.KeyboardEvent<HTMLInputElement>, idx: number) => {
    if (e.key !== "Enter" || e.ctrlKey || e.metaKey) return;
    e.preventDefault();
    if (!isImeComposingKey(e) && idx === lines.length - 1) setLines((p) => [...p, newEmptyLine(p.length + 1)]);
  };

  return (
    <ModalShell
      open={open}
      onClose={onClose}
      size="3xl"
      closeLabel={t.companies.cancel}
      title={editing ? `${t.journals.editJournal}: ${editing.journalNumber}` : t.journals.newJournal}
      bodyClassName="overflow-y-auto overflow-x-visible"
      footer={
        <div className="w-full flex flex-wrap items-center justify-between gap-2">
          <span className="text-[11px] text-[#64748b]">{t.ux.shortcutHint}</span>
          <div className="flex flex-wrap gap-2">
            <button type="button" onClick={onClose} className="h-9 px-3 rounded-md border border-[#cbd5e1] bg-white">{t.companies.cancel}</button>
            <button type="button" disabled={submitting} onClick={() => void handleSave(false)} className="h-9 px-3 rounded-md border border-[#1e3a8a] text-[#1e3a8a] bg-white font-semibold">{t.journals.saveDraft}</button>
            <button type="submit" form="jv-form" disabled={submitting} className="h-9 px-3 rounded-md bg-[#1e3a8a] hover:bg-[#172554] disabled:opacity-50 text-white font-semibold">{t.journals.submitPost}</button>
          </div>
        </div>
      }
    >
      <form id="jv-form" onKeyDown={handleFormKeyDown} onSubmit={(e) => { e.preventDefault(); void handleSave(true); }} className="space-y-3">
        {restoredFromCache && (
          <AlertBanner tone="info">
            <div className="flex flex-wrap items-center justify-between gap-2 w-full">
              <span>{t.journals.localDraftRestored}</span>
              <button type="button" onClick={handleDiscardDraft} className="px-2 py-0.5 rounded border border-[#bfdbfe] bg-white text-[11px] font-medium hover:bg-[#eff6ff]">{t.ux.discardDraft}</button>
            </div>
          </AlertBanner>
        )}
        {error && <AlertBanner tone="error">{error}</AlertBanner>}

        <div className="grid grid-cols-1 sm:grid-cols-4 gap-3">
          <div>
            <label htmlFor="jv-date" className="block font-medium text-[#334155] mb-1">{t.journals.date}</label>
            <input id="jv-date" type="date" required autoFocus value={entryDate} onChange={(e) => setEntryDate(e.target.value)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md font-mono-num" />
          </div>
          <div>
            <label htmlFor="jv-ref" className="block font-medium text-[#334155] mb-1">{t.journals.refNo}</label>
            <input id="jv-ref" type="text" autoCorrect="off" autoCapitalize="none" spellCheck={false} value={referenceNo} onChange={(e) => setReferenceNo(e.target.value)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md" />
          </div>
          <div className="sm:col-span-2">
            <label htmlFor="jv-desc" className="block font-medium text-[#334155] mb-1">{t.journals.description}</label>
            <input id="jv-desc" type="text" required value={description} onChange={(e) => setDescription(e.target.value)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md" />
          </div>
        </div>

        <JournalLinesGrid lines={lines} accounts={accounts} projects={projects} language={language} isInternal={isInternal} onLineEnter={handleLineEnter} onChangeLines={setLines} />

        <div className="flex flex-wrap items-center justify-between gap-3 pt-1">
          <div className="flex flex-wrap items-center gap-2">
            <button type="button" onClick={() => setLines((prev) => [...prev, newEmptyLine(prev.length + 1)])} className="inline-flex items-center gap-1 h-8 px-2.5 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] font-medium">
              <Plus className="w-3.5 h-3.5" aria-hidden="true" />
              <span>{t.journals.addLine}</span>
            </button>
            {totals.diff !== 0 && (
              <button type="button" onClick={applyAutoBalance} className="inline-flex items-center gap-1 h-8 px-2.5 rounded-md border border-[#1e3a8a] text-[#1e3a8a] bg-white hover:bg-[#eff6ff] font-medium">
                <Scale className="w-3.5 h-3.5" aria-hidden="true" />
                <span>{t.ux.balanceLineBtn}</span>
              </button>
            )}
          </div>
          <div className="flex flex-wrap items-center gap-4">
            <span>{t.journals.debit}: <strong className="font-mono-num">{formatIdr(totals.debit)}</strong></span>
            <span>{t.journals.credit}: <strong className="font-mono-num">{formatIdr(totals.credit)}</strong></span>
            <span className={totals.diff === 0 ? "text-[#0f766e] font-semibold" : "text-[#b91c1c] font-semibold"}>
              {t.openingBalances.difference}: <span className="font-mono-num">{formatIdr(totals.diff)}</span>
            </span>
          </div>
        </div>
      </form>
    </ModalShell>
  );
}
