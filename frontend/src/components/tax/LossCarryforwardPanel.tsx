"use client";

import React, { useState } from "react";
import { Pencil, Plus, Save, Trash2, X } from "lucide-react";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { AmountInput } from "@/components/ui/AmountInput";
import { ConfirmDialog } from "@/components/ui/ConfirmDialog";
import { useToast } from "@/context/ToastContext";
import { apiFetch } from "@/lib/api";
import { formatIdr, numberToIdrInput, parseAmountInput } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type { Language, TaxLossCarryforwardDto } from "@/types/accounting";

interface Props {
  companyId: string;
  language: Language;
  isInternal: boolean;
  items: TaxLossCarryforwardDto[];
  onChanged: () => void;
}

export function LossCarryforwardPanel({ companyId, language, isInternal, items, onChanged }: Props) {
  const t = getDictionary(language);
  const { showToast } = useToast();
  const [editingId, setEditingId] = useState<string | null>(null);
  const [lossYear, setLossYear] = useState("2025");
  const [initialLoss, setInitialLoss] = useState("");
  const [usedPrior, setUsedPrior] = useState("0");
  const [notes, setNotes] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const [pendingDelete, setPendingDelete] = useState<TaxLossCarryforwardDto | null>(null);

  const resetForm = () => {
    setEditingId(null);
    setLossYear("2025");
    setInitialLoss("");
    setUsedPrior("0");
    setNotes("");
    setError("");
  };

  const startEdit = (item: TaxLossCarryforwardDto) => {
    setEditingId(item.id);
    setLossYear(String(item.lossYear));
    setInitialLoss(numberToIdrInput(item.initialLossAmount));
    setUsedPrior(numberToIdrInput(item.usedAmountPriorYears));
    setNotes(item.notes ?? "");
    setError("");
  };

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    setError("");
    setBusy(true);
    try {
      const path = editingId ? `/tax-worksheets/loss-carryforwards/${editingId}` : "/tax-worksheets/loss-carryforwards";
      await apiFetch(path, {
        method: editingId ? "PUT" : "POST",
        companyId,
        body: JSON.stringify({
          lossYear: Number(lossYear),
          initialLossAmount: parseAmountInput(initialLoss),
          usedAmountPriorYears: parseAmountInput(usedPrior),
          notes,
        }),
      });
      resetForm();
      showToast(t.crud.toastLossSaved, "success");
      onChanged();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setBusy(false);
    }
  };

  const executeDelete = async () => {
    if (!pendingDelete) return;
    setBusy(true);
    setError("");
    try {
      await apiFetch(`/tax-worksheets/loss-carryforwards/${pendingDelete.id}`, { method: "DELETE", companyId });
      if (editingId === pendingDelete.id) resetForm();
      setPendingDelete(null);
      showToast(t.crud.toastLossDeleted, "success");
      onChanged();
    } catch (err) {
      setPendingDelete(null);
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="space-y-4 text-xs">
      {isInternal && (
        <form onSubmit={handleSave} className="bg-white border border-[#e2e8f0] rounded-md p-3 grid grid-cols-1 sm:grid-cols-5 gap-3 items-end">
          <div>
            <label htmlFor="lc-year" className="block font-medium mb-1">{t.taxWorksheets.lossYear}</label>
            <input id="lc-year" type="number" min={2018} max={2040} required value={lossYear} onChange={(e) => setLossYear(e.target.value)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md font-mono-num" />
          </div>
          <div>
            <label htmlFor="lc-init" className="block font-medium mb-1">{t.taxWorksheets.initialLoss}</label>
            <AmountInput id="lc-init" required value={initialLoss} onChange={setInitialLoss} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md text-right font-mono-num bg-white" />
          </div>
          <div>
            <label htmlFor="lc-used" className="block font-medium mb-1">{t.taxWorksheets.usedPrior}</label>
            <AmountInput id="lc-used" value={usedPrior} onChange={setUsedPrior} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md text-right font-mono-num bg-white" />
          </div>
          <div>
            <label htmlFor="lc-note" className="block font-medium mb-1">{t.masters.notes}</label>
            <input id="lc-note" type="text" value={notes} onChange={(e) => setNotes(e.target.value)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md" />
          </div>
          <div className="flex gap-1.5">
            <button type="submit" disabled={busy} className="flex-1 inline-flex items-center justify-center gap-1 h-9 px-3 rounded-md bg-[#1e3a8a] text-white font-semibold disabled:opacity-50">
              {editingId ? <Save className="w-3.5 h-3.5" aria-hidden="true" /> : <Plus className="w-3.5 h-3.5" aria-hidden="true" />}
              <span>{editingId ? t.crud.editLossBtn : t.taxWorksheets.addLossBtn}</span>
            </button>
            {editingId && (
              <button type="button" aria-label={t.crud.cancelEditBtn} onClick={resetForm} className="h-9 px-2.5 rounded-md border border-[#cbd5e1] bg-white text-[#334155]">
                <X className="w-3.5 h-3.5" aria-hidden="true" />
              </button>
            )}
          </div>
        </form>
      )}

      {error && <AlertBanner tone="error">{error}</AlertBanner>}

      <div className="table-wrapper">
        <table className="fin-table">
          <thead>
            <tr>
              <th scope="col">{t.taxWorksheets.lossYear}</th>
              <th scope="col">{t.taxWorksheets.expiresYear}</th>
              <th scope="col" className="text-right">{t.taxWorksheets.initialLoss}</th>
              <th scope="col" className="text-right">{t.taxWorksheets.usedPrior}</th>
              <th scope="col" className="text-right">{t.taxWorksheets.remainingLoss}</th>
              <th scope="col">{t.masters.notes}</th>
              {isInternal && <th scope="col">{t.periods.action}</th>}
            </tr>
          </thead>
          <tbody>
            {items.map((l) => (
              <tr key={l.id} className={editingId === l.id ? "bg-[#eff6ff]" : undefined}>
                <td className="font-mono-num font-semibold text-[#1e3a8a]">{l.lossYear}</td>
                <td className="font-mono-num">{l.expiresInYear}</td>
                <td className="text-right font-mono-num">{formatIdr(l.initialLossAmount)}</td>
                <td className="text-right font-mono-num">{formatIdr(l.usedAmountPriorYears)}</td>
                <td className="text-right font-mono-num font-semibold text-[#0f766e]">{formatIdr(l.remainingAvailable)}</td>
                <td>{l.notes ?? "-"}</td>
                {isInternal && (
                  <td>
                    <div className="flex items-center gap-1">
                      <button type="button" aria-label={`${t.ux.editBtn} ${l.lossYear}`} onClick={() => startEdit(l)} className="p-1 text-[#1e3a8a] hover:bg-[#eff6ff] rounded">
                        <Pencil className="w-3.5 h-3.5" aria-hidden="true" />
                      </button>
                      <button type="button" aria-label={`${t.journals.deleteBtn} ${l.lossYear}`} onClick={() => setPendingDelete(l)} className="p-1 text-[#b91c1c] hover:bg-red-50 rounded">
                        <Trash2 className="w-3.5 h-3.5" aria-hidden="true" />
                      </button>
                    </div>
                  </td>
                )}
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <ConfirmDialog
        open={pendingDelete !== null}
        title={t.crud.confirmDeleteLossTitle}
        message={pendingDelete ? `${pendingDelete.lossYear} (Rp ${formatIdr(pendingDelete.initialLossAmount)}). ${t.crud.confirmDeleteLossMsg}` : t.crud.confirmDeleteLossMsg}
        confirmLabel={t.ux.confirmProceed}
        cancelLabel={t.companies.cancel}
        busy={busy}
        onCancel={() => setPendingDelete(null)}
        onConfirm={() => void executeDelete()}
      />
    </div>
  );
}
