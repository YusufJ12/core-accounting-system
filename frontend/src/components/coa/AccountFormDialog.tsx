"use client";

import React, { useMemo, useState } from "react";
import Link from "next/link";
import { ModalShell } from "@/components/ui/ModalShell";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { SearchableSelect } from "@/components/ui/SearchableSelect";
import { apiFetch } from "@/lib/api";
import { useAutoTranslateZh } from "@/components/coa/useAutoTranslateZh";
import { AccountNameZhField } from "@/components/coa/AccountNameZhField";
import { getDictionary } from "@/i18n";
import type {
  AccountDto,
  AccountTypeDto,
  FiscalCategory,
  Language,
  NormalBalance,
  SptAccountMappingDto,
} from "@/types/accounting";

interface Props {
  open: boolean;
  editing: AccountDto | null;
  companyId: string;
  language: Language;
  accounts: AccountDto[];
  accountTypes: AccountTypeDto[];
  sptMappings: SptAccountMappingDto[];
  onClose: () => void;
  onSaved: () => Promise<void>;
}

export function AccountFormDialog({
  open,
  editing,
  companyId,
  language,
  accounts,
  accountTypes,
  sptMappings,
  onClose,
  onSaved,
}: Props) {
  const t = getDictionary(language);
  const defaultType = accountTypes[0];

  const [code, setCode] = useState(editing?.code ?? "");
  const [nameId, setNameId] = useState(editing?.nameId ?? "");
  const [nameZh, setNameZh] = useState(editing?.nameZh ?? "");
  const [accountTypeId, setAccountTypeId] = useState(editing?.accountTypeId ?? defaultType?.id ?? "");
  const [parentId, setParentId] = useState(editing?.parentId ?? "");
  const [normalBalance, setNormalBalance] = useState<NormalBalance>(
    editing?.normalBalance ?? defaultType?.normalBalance ?? "Debit"
  );
  const [isHeader, setIsHeader] = useState(editing?.isHeader ?? false);
  const [fiscalCategory, setFiscalCategory] = useState<FiscalCategory>(
    editing?.fiscalCategory ?? defaultType?.defaultFiscalCategory ?? "DeductibleNormal"
  );
  const [sptMappingId, setSptMappingId] = useState(editing?.sptMappingId ?? "");
  const [isActive, setIsActive] = useState(editing?.isActive ?? true);
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);

  const typeOptions = useMemo(
    () => accountTypes.map((at) => ({ value: at.id, code: at.code, label: language === "zh" ? at.nameZh : at.nameId, searchText: `${at.nameId} ${at.nameZh}` })),
    [accountTypes, language]
  );
  const parentOptions = useMemo(
    () => accounts.filter((a) => a.id !== editing?.id).map((a) => ({ value: a.id, code: a.code, label: language === "zh" ? a.nameZh : a.nameId, searchText: `${a.nameId} ${a.nameZh}` })),
    [accounts, editing?.id, language]
  );
  const sptOptions = useMemo(
    () => sptMappings.map((s) => ({ value: s.id, label: language === "zh" ? s.nameZh : s.nameId, searchText: `${s.nameId} ${s.nameZh}` })),
    [sptMappings, language]
  );

  const { translating, aiFilled, aiError, clearAiState, triggerAiTranslate } = useAutoTranslateZh({
    companyId,
    nameId,
    accountTypeId,
    fallbackError: t.rev29.aiTranslateFailed,
    onApplyZh: setNameZh,
  });

  const handleTypeChange = (nextTypeId: string) => {
    setAccountTypeId(nextTypeId);
    const found = accountTypes.find((x) => x.id === nextTypeId);
    if (found && !editing) {
      setNormalBalance(found.normalBalance);
      setFiscalCategory(found.defaultFiscalCategory);
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError("");
    try {
      if (editing) {
        await apiFetch(`/accounts/${editing.id}`, {
          method: "PUT",
          companyId,
          body: JSON.stringify({
            parentId: parentId || null,
            nameId,
            nameZh,
            accountTypeId,
            normalBalance,
            isHeader,
            fiscalCategory,
            sptMappingId: sptMappingId || null,
            isActive,
          }),
        });
      } else {
        await apiFetch("/accounts", {
          method: "POST",
          companyId,
          body: JSON.stringify({
            code,
            parentId: parentId || null,
            nameId,
            nameZh,
            accountTypeId,
            normalBalance,
            isHeader,
            fiscalCategory,
            sptMappingId: sptMappingId || null,
          }),
        });
      }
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
      title={editing ? t.coa.editAccount : t.coa.openAccount}
      footer={
        <>
          <button
            type="button"
            onClick={onClose}
            className="h-9 px-3 rounded-md border border-[#cbd5e1] text-[#334155]"
          >
            {t.companies.cancel}
          </button>
          <button
            type="submit"
            form="account-form"
            disabled={saving}
            className="h-9 px-4 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white font-semibold"
          >
            {t.coa.save}
          </button>
        </>
      }
    >
      <form id="account-form" onSubmit={handleSubmit} className="space-y-3">
        {error && <AlertBanner tone="error">{error}</AlertBanner>}

        <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
          <div>
            <label htmlFor="acc-code" className="block font-medium text-[#334155] mb-1">{t.coa.code} *</label>
            <input id="acc-code" required disabled={Boolean(editing)} autoCorrect="off" autoCapitalize="none" spellCheck={false} value={code} onChange={(e) => setCode(e.target.value)} placeholder="512-4" className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num disabled:bg-[#f1f5f9]" />
          </div>
          <div className="sm:col-span-2">
            <div className="flex items-center justify-between gap-2 mb-1">
              <label htmlFor="acc-type" className="font-medium text-[#334155]">{t.coa.accountType} *</label>
              <Link href="/tax-masters?tab=accountTypes" onClick={onClose} className="text-[11px] font-medium text-[#1e3a8a] hover:underline">
                {t.masterUx.manageInlineLink}
              </Link>
            </div>
            <SearchableSelect id="acc-type" required size="md" options={typeOptions} value={accountTypeId} onChange={handleTypeChange} language={language} dropdownMinWidth={300} />
          </div>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label htmlFor="acc-name-id" className="block font-medium text-[#334155] mb-1">{t.coa.nameId} *</label>
            <input id="acc-name-id" required value={nameId} onChange={(e) => setNameId(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
          </div>
          <AccountNameZhField
            label={t.coa.nameZh} optionalTag={t.rev29.optionalTag} aiTag={t.rev29.aiTranslatedTag}
            autoFillLabel={t.rev29.autoFillZhBtn} translatingLabel={t.rev29.translatingZh}
            placeholder={t.rev29.nameZhAutoHint} nameId={nameId} value={nameZh}
            translating={translating} showAiBadge={aiFilled} errorText={aiError}
            onChange={(val) => { setNameZh(val); clearAiState(); }}
            onAutoFill={() => void triggerAiTranslate()}
          />
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label htmlFor="acc-parent" className="block font-medium text-[#334155] mb-1">{t.coa.parentAccount}</label>
            <SearchableSelect id="acc-parent" size="md" allowEmpty emptyLabel="-" placeholder="-" options={parentOptions} value={parentId} onChange={setParentId} language={language} dropdownMinWidth={280} />
          </div>
          <div>
            <label htmlFor="acc-nb" className="block font-medium text-[#334155] mb-1">{t.coa.normalBalance}</label>
            <select id="acc-nb" value={normalBalance} onChange={(e) => setNormalBalance(e.target.value as NormalBalance)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
              <option value="Debit">{t.coa.debit}</option>
              <option value="Credit">{t.coa.credit}</option>
            </select>
          </div>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label htmlFor="acc-fiscal" className="block font-medium text-[#334155] mb-1">{t.coa.fiscalCategory}</label>
            <select id="acc-fiscal" value={fiscalCategory} onChange={(e) => setFiscalCategory(e.target.value as FiscalCategory)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
              <option value="DeductibleNormal">{t.coa.fiscalLabels.DeductibleNormal}</option>
              <option value="NonDeductible100">{t.coa.fiscalLabels.NonDeductible100}</option>
              <option value="NonDeductible50">{t.coa.fiscalLabels.NonDeductible50}</option>
              <option value="FinalTax">{t.coa.fiscalLabels.FinalTax}</option>
              <option value="NonTaxable">{t.coa.fiscalLabels.NonTaxable}</option>
            </select>
          </div>
          <div>
            <div className="flex items-center justify-between gap-2 mb-1">
              <label htmlFor="acc-spt" className="font-medium text-[#334155]">{t.coa.sptMapping}</label>
              <Link href="/tax-masters?tab=sptMappings" onClick={onClose} className="text-[11px] font-medium text-[#1e3a8a] hover:underline">
                {t.masterUx.manageInlineLink}
              </Link>
            </div>
            <SearchableSelect id="acc-spt" size="md" allowEmpty emptyLabel="-" placeholder="-" options={sptOptions} value={sptMappingId} onChange={setSptMappingId} language={language} dropdownMinWidth={280} />
          </div>
        </div>

        <div className="flex flex-wrap gap-4 pt-1">
          <label className="inline-flex items-center gap-2 text-[#0f172a]">
            <input type="checkbox" checked={isHeader} onChange={(e) => setIsHeader(e.target.checked)} />
            <span>{t.coa.isHeader}</span>
          </label>
          {editing && (
            <label className="inline-flex items-center gap-2 text-[#0f172a]">
              <input type="checkbox" checked={isActive} onChange={(e) => setIsActive(e.target.checked)} />
              <span>{t.coa.active}</span>
            </label>
          )}
        </div>

      </form>
    </ModalShell>
  );
}
