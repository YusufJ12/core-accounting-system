"use client";

import React, { useState } from "react";
import { Plus, Trash2 } from "lucide-react";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { apiFetch } from "@/lib/api";
import { formatIdr, parseAmountInput } from "@/lib/format";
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
  const [lossYear, setLossYear] = useState("2025");
  const [initialLoss, setInitialLoss] = useState("");
  const [usedPrior, setUsedPrior] = useState("0");
  const [notes, setNotes] = useState("");
  const [error, setError] = useState("");

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    setError("");
    try {
      await apiFetch("/tax-worksheets/loss-carryforwards", {
        method: "POST",
        companyId,
        body: JSON.stringify({
          lossYear: Number(lossYear),
          initialLossAmount: parseAmountInput(initialLoss),
          usedAmountPriorYears: parseAmountInput(usedPrior),
          notes,
        }),
      });
      setInitialLoss("");
      setUsedPrior("0");
      setNotes("");
      onChanged();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    }
  };

  const handleDelete = async (id: string) => {
    await apiFetch(`/tax-worksheets/loss-carryforwards/${id}`, { method: "DELETE", companyId });
    onChanged();
  };

  return (
    <div className="space-y-4 text-xs">
      {isInternal && (
        <form onSubmit={handleSave} className="bg-white border border-[#e2e8f0] rounded-md p-3 grid grid-cols-1 sm:grid-cols-5 gap-3 items-end">
          <div>
            <label htmlFor="lc-year" className="block font-medium mb-1">{t.taxWorksheets.lossYear}</label>
            <input id="lc-year" type="number" min={2018} max={2030} required value={lossYear} onChange={(e) => setLossYear(e.target.value)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md font-mono-num" />
          </div>
          <div>
            <label htmlFor="lc-init" className="block font-medium mb-1">{t.taxWorksheets.initialLoss}</label>
            <input id="lc-init" type="text" inputMode="decimal" required value={initialLoss} onChange={(e) => setInitialLoss(e.target.value)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md text-right font-mono-num" />
          </div>
          <div>
            <label htmlFor="lc-used" className="block font-medium mb-1">{t.taxWorksheets.usedPrior}</label>
            <input id="lc-used" type="text" inputMode="decimal" value={usedPrior} onChange={(e) => setUsedPrior(e.target.value)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md text-right font-mono-num" />
          </div>
          <div>
            <label htmlFor="lc-note" className="block font-medium mb-1">{t.masters.notes}</label>
            <input id="lc-note" type="text" value={notes} onChange={(e) => setNotes(e.target.value)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md" />
          </div>
          <button type="submit" className="inline-flex items-center justify-center gap-1 h-9 px-3 rounded-md bg-[#1e3a8a] text-white font-semibold">
            <Plus className="w-3.5 h-3.5" aria-hidden="true" />
            <span>{t.taxWorksheets.addLossBtn}</span>
          </button>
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
              <tr key={l.id}>
                <td className="font-mono-num font-semibold text-[#1e3a8a]">{l.lossYear}</td>
                <td className="font-mono-num">{l.expiresInYear}</td>
                <td className="text-right font-mono-num">{formatIdr(l.initialLossAmount)}</td>
                <td className="text-right font-mono-num">{formatIdr(l.usedAmountPriorYears)}</td>
                <td className="text-right font-mono-num font-semibold text-[#0f766e]">{formatIdr(l.remainingAvailable)}</td>
                <td>{l.notes ?? "-"}</td>
                {isInternal && (
                  <td>
                    <button type="button" aria-label={t.journals.deleteBtn} onClick={() => void handleDelete(l.id)} className="p-1 text-[#b91c1c]">
                      <Trash2 className="w-3.5 h-3.5" aria-hidden="true" />
                    </button>
                  </td>
                )}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
