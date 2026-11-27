"use client";

import React, { useState } from "react";
import { CheckCircle2, Printer, Trash2, XCircle } from "lucide-react";
import { DocumentPreviewModal } from "@/components/reports/DocumentPreviewModal";
import { ConfirmDialog } from "@/components/ui/ConfirmDialog";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { ModalShell } from "@/components/ui/ModalShell";
import { useToast } from "@/context/ToastContext";
import { apiFetch } from "@/lib/api";
import { formatIdr } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type { JournalEntryDto, JournalSourceType, Language } from "@/types/accounting";

interface Props {
  journal: JournalEntryDto | null;
  companyId: string;
  language: Language;
  isInternal: boolean;
  onClose: () => void;
  onUpdated: () => void;
}

const LOCKED_SOURCES: JournalSourceType[] = [
  "DepreciationAuto",
  "InventoryClosing",
  "OpeningBalance",
  "YearEndRollover",
];

export function JournalDetailDialog({ journal, companyId, language, isInternal, onClose, onUpdated }: Props) {
  const t = getDictionary(language);
  const { showToast } = useToast();
  const [note, setNote] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [confirmMode, setConfirmMode] = useState<"delete" | "reject" | null>(null);
  const [voucherOpen, setVoucherOpen] = useState(false);

  if (!journal) return null;

  const isSystemGenerated = LOCKED_SOURCES.includes(journal.sourceType);

  const runAction = async (
    path: string,
    method: "POST" | "DELETE",
    toastMsg: string,
    body?: object
  ) => {
    setBusy(true);
    setError("");
    try {
      await apiFetch(path, { method, companyId, body: body ? JSON.stringify(body) : undefined });
      setConfirmMode(null);
      showToast(toastMsg);
      onUpdated();
      onClose();
    } catch (err) {
      setConfirmMode(null);
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setBusy(false);
    }
  };

  return (
    <>
      <ModalShell
        open={Boolean(journal)}
        onClose={onClose}
        size="2xl"
        closeLabel={t.companies.cancel}
        title={
          <span>
            <span className="font-mono-num text-[#1e3a8a] mr-2">{journal.journalNumber}</span>
            {journal.description}
          </span>
        }
        headerActions={
          <button
            type="button"
            onClick={() => setVoucherOpen(true)}
            className="inline-flex items-center gap-1 h-7 px-2.5 rounded border border-[#1e3a8a] text-[#1e3a8a] bg-white hover:bg-[#eff6ff] text-[11px] font-semibold"
          >
            <Printer className="w-3.5 h-3.5" aria-hidden="true" />
            <span>{t.doc.printVoucherBtn}</span>
          </button>
        }
      >
        <div className="space-y-3">
          <div className="flex flex-wrap gap-4 bg-[#f8fafc] border border-[#e2e8f0] rounded-md p-2.5">
            <div><span className="text-[#475569] mr-1">{t.journals.date}:</span><strong className="font-mono-num">{journal.entryDate}</strong></div>
            <div><span className="text-[#475569] mr-1">{t.journals.refNo}:</span><strong>{journal.referenceNo}</strong></div>
            <div><span className="text-[#475569] mr-1">{t.journals.source}:</span><strong>{t.journals.sources[journal.sourceType]}</strong></div>
            <div><span className="text-[#475569] mr-1">{t.journals.createdBy}:</span><strong>{journal.createdByName}</strong></div>
            <div><span className="text-[#475569] mr-1">{t.journals.status}:</span><strong>{t.journals.statuses[journal.status]}</strong></div>
          </div>

          {isSystemGenerated && <AlertBanner tone="info">{t.ux.systemJournalLocked}</AlertBanner>}
          {journal.reviewNote && <AlertBanner tone="warning">{journal.reviewNote}</AlertBanner>}
          {error && <AlertBanner tone="error">{error}</AlertBanner>}

          <div className="table-wrapper">
            <table className="fin-table">
              <thead>
                <tr>
                  <th scope="col">{t.coa.code}</th>
                  <th scope="col">{t.journals.lineAccount}</th>
                  <th scope="col">{t.journals.lineProject}</th>
                  <th scope="col">{t.journals.lineDesc}</th>
                  <th scope="col" className="text-right">{t.journals.debit}</th>
                  <th scope="col" className="text-right">{t.journals.credit}</th>
                </tr>
              </thead>
              <tbody>
                {journal.lines.map((l) => (
                  <tr key={l.id}>
                    <td className="font-mono-num font-semibold text-[#1e3a8a]">{l.accountCode}</td>
                    <td>{language === "zh" ? l.accountNameZh : l.accountNameId}</td>
                    <td className="font-mono-num text-[#475569]">{l.projectCode ?? "-"}</td>
                    <td>{l.description}</td>
                    <td className="text-right font-mono-num">{l.debit > 0 ? formatIdr(l.debit) : "-"}</td>
                    <td className="text-right font-mono-num">{l.credit > 0 ? formatIdr(l.credit) : "-"}</td>
                  </tr>
                ))}
                <tr className="bg-[#f1f5f9] font-semibold">
                  <td colSpan={4}>{t.openingBalances.totalDebit} / {t.openingBalances.totalCredit}</td>
                  <td className="text-right font-mono-num">{formatIdr(journal.totalDebit)}</td>
                  <td className="text-right font-mono-num">{formatIdr(journal.totalCredit)}</td>
                </tr>
              </tbody>
            </table>
          </div>

          {isInternal && journal.status === "PendingReview" && (
            <div className="pt-2 border-t border-[#e2e8f0] space-y-2">
              <label htmlFor="review-note-input" className="sr-only">{t.journals.reviewNotePlaceholder}</label>
              <input id="review-note-input" type="text" value={note} onChange={(e) => setNote(e.target.value)} placeholder={t.journals.reviewNotePlaceholder} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
              <div className="flex flex-wrap justify-between gap-2">
                {!isSystemGenerated ? (
                  <button type="button" disabled={busy} onClick={() => setConfirmMode("delete")} className="inline-flex items-center gap-1 h-8 px-2.5 rounded-md border border-red-300 text-[#b91c1c] bg-white hover:bg-red-50">
                    <Trash2 className="w-3.5 h-3.5" aria-hidden="true" />
                    <span>{t.journals.deleteBtn}</span>
                  </button>
                ) : (
                  <span />
                )}
                <div className="flex gap-2">
                  <button type="button" disabled={busy} onClick={() => setConfirmMode("reject")} className="inline-flex items-center gap-1 h-8 px-3 rounded-md border border-[#b91c1c] text-[#b91c1c] bg-white hover:bg-red-50 font-semibold">
                    <XCircle className="w-3.5 h-3.5" aria-hidden="true" />
                    <span>{t.journals.rejectBtn}</span>
                  </button>
                  <button type="button" disabled={busy} onClick={() => void runAction(`/journals/${journal.id}/approve`, "POST", t.ux.toastApproved, { reviewNote: note })} className="inline-flex items-center gap-1 h-8 px-3 rounded-md bg-[#0f766e] text-white font-semibold">
                    <CheckCircle2 className="w-3.5 h-3.5" aria-hidden="true" />
                    <span>{t.journals.approveBtn}</span>
                  </button>
                </div>
              </div>
            </div>
          )}

          {isInternal && journal.status !== "PendingReview" && !isSystemGenerated && (
            <div className="pt-2 border-t border-[#e2e8f0] flex justify-end">
              <button type="button" disabled={busy} onClick={() => setConfirmMode("delete")} className="inline-flex items-center gap-1 h-8 px-2.5 rounded-md border border-red-300 text-[#b91c1c] bg-white hover:bg-red-50">
                <Trash2 className="w-3.5 h-3.5" aria-hidden="true" />
                <span>{t.journals.deleteBtn}</span>
              </button>
            </div>
          )}
        </div>
      </ModalShell>

      <DocumentPreviewModal
        open={voucherOpen}
        companyId={companyId}
        pdfPath={`/exports/journal-voucher/pdf?journalId=${journal.id}&year=${journal.year}&lang=${language}`}
        fileName={`${journal.journalNumber}.pdf`}
        title={`${t.doc.printVoucherBtn} - ${journal.journalNumber}`}
        language={language}
        onClose={() => setVoucherOpen(false)}
      />

      <ConfirmDialog
        open={confirmMode !== null}
        title={confirmMode === "delete" ? t.ux.confirmDeleteTitle : t.ux.confirmRejectTitle}
        message={confirmMode === "delete" ? t.ux.confirmDeleteMsg : t.ux.confirmRejectMsg}
        confirmLabel={t.ux.confirmProceed}
        cancelLabel={t.companies.cancel}
        busy={busy}
        onCancel={() => setConfirmMode(null)}
        onConfirm={() => {
          if (confirmMode === "delete") void runAction(`/journals/${journal.id}`, "DELETE", t.ux.toastDeleted);
          else if (confirmMode === "reject") void runAction(`/journals/${journal.id}/reject`, "POST", t.ux.toastRejected, { reviewNote: note });
        }}
      />
    </>
  );
}
