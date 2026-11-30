"use client";

import React, { useState } from "react";
import { ModalShell } from "@/components/ui/ModalShell";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { apiFetch } from "@/lib/api";
import { getDictionary } from "@/i18n";
import type { DepreciationAssetKind, FiscalDepreciationGroupDto, Language } from "@/types/accounting";

const STD_CODES = new Set(["KEL_1", "KEL_2", "KEL_3", "KEL_4", "BGN_PERM", "BGN_NON", "AMORT_1", "AMORT_2"]);
const KINDS: DepreciationAssetKind[] = ["TangibleNonBuilding", "Building", "Intangible"];

interface Props {
  open: boolean;
  initial: FiscalDepreciationGroupDto | null;
  language: Language;
  onClose: () => void;
  onSaved: () => Promise<void>;
}

/** Modal form to create or edit a fiscal depreciation group (PMK 72/2023). */
export function DepreciationGroupDialog({ open, initial, language, onClose, onSaved }: Props) {
  const t = getDictionary(language);
  const isEdit = Boolean(initial);
  const lockStructure = isEdit && STD_CODES.has(initial!.code);

  const [code, setCode] = useState(initial?.code ?? "");
  const [nameId, setNameId] = useState(initial?.nameId ?? "");
  const [nameZh, setNameZh] = useState(initial?.nameZh ?? "");
  const [assetKind, setAssetKind] = useState<DepreciationAssetKind>(initial?.assetKind ?? "TangibleNonBuilding");
  const [usefulLifeYears, setUsefulLifeYears] = useState(initial ? String(initial.usefulLifeYears) : "5");
  const [slRate, setSlRate] = useState(initial ? String(initial.straightLineRatePercent) : "20");
  const [dbRate, setDbRate] = useState(initial?.decliningBalanceRatePercent ? String(initial.decliningBalanceRatePercent) : "40");
  const [effectiveFrom, setEffectiveFrom] = useState(initial?.effectiveFrom ?? "2023-01-01");
  const [effectiveTo, setEffectiveTo] = useState(initial?.effectiveTo ?? "");
  const [regulationRef, setRegulationRef] = useState(initial?.regulationRef ?? "PMK No. 72 Tahun 2023");
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);

  const handleLifeChange = (val: string) => {
    setUsefulLifeYears(val);
    const n = Number(val);
    if (!lockStructure && Number.isFinite(n) && n >= 1 && n <= 50) {
      setSlRate((100 / n).toFixed(2).replace(/\.00$/, ""));
      setDbRate(assetKind === "Building" ? "" : (200 / n).toFixed(2).replace(/\.00$/, ""));
    }
  };

  const handleKindChange = (kind: DepreciationAssetKind) => {
    setAssetKind(kind);
    if (kind === "Building") {
      setDbRate("");
    } else if (!dbRate) {
      const n = Number(usefulLifeYears);
      if (Number.isFinite(n) && n >= 1) setDbRate((200 / n).toFixed(2).replace(/\.00$/, ""));
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError("");
    try {
      await apiFetch(isEdit ? `/masters/depreciation-groups/${initial!.id}` : "/masters/depreciation-groups", {
        method: isEdit ? "PUT" : "POST",
        body: JSON.stringify({
          code: code.trim().toUpperCase(),
          nameId: nameId.trim(),
          nameZh: nameZh.trim() || nameId.trim(),
          assetKind,
          usefulLifeYears: Number(usefulLifeYears) || 4,
          straightLineRatePercent: slRate.trim() ? Number(slRate) : null,
          decliningBalanceRatePercent: assetKind === "Building" || !dbRate.trim() ? null : Number(dbRate),
          effectiveFrom,
          effectiveTo: effectiveTo.trim() || null,
          regulationRef: regulationRef.trim(),
        }),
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
      title={isEdit ? t.masterUx.editDepGroup : t.masterUx.addDepGroup}
      footer={
        <>
          <button type="button" onClick={onClose} className="h-9 px-3 rounded-md border border-[#cbd5e1] text-[#334155]">
            {t.companies.cancel}
          </button>
          <button type="submit" form="dep-group-form" disabled={saving} className="h-9 px-4 rounded-md bg-[#1e3a8a] text-white font-semibold disabled:opacity-50">
            {t.polish.saveBtn}
          </button>
        </>
      }
    >
      <form id="dep-group-form" method="post" onSubmit={handleSubmit} className="space-y-3">
        {error && <AlertBanner tone="error">{error}</AlertBanner>}
        {lockStructure && <AlertBanner tone="info">{t.masterUx.stdDepLockedHint}</AlertBanner>}

        <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
          <div>
            <label htmlFor="dg-code" className="block font-medium text-[#334155] mb-1">{t.companies.code} *</label>
            <input id="dg-code" name="code" required disabled={isEdit} autoCorrect="off" autoCapitalize="none" spellCheck={false} placeholder="BGN_25" value={code} onChange={(e) => setCode(e.target.value.toUpperCase())} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num disabled:bg-[#f8fafc]" />
          </div>
          <div>
            <label htmlFor="dg-from" className="block font-medium text-[#334155] mb-1">{t.masters.effectiveFrom} *</label>
            <input id="dg-from" name="effectiveFrom" type="date" required value={effectiveFrom} onChange={(e) => setEffectiveFrom(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
          </div>
          <div>
            <label htmlFor="dg-to" className="block font-medium text-[#334155] mb-1">{t.masters.effectiveTo}</label>
            <input id="dg-to" name="effectiveTo" type="date" value={effectiveTo} onChange={(e) => setEffectiveTo(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
          </div>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label htmlFor="dg-name-id" className="block font-medium text-[#334155] mb-1">{t.polish.nameIdGeneric} *</label>
            <input id="dg-name-id" name="nameId" required value={nameId} onChange={(e) => setNameId(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
          </div>
          <div>
            <label htmlFor="dg-name-zh" className="block font-medium text-[#334155] mb-1">{t.polish.nameZhGeneric}</label>
            <input id="dg-name-zh" name="nameZh" value={nameZh} onChange={(e) => setNameZh(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
          </div>
        </div>

        <fieldset disabled={lockStructure} className="space-y-1.5">
          <legend className="font-medium text-[#334155]">{t.projects.category} *</legend>
          <div className="flex flex-wrap gap-4 pt-1">
            {KINDS.map((k) => (
              <label key={k} className="inline-flex items-center gap-1.5 text-[#0f172a]">
                <input type="radio" name="assetKind" value={k} checked={assetKind === k} onChange={() => handleKindChange(k)} />
                <span>{t.masters.assetKinds[k]}</span>
              </label>
            ))}
          </div>
        </fieldset>

        <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
          <div>
            <label htmlFor="dg-life" className="block font-medium text-[#334155] mb-1">{t.masters.usefulLife} *</label>
            <input id="dg-life" name="usefulLifeYears" type="number" min={1} max={50} required disabled={lockStructure} value={usefulLifeYears} onChange={(e) => handleLifeChange(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num disabled:bg-[#f8fafc]" />
          </div>
          <div>
            <label htmlFor="dg-sl" className="block font-medium text-[#334155] mb-1">{t.masters.slRate} (%)</label>
            <input id="dg-sl" name="slRate" type="number" step="0.01" disabled={lockStructure} value={slRate} onChange={(e) => setSlRate(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num disabled:bg-[#f8fafc]" />
          </div>
          <div>
            <label htmlFor="dg-db" className="block font-medium text-[#334155] mb-1">{t.masters.dbRate} (%)</label>
            <input id="dg-db" name="dbRate" type="number" step="0.01" disabled={lockStructure || assetKind === "Building"} value={assetKind === "Building" ? "" : dbRate} onChange={(e) => setDbRate(e.target.value)} placeholder="-" className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num disabled:bg-[#f8fafc]" />
          </div>
        </div>
        {assetKind === "Building" && <p className="text-[11px] text-[#475569]">{t.masterUx.buildingSlOnlyHint}</p>}

        <div>
          <label htmlFor="dg-ref" className="block font-medium text-[#334155] mb-1">{t.masters.regRef}</label>
          <input id="dg-ref" name="regulationRef" value={regulationRef} onChange={(e) => setRegulationRef(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
        </div>
      </form>
    </ModalShell>
  );
}
