"use client";

import React, { useState } from "react";
import { Plus } from "lucide-react";
import { ModalShell } from "@/components/ui/ModalShell";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { apiFetch } from "@/lib/api";
import { getDictionary } from "@/i18n";
import type { Language } from "@/types/accounting";

interface Props {
  language: Language;
  onCreated: () => Promise<void>;
}

export function AddTaxRuleDialog({ language, onCreated }: Props) {
  const t = getDictionary(language);
  const [open, setOpen] = useState(false);

  const [ruleCode, setRuleCode] = useState("PPH_BADAN_UMUM");
  const [nameId, setNameId] = useState("");
  const [nameZh, setNameZh] = useState("");
  const [regulationRef, setRegulationRef] = useState("");
  const [effectiveFrom, setEffectiveFrom] = useState("2027-01-01");
  const [standardRatePercent, setStandardRatePercent] = useState("22");
  const [dppNum, setDppNum] = useState("1");
  const [dppDen, setDppDen] = useState("1");
  const [notes, setNotes] = useState("");
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError("");
    try {
      await apiFetch("/masters/tax-regulations", {
        method: "POST",
        body: JSON.stringify({
          ruleCode,
          nameId,
          nameZh: nameZh || nameId,
          regulationRef,
          effectiveFrom,
          effectiveTo: null,
          standardRatePercent: Number(standardRatePercent),
          smallTurnoverLimit: null,
          facilityTurnoverCap: null,
          facilityDiscountPercent: null,
          dppFactorNumerator: Number(dppNum) || 1,
          dppFactorDenominator: Number(dppDen) || 1,
          pkpRoundingUnit: 1000,
          notes: notes.trim() || null,
          brackets: null,
        }),
      });
      await onCreated();
      setNameId("");
      setNameZh("");
      setRegulationRef("");
      setNotes("");
      setOpen(false);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setSaving(false);
    }
  };

  return (
    <>
      <button
        type="button"
        onClick={() => {
          setError("");
          setOpen(true);
        }}
        className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white text-xs font-semibold"
      >
        <Plus className="w-4 h-4" aria-hidden="true" />
        <span>{t.masters.addRule}</span>
      </button>

      <ModalShell
        open={open}
        onClose={() => setOpen(false)}
        size="lg"
        closeLabel={t.companies.cancel}
        title={t.masters.addRule}
        footer={
          <>
            <button type="button" onClick={() => setOpen(false)} className="h-9 px-3 rounded-md border border-[#cbd5e1] text-[#334155]">
              {t.companies.cancel}
            </button>
            <button type="submit" form="add-tax-rule-form" disabled={saving} className="h-9 px-4 rounded-md bg-[#1e3a8a] text-white font-semibold">
              {t.companies.saveCompany}
            </button>
          </>
        }
      >
        <form id="add-tax-rule-form" onSubmit={handleSubmit} className="space-y-3">
          {error && <AlertBanner tone="error">{error}</AlertBanner>}

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label htmlFor="tr-code" className="block font-medium text-[#334155] mb-1">{t.masters.ruleCode} *</label>
              <input id="tr-code" required autoCorrect="off" autoCapitalize="none" spellCheck={false} value={ruleCode} onChange={(e) => setRuleCode(e.target.value.toUpperCase())} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
            </div>
            <div>
              <label htmlFor="tr-eff" className="block font-medium text-[#334155] mb-1">{t.masters.effectiveFrom} *</label>
              <input id="tr-eff" type="date" required value={effectiveFrom} onChange={(e) => setEffectiveFrom(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label htmlFor="tr-name-id" className="block font-medium text-[#334155] mb-1">{t.masters.ruleName} (ID) *</label>
              <input id="tr-name-id" required value={nameId} onChange={(e) => setNameId(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
            </div>
            <div>
              <label htmlFor="tr-name-zh" className="block font-medium text-[#334155] mb-1">{t.masters.ruleName} (中文)</label>
              <input id="tr-name-zh" value={nameZh} onChange={(e) => setNameZh(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
            </div>
          </div>

          <div>
            <label htmlFor="tr-ref" className="block font-medium text-[#334155] mb-1">{t.masters.regRef} *</label>
            <input id="tr-ref" required value={regulationRef} onChange={(e) => setRegulationRef(e.target.value)} placeholder="PMK No. ..." className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <div>
              <label htmlFor="tr-rate" className="block font-medium text-[#334155] mb-1">{t.masters.rate} *</label>
              <input id="tr-rate" type="number" step="0.01" required value={standardRatePercent} onChange={(e) => setStandardRatePercent(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
            </div>
            <div>
              <label htmlFor="tr-dpp-n" className="block font-medium text-[#334155] mb-1">DPP Pembilang</label>
              <input id="tr-dpp-n" type="number" min={1} value={dppNum} onChange={(e) => setDppNum(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
            </div>
            <div>
              <label htmlFor="tr-dpp-d" className="block font-medium text-[#334155] mb-1">DPP Penyebut</label>
              <input id="tr-dpp-d" type="number" min={1} value={dppDen} onChange={(e) => setDppDen(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
            </div>
          </div>

          <div>
            <label htmlFor="tr-notes" className="block font-medium text-[#334155] mb-1">{t.masters.notes}</label>
            <input id="tr-notes" value={notes} onChange={(e) => setNotes(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
          </div>
        </form>
      </ModalShell>
    </>
  );
}
