"use client";

import React, { useState } from "react";
import { ModalShell } from "@/components/ui/ModalShell";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { apiFetch } from "@/lib/api";
import { getDictionary } from "@/i18n";
import type { Language, ReportPosition, SptAccountMappingDto } from "@/types/accounting";

interface Props {
  open: boolean;
  initial: SptAccountMappingDto | null;
  language: Language;
  onClose: () => void;
  onSaved: () => Promise<void>;
}

/** Modal form to create or edit SPT / Coretax financial line mappings. */
export function SptMappingDialog({ open, initial, language, onClose, onSaved }: Props) {
  const t = getDictionary(language);
  const isEdit = Boolean(initial);

  const [code, setCode] = useState(initial?.code ?? "");
  const [nameId, setNameId] = useState(initial?.nameId ?? "");
  const [nameZh, setNameZh] = useState(initial?.nameZh ?? "");
  const [reportPosition, setReportPosition] = useState<ReportPosition>(initial?.reportPosition ?? "IncomeStatement");
  const [sortOrder, setSortOrder] = useState(initial ? String(initial.sortOrder) : "65");
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError("");
    try {
      await apiFetch(isEdit ? `/masters/spt-mappings/${initial!.id}` : "/masters/spt-mappings", {
        method: isEdit ? "PUT" : "POST",
        body: JSON.stringify({
          code: code.trim().toUpperCase(),
          nameId: nameId.trim(),
          nameZh: nameZh.trim() || nameId.trim(),
          reportPosition,
          sortOrder: Number(sortOrder) || 50,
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
      size="md"
      closeLabel={t.companies.cancel}
      title={isEdit ? t.masterUx.editSptMap : t.masterUx.addSptMap}
      footer={
        <>
          <button type="button" onClick={onClose} className="h-9 px-3 rounded-md border border-[#cbd5e1] text-[#334155]">
            {t.companies.cancel}
          </button>
          <button type="submit" form="spt-mapping-form" disabled={saving} className="h-9 px-4 rounded-md bg-[#1e3a8a] text-white font-semibold disabled:opacity-50">
            {t.polish.saveBtn}
          </button>
        </>
      }
    >
      <form id="spt-mapping-form" method="post" onSubmit={handleSubmit} className="space-y-3">
        {error && <AlertBanner tone="error">{error}</AlertBanner>}

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label htmlFor="sm-code" className="block font-medium text-[#334155] mb-1">{t.companies.code} *</label>
            <input id="sm-code" name="code" required autoCorrect="off" autoCapitalize="none" spellCheck={false} placeholder="SPT_8A1_SUBCON" value={code} onChange={(e) => setCode(e.target.value.toUpperCase())} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
          </div>
          <div>
            <label htmlFor="sm-sort" className="block font-medium text-[#334155] mb-1">{t.masterUx.sortOrder}</label>
            <input id="sm-sort" name="sortOrder" type="number" value={sortOrder} onChange={(e) => setSortOrder(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
          </div>
        </div>

        <div>
          <label htmlFor="sm-name-id" className="block font-medium text-[#334155] mb-1">{t.polish.nameIdGeneric} *</label>
          <input id="sm-name-id" name="nameId" required value={nameId} onChange={(e) => setNameId(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
        </div>

        <div>
          <label htmlFor="sm-name-zh" className="block font-medium text-[#334155] mb-1">{t.polish.nameZhGeneric}</label>
          <input id="sm-name-zh" name="nameZh" value={nameZh} onChange={(e) => setNameZh(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
        </div>

        <fieldset className="space-y-1.5">
          <legend className="font-medium text-[#334155]">{t.coa.position} *</legend>
          <div className="flex gap-4 pt-1">
            <label className="inline-flex items-center gap-1.5 text-[#0f172a]">
              <input type="radio" name="sptPos" value="BalanceSheet" checked={reportPosition === "BalanceSheet"} onChange={() => setReportPosition("BalanceSheet")} />
              <span>{t.coa.balanceSheet}</span>
            </label>
            <label className="inline-flex items-center gap-1.5 text-[#0f172a]">
              <input type="radio" name="sptPos" value="IncomeStatement" checked={reportPosition === "IncomeStatement"} onChange={() => setReportPosition("IncomeStatement")} />
              <span>{t.coa.incomeStatement}</span>
            </label>
          </div>
        </fieldset>
      </form>
    </ModalShell>
  );
}
