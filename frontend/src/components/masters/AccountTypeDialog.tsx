"use client";

import React, { useState } from "react";
import { ModalShell } from "@/components/ui/ModalShell";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { apiFetch } from "@/lib/api";
import { getDictionary } from "@/i18n";
import type { AccountTypeDto, FiscalCategory, Language, NormalBalance, ReportPosition, ReportSectionCode } from "@/types/accounting";

const BS_SECTIONS: ReportSectionCode[] = [
  "CurrentAsset", "FixedAsset", "ContraAsset", "CurrentLiability", "LongTermLiability", "Equity", "ContraEquity",
];
const IS_SECTIONS: ReportSectionCode[] = [
  "OperatingRevenue", "CogsPurchase", "CogsDirect", "CogsRawMaterial", "CogsDirectLabor",
  "CogsOverhead", "SellingExpense", "GeneralAdminExpense", "OtherIncome", "OtherExpense", "IncomeTaxExpense",
];
const FISCAL_OPTS: FiscalCategory[] = [
  "DeductibleNormal", "NonDeductible50", "NonDeductible100", "FinalTax", "NonTaxable",
];

interface Props {
  open: boolean;
  initial: AccountTypeDto | null;
  language: Language;
  onClose: () => void;
  onSaved: () => Promise<void>;
}

/** Modal form to create or edit cross-industry account types with section-to-position enforcement. */
export function AccountTypeDialog({ open, initial, language, onClose, onSaved }: Props) {
  const t = getDictionary(language);
  const isEdit = Boolean(initial);
  const lockSystem = Boolean(initial?.isSystem);

  const [code, setCode] = useState(initial?.code ?? "");
  const [nameId, setNameId] = useState(initial?.nameId ?? "");
  const [nameZh, setNameZh] = useState(initial?.nameZh ?? "");
  const [reportPosition, setReportPosition] = useState<ReportPosition>(initial?.reportPosition ?? "IncomeStatement");
  const [reportSection, setReportSection] = useState<ReportSectionCode>(initial?.reportSection ?? "GeneralAdminExpense");
  const [normalBalance, setNormalBalance] = useState<NormalBalance>(initial?.normalBalance ?? "Debit");
  const [fiscal, setFiscal] = useState<FiscalCategory>(initial?.defaultFiscalCategory ?? "DeductibleNormal");
  const [sortOrder, setSortOrder] = useState(initial ? String(initial.sortOrder) : "195");
  const [isActive, setIsActive] = useState(initial?.isActive ?? true);
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);

  const validSections = reportPosition === "BalanceSheet" ? BS_SECTIONS : IS_SECTIONS;

  const handlePositionChange = (pos: ReportPosition) => {
    setReportPosition(pos);
    const allowed = pos === "BalanceSheet" ? BS_SECTIONS : IS_SECTIONS;
    if (!allowed.includes(reportSection)) {
      setReportSection(allowed[0]);
      setNormalBalance(pos === "BalanceSheet" ? "Debit" : "Credit");
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError("");
    const payload = {
      ...(isEdit ? { isActive } : { code: code.trim().toUpperCase() }),
      nameId: nameId.trim(),
      nameZh: nameZh.trim() || nameId.trim(),
      normalBalance,
      reportPosition,
      reportSection,
      defaultFiscalCategory: fiscal,
      sortOrder: Number(sortOrder) || 100,
    };
    try {
      await apiFetch(isEdit ? `/masters/account-types/${initial!.id}` : "/masters/account-types", {
        method: isEdit ? "PUT" : "POST",
        body: JSON.stringify(payload),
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
      title={isEdit ? t.masterUx.editAccType : t.masterUx.addAccType}
      footer={
        <>
          <button type="button" onClick={onClose} className="h-9 px-3 rounded-md border border-[#cbd5e1] text-[#334155]">
            {t.companies.cancel}
          </button>
          <button type="submit" form="account-type-form" disabled={saving} className="h-9 px-4 rounded-md bg-[#1e3a8a] text-white font-semibold disabled:opacity-50">
            {t.polish.saveBtn}
          </button>
        </>
      }
    >
      <form id="account-type-form" method="post" onSubmit={handleSubmit} className="space-y-3">
        {error && <AlertBanner tone="error">{error}</AlertBanner>}
        {lockSystem && <AlertBanner tone="info">{t.masterUx.systemLockedHint}</AlertBanner>}

        <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
          <div>
            <label htmlFor="at-code" className="block font-medium text-[#334155] mb-1">{t.companies.code} *</label>
            <input id="at-code" name="code" required disabled={isEdit} autoCorrect="off" autoCapitalize="none" spellCheck={false} placeholder="EXP_MEAL_50" value={code} onChange={(e) => setCode(e.target.value.toUpperCase())} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num disabled:bg-[#f8fafc]" />
          </div>
          <div>
            <label htmlFor="at-sort" className="block font-medium text-[#334155] mb-1">{t.masterUx.sortOrder}</label>
            <input id="at-sort" name="sortOrder" type="number" value={sortOrder} onChange={(e) => setSortOrder(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
          </div>
          <div>
            <label htmlFor="at-fiscal" className="block font-medium text-[#334155] mb-1">{t.coa.fiscalCategory}</label>
            <select id="at-fiscal" name="defaultFiscalCategory" value={fiscal} onChange={(e) => setFiscal(e.target.value as FiscalCategory)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
              {FISCAL_OPTS.map((f) => <option key={f} value={f}>{t.coa.fiscalLabels[f]}</option>)}
            </select>
          </div>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label htmlFor="at-name-id" className="block font-medium text-[#334155] mb-1">{t.polish.nameIdGeneric} *</label>
            <input id="at-name-id" name="nameId" required value={nameId} onChange={(e) => setNameId(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
          </div>
          <div>
            <label htmlFor="at-name-zh" className="block font-medium text-[#334155] mb-1">{t.polish.nameZhGeneric}</label>
            <input id="at-name-zh" name="nameZh" value={nameZh} onChange={(e) => setNameZh(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
          </div>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <fieldset disabled={lockSystem} className="space-y-1.5">
            <legend className="font-medium text-[#334155]">{t.coa.position} *</legend>
            <div className="flex gap-4 pt-1">
              <label className="inline-flex items-center gap-1.5 text-[#0f172a]">
                <input type="radio" name="reportPosition" value="BalanceSheet" checked={reportPosition === "BalanceSheet"} onChange={() => handlePositionChange("BalanceSheet")} />
                <span>{t.coa.balanceSheet}</span>
              </label>
              <label className="inline-flex items-center gap-1.5 text-[#0f172a]">
                <input type="radio" name="reportPosition" value="IncomeStatement" checked={reportPosition === "IncomeStatement"} onChange={() => handlePositionChange("IncomeStatement")} />
                <span>{t.coa.incomeStatement}</span>
              </label>
            </div>
          </fieldset>

          <fieldset disabled={lockSystem} className="space-y-1.5">
            <legend className="font-medium text-[#334155]">{t.coa.normalBalance} *</legend>
            <div className="flex gap-4 pt-1">
              <label className="inline-flex items-center gap-1.5 text-[#0f172a]">
                <input type="radio" name="normalBalance" value="Debit" checked={normalBalance === "Debit"} onChange={() => setNormalBalance("Debit")} />
                <span>{t.coa.debit}</span>
              </label>
              <label className="inline-flex items-center gap-1.5 text-[#0f172a]">
                <input type="radio" name="normalBalance" value="Credit" checked={normalBalance === "Credit"} onChange={() => setNormalBalance("Credit")} />
                <span>{t.coa.credit}</span>
              </label>
            </div>
          </fieldset>
        </div>

        <div>
          <label htmlFor="at-sec" className="block font-medium text-[#334155] mb-1">{t.masterUx.reportSection} *</label>
          <select id="at-sec" name="reportSection" disabled={lockSystem} value={reportSection} onChange={(e) => setReportSection(e.target.value as ReportSectionCode)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white disabled:bg-[#f8fafc]">
            {validSections.map((sec) => <option key={sec} value={sec}>{t.masterUx.sections[sec]}</option>)}
          </select>
        </div>

        {isEdit && !lockSystem && (
          <label htmlFor="at-active" className="inline-flex items-center gap-2 text-[#0f172a] pt-1">
            <input id="at-active" name="isActive" type="checkbox" checked={isActive} onChange={(e) => setIsActive(e.target.checked)} />
            <span>{t.coa.active}</span>
          </label>
        )}
      </form>
    </ModalShell>
  );
}
