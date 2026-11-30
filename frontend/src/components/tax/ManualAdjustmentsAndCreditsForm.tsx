"use client";

import React from "react";
import { Plus, RefreshCw, Save, Trash2 } from "lucide-react";
import { AmountInput } from "@/components/ui/AmountInput";
import { TaxIndukWaterfallTable, type LiveTaxPreview } from "@/components/tax/TaxSummaryWaterfallCard";
import { formatIdr, parseAmountInput } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type { CorporateTaxComputationDto, Language } from "@/types/accounting";

export interface ManualRowDraft {
  id: string;
  description: string;
  regulationRef: string;
  posInput: string;
  negInput: string;
}

interface Props {
  data: CorporateTaxComputationDto;
  live: LiveTaxPreview;
  language: Language;
  isInternal: boolean;
  saving: boolean;
  manualRows: ManualRowDraft[];
  c22: string;
  c23: string;
  c24: string;
  c25: string;
  notes: string;
  onAddManualRow: () => void;
  onChangeManualRow: (idx: number, patch: Partial<ManualRowDraft>) => void;
  onRemoveManualRow: (idx: number) => void;
  onChangeCredit: (key: "c22" | "c23" | "c24" | "c25", val: string) => void;
  onChangeNotes: (val: string) => void;
  onSyncFromLedger: () => void;
  onSubmit: (e: React.FormEvent) => void;
}

export function ManualAdjustmentsAndCreditsForm({
  data,
  live,
  language,
  isInternal,
  saving,
  manualRows,
  c22,
  c23,
  c24,
  c25,
  notes,
  onAddManualRow,
  onChangeManualRow,
  onRemoveManualRow,
  onChangeCredit,
  onChangeNotes,
  onSyncFromLedger,
  onSubmit,
}: Props) {
  const t = getDictionary(language);

  const handleAmtChange = (idx: number, side: "pos" | "neg", val: string) => {
    const row = manualRows[idx];
    const num = parseAmountInput(val);
    if (side === "pos") {
      const nextPos = val === "0" && parseAmountInput(row.negInput) > 0 ? "" : val;
      onChangeManualRow(idx, { posInput: nextPos, negInput: num > 0 ? "" : row.negInput });
    } else {
      const nextNeg = val === "0" && parseAmountInput(row.posInput) > 0 ? "" : val;
      onChangeManualRow(idx, { posInput: num > 0 ? "" : row.posInput, negInput: nextNeg });
    }
  };

  return (
    <form method="post" onSubmit={onSubmit} className="bg-white border border-[#e2e8f0] rounded-md p-4 space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 className="font-semibold text-[#0f172a]">{t.taxWorksheets.manualSection}</h2>
        {isInternal && (
          <button type="button" onClick={onAddManualRow} className="inline-flex items-center gap-1 h-8 px-2.5 rounded border border-[#cbd5e1] bg-white hover:bg-[#f8fafc] font-medium">
            <Plus className="w-3.5 h-3.5" aria-hidden="true" />
            <span>{t.taxWorksheets.addManualRow}</span>
          </button>
        )}
      </div>

      {manualRows.length > 0 && (
        <div className="space-y-2">
          <div className="hidden sm:grid sm:grid-cols-12 gap-2 text-[11px] font-medium text-[#475569] px-0.5">
            <div className="sm:col-span-5">{t.journals.description} *</div>
            <div className="sm:col-span-2">{t.masters.regRef}</div>
            <div className="sm:col-span-2 text-right">{t.taxWorksheets.posCorrection}</div>
            <div className="sm:col-span-2 text-right">{t.taxWorksheets.negCorrection}</div>
            <div className="sm:col-span-1"></div>
          </div>
          {manualRows.map((m, idx) => (
            <div key={m.id} className="grid grid-cols-1 sm:grid-cols-12 gap-2 items-center">
              <input
                id={`adj-desc-${idx}`}
                name={`adjDesc-${idx}`}
                disabled={!isInternal}
                aria-label={`${t.journals.description} ${idx + 1}`}
                placeholder={t.journals.description}
                value={m.description}
                onChange={(e) => onChangeManualRow(idx, { description: e.target.value })}
                className="sm:col-span-5 h-8 px-2 border border-[#cbd5e1] rounded"
              />
              <input
                name={`adjRef-${idx}`}
                disabled={!isInternal}
                aria-label={`${t.masters.regRef} ${idx + 1}`}
                placeholder="SE-27/PJ.22/1986"
                value={m.regulationRef}
                onChange={(e) => onChangeManualRow(idx, { regulationRef: e.target.value })}
                className="sm:col-span-2 h-8 px-2 border border-[#cbd5e1] rounded"
              />
              <AmountInput
                name={`adjPos-${idx}`}
                disabled={!isInternal}
                ariaLabel={`${t.polish.posShort} ${idx + 1}`}
                placeholder="0"
                value={m.posInput}
                onChange={(val) => handleAmtChange(idx, "pos", val)}
                className="sm:col-span-2 h-8 px-2 border border-[#cbd5e1] rounded text-right font-mono-num bg-white disabled:bg-[#f8fafc]"
              />
              <AmountInput
                name={`adjNeg-${idx}`}
                disabled={!isInternal}
                ariaLabel={`${t.polish.negShort} ${idx + 1}`}
                placeholder="0"
                value={m.negInput}
                onChange={(val) => handleAmtChange(idx, "neg", val)}
                className="sm:col-span-2 h-8 px-2 border border-[#cbd5e1] rounded text-right font-mono-num bg-white disabled:bg-[#f8fafc]"
              />
              {isInternal && (
                <button type="button" aria-label={t.journals.deleteBtn} onClick={() => onRemoveManualRow(idx)} className="sm:col-span-1 p-1 text-[#b91c1c] hover:bg-red-50 rounded justify-self-start">
                  <Trash2 className="w-3.5 h-3.5" aria-hidden="true" />
                </button>
              )}
            </div>
          ))}
        </div>
      )}

      <div className="pt-3 border-t border-[#e2e8f0] space-y-2.5">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <h3 className="font-semibold text-[#0f172a]">{t.taxWorksheets.creditsSection}</h3>
          {isInternal && (
            <button type="button" onClick={onSyncFromLedger} className="inline-flex items-center gap-1.5 h-7 px-2.5 rounded border border-[#cbd5e1] bg-[#f8fafc] hover:bg-[#f1f5f9] text-[#1e3a8a] text-[11px] font-medium">
              <RefreshCw className="w-3 h-3" aria-hidden="true" />
              <span>{t.masterUx.syncLedgerCreditsBtn}</span>
            </button>
          )}
        </div>
        <div className="grid grid-cols-2 sm:grid-cols-4 gap-3">
          <div>
            <label htmlFor="cr-22" className="block text-[#475569] mb-1">{t.polish.pph22Label}</label>
            <AmountInput id="cr-22" name="creditPph22" disabled={!isInternal} value={c22} onChange={(v) => onChangeCredit("c22", v)} className="w-full h-8 px-2 border border-[#cbd5e1] rounded text-right font-mono-num bg-white disabled:bg-[#f8fafc]" />
            <div className="text-[10px] text-[#64748b] mt-0.5 font-mono-num">{t.masterUx.ledgerHint}: {formatIdr(data.ledgerPrepaidPph22)}</div>
          </div>
          <div>
            <label htmlFor="cr-23" className="block text-[#475569] mb-1">{t.polish.pph23Label}</label>
            <AmountInput id="cr-23" name="creditPph23" disabled={!isInternal} value={c23} onChange={(v) => onChangeCredit("c23", v)} className="w-full h-8 px-2 border border-[#cbd5e1] rounded text-right font-mono-num bg-white disabled:bg-[#f8fafc]" />
            <div className="text-[10px] text-[#64748b] mt-0.5 font-mono-num">{t.masterUx.ledgerHint}: {formatIdr(data.ledgerPrepaidPph23)}</div>
          </div>
          <div>
            <label htmlFor="cr-24" className="block text-[#475569] mb-1">{t.polish.pph24Label}</label>
            <AmountInput id="cr-24" name="creditPph24" disabled={!isInternal} value={c24} onChange={(v) => onChangeCredit("c24", v)} className="w-full h-8 px-2 border border-[#cbd5e1] rounded text-right font-mono-num bg-white disabled:bg-[#f8fafc]" />
          </div>
          <div>
            <label htmlFor="cr-25" className="block text-[#475569] mb-1">{t.polish.pph25Label}</label>
            <AmountInput id="cr-25" name="creditPph25" disabled={!isInternal} value={c25} onChange={(v) => onChangeCredit("c25", v)} className="w-full h-8 px-2 border border-[#cbd5e1] rounded text-right font-mono-num bg-white disabled:bg-[#f8fafc]" />
            <div className="text-[10px] text-[#64748b] mt-0.5 font-mono-num">{t.masterUx.ledgerHint}: {formatIdr(data.ledgerPrepaidPph25)}</div>
            <div className="text-[10px] text-[#64748b]">{t.auditUx.selfInstallmentNote}</div>
          </div>
        </div>
      </div>

      <div>
        <label htmlFor="tw-notes" className="block text-[#475569] mb-1">{t.masterUx.notesLabel}</label>
        <input id="tw-notes" name="notes" disabled={!isInternal} value={notes} onChange={(e) => onChangeNotes(e.target.value)} className="w-full h-8 px-2.5 border border-[#cbd5e1] rounded bg-white disabled:bg-[#f8fafc]" />
      </div>

      <TaxIndukWaterfallTable data={data} live={live} language={language} />

      <div className="flex flex-wrap items-center justify-between gap-3 pt-1">
        <div className="text-[#334155] space-y-0.5">
          <div>
            {t.taxWorksheets.nextPph25}:{" "}
            <strong className="font-mono-num text-[#1e3a8a]">{formatIdr(live.estimatedNextYearMonthlyPph25)}</strong>
          </div>
          {data.appliedRegime !== "UmkmFinalPp55" && (
            <div className="text-[11px] text-[#64748b] font-mono-num">
              {t.auditUx.pph25FormulaPrefix} {formatIdr(live.corporateTaxPayable)} {t.auditUx.pph25CreditsSubPrefix} {formatIdr(Math.max(0, live.totalTaxCredits - parseAmountInput(c25)))}) / 12
            </div>
          )}
        </div>
        {isInternal && (
          <button type="submit" disabled={saving} className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white font-semibold disabled:opacity-50">
            <Save className="w-3.5 h-3.5" aria-hidden="true" />
            <span>{t.taxWorksheets.saveWorksheet}</span>
          </button>
        )}
      </div>
    </form>
  );
}
