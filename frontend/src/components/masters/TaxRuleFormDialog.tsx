"use client";

import React, { useState } from "react";
import { ModalShell } from "@/components/ui/ModalShell";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { AmountInput } from "@/components/ui/AmountInput";
import { apiFetch } from "@/lib/api";
import { numberToIdrInput, parseAmountInput } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type { Language, TaxRegulationDto } from "@/types/accounting";

interface Props {
  open: boolean;
  initial: TaxRegulationDto | null;
  language: Language;
  onClose: () => void;
  onSaved: () => Promise<void>;
}

/** Modal form to create a new effective-dated tax rule version or edit an existing one. */
export function TaxRuleFormDialog({ open, initial, language, onClose, onSaved }: Props) {
  const t = getDictionary(language);
  const isEdit = Boolean(initial);

  const [ruleCode, setRuleCode] = useState(initial?.ruleCode ?? "PPH_BADAN_UMUM");
  const [nameId, setNameId] = useState(initial?.nameId ?? "");
  const [nameZh, setNameZh] = useState(initial?.nameZh ?? "");
  const [regulationRef, setRegulationRef] = useState(initial?.regulationRef ?? "");
  const [effectiveFrom, setEffectiveFrom] = useState(initial?.effectiveFrom ?? "2027-01-01");
  const [effectiveTo, setEffectiveTo] = useState(initial?.effectiveTo ?? "");
  const [rate, setRate] = useState(initial ? String(initial.standardRatePercent) : "22");
  const [dppNum, setDppNum] = useState(initial ? String(initial.dppFactorNumerator) : "1");
  const [dppDen, setDppDen] = useState(initial ? String(initial.dppFactorDenominator) : "1");
  const [smallLimit, setSmallLimit] = useState(initial?.smallTurnoverLimit ? numberToIdrInput(initial.smallTurnoverLimit) : "");
  const [facCap, setFacCap] = useState(initial?.facilityTurnoverCap ? numberToIdrInput(initial.facilityTurnoverCap) : "");
  const [facDisc, setFacDisc] = useState(initial?.facilityDiscountPercent ? String(initial.facilityDiscountPercent) : "");
  const [notes, setNotes] = useState(initial?.notes ?? "");
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError("");
    const parsedSmall = parseAmountInput(smallLimit);
    const parsedCap = parseAmountInput(facCap);
    const body = {
      ...(isEdit ? {} : { ruleCode: ruleCode.trim().toUpperCase(), brackets: null }),
      nameId: nameId.trim(),
      nameZh: nameZh.trim() || nameId.trim(),
      regulationRef: regulationRef.trim(),
      effectiveFrom,
      effectiveTo: effectiveTo.trim() || null,
      standardRatePercent: Number(rate) || 0,
      smallTurnoverLimit: parsedSmall > 0 ? parsedSmall : null,
      facilityTurnoverCap: parsedCap > 0 ? parsedCap : null,
      facilityDiscountPercent: facDisc.trim() ? Number(facDisc) : null,
      dppFactorNumerator: Number(dppNum) || 1,
      dppFactorDenominator: Number(dppDen) || 1,
      pkpRoundingUnit: initial?.pkpRoundingUnit ?? 1000,
      notes: notes.trim() || null,
    };
    try {
      await apiFetch(isEdit ? `/masters/tax-regulations/${initial!.id}` : "/masters/tax-regulations", {
        method: isEdit ? "PUT" : "POST",
        body: JSON.stringify(body),
      });
      await onSaved();
      onClose();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setSaving(false);
    }
  };

  return (
    <ModalShell
      open={open}
      onClose={onClose}
      size="lg"
      closeLabel={t.companies.cancel}
      title={isEdit ? t.masterUx.editTaxRule : t.masters.addRule}
      footer={
        <>
          <button type="button" onClick={onClose} className="h-9 px-3 rounded-md border border-[#cbd5e1] text-[#334155]">
            {t.companies.cancel}
          </button>
          <button type="submit" form="tax-rule-form" disabled={saving} className="h-9 px-4 rounded-md bg-[#1e3a8a] text-white font-semibold disabled:opacity-50">
            {t.polish.saveBtn}
          </button>
        </>
      }
    >
      <form id="tax-rule-form" method="post" onSubmit={handleSubmit} className="space-y-3">
        {error && <AlertBanner tone="error">{error}</AlertBanner>}

        <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
          <div>
            <label htmlFor="tr-code" className="block font-medium text-[#334155] mb-1">{t.masters.ruleCode} *</label>
            <input id="tr-code" name="ruleCode" required disabled={isEdit} autoCorrect="off" autoCapitalize="none" spellCheck={false} value={ruleCode} onChange={(e) => setRuleCode(e.target.value.toUpperCase())} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num disabled:bg-[#f8fafc]" />
          </div>
          <div>
            <label htmlFor="tr-eff-from" className="block font-medium text-[#334155] mb-1">{t.masters.effectiveFrom} *</label>
            <input id="tr-eff-from" name="effectiveFrom" type="date" required value={effectiveFrom} onChange={(e) => setEffectiveFrom(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
          </div>
          <div>
            <label htmlFor="tr-eff-to" className="block font-medium text-[#334155] mb-1">{t.masters.effectiveTo}</label>
            <input id="tr-eff-to" name="effectiveTo" type="date" value={effectiveTo} onChange={(e) => setEffectiveTo(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
          </div>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label htmlFor="tr-name-id" className="block font-medium text-[#334155] mb-1">{t.masters.ruleName} (ID) *</label>
            <input id="tr-name-id" name="nameId" required value={nameId} onChange={(e) => setNameId(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
          </div>
          <div>
            <label htmlFor="tr-name-zh" className="block font-medium text-[#334155] mb-1">{t.masters.ruleName} (中文)</label>
            <input id="tr-name-zh" name="nameZh" value={nameZh} onChange={(e) => setNameZh(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
          </div>
        </div>

        <div>
          <label htmlFor="tr-ref" className="block font-medium text-[#334155] mb-1">{t.masters.regRef} *</label>
          <input id="tr-ref" name="regulationRef" required value={regulationRef} onChange={(e) => setRegulationRef(e.target.value)} placeholder="UU / PMK No. ..." className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
          <div>
            <label htmlFor="tr-rate" className="block font-medium text-[#334155] mb-1">{t.masters.rate} *</label>
            <input id="tr-rate" name="rate" type="number" step="0.01" required value={rate} onChange={(e) => setRate(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
          </div>
          <div>
            <label htmlFor="tr-dpp-n" className="block font-medium text-[#334155] mb-1">{t.polish.dppNumerator}</label>
            <input id="tr-dpp-n" name="dppNum" type="number" min={1} value={dppNum} onChange={(e) => setDppNum(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
          </div>
          <div>
            <label htmlFor="tr-dpp-d" className="block font-medium text-[#334155] mb-1">{t.polish.dppDenominator}</label>
            <input id="tr-dpp-d" name="dppDen" type="number" min={1} value={dppDen} onChange={(e) => setDppDen(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
          </div>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
          <div>
            <label htmlFor="tr-small" className="block font-medium text-[#334155] mb-1">{t.masterUx.smallTurnoverLimit}</label>
            <AmountInput id="tr-small" name="smallLimit" value={smallLimit} onChange={setSmallLimit} placeholder="4.800.000.000" className="w-full h-9 px-2.5 text-right font-mono-num border border-[#cbd5e1] rounded-md bg-white" />
          </div>
          <div>
            <label htmlFor="tr-cap" className="block font-medium text-[#334155] mb-1">{t.masterUx.facilityCap}</label>
            <AmountInput id="tr-cap" name="facCap" value={facCap} onChange={setFacCap} placeholder="50.000.000.000" className="w-full h-9 px-2.5 text-right font-mono-num border border-[#cbd5e1] rounded-md bg-white" />
          </div>
          <div>
            <label htmlFor="tr-disc" className="block font-medium text-[#334155] mb-1">{t.masterUx.facilityDiscount}</label>
            <input id="tr-disc" name="facDisc" type="number" step="0.01" value={facDisc} onChange={(e) => setFacDisc(e.target.value)} placeholder="50" className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
          </div>
        </div>

        <div>
          <label htmlFor="tr-notes" className="block font-medium text-[#334155] mb-1">{t.masters.notes}</label>
          <input id="tr-notes" name="notes" value={notes} onChange={(e) => setNotes(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
        </div>
      </form>
    </ModalShell>
  );
}
