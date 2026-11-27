"use client";

import React, { useState } from "react";
import { ModalShell } from "@/components/ui/ModalShell";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { apiFetch } from "@/lib/api";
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
            <label htmlFor="acc-code" className="block font-medium text-[#334155] mb-1">
              {t.coa.code} *
            </label>
            <input
              id="acc-code"
              required
              disabled={Boolean(editing)}
              spellCheck={false}
              value={code}
              onChange={(e) => setCode(e.target.value)}
              placeholder="512-4"
              className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num disabled:bg-[#f1f5f9]"
            />
          </div>
          <div className="sm:col-span-2">
            <label htmlFor="acc-type" className="block font-medium text-[#334155] mb-1">
              {t.coa.accountType} *
            </label>
            <select
              id="acc-type"
              required
              value={accountTypeId}
              onChange={(e) => handleTypeChange(e.target.value)}
              className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white"
            >
              {accountTypes.map((at) => (
                <option key={at.id} value={at.id}>
                  {language === "zh" ? at.nameZh : at.nameId} ({at.code})
                </option>
              ))}
            </select>
          </div>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label htmlFor="acc-name-id" className="block font-medium text-[#334155] mb-1">
              {t.coa.nameId} *
            </label>
            <input
              id="acc-name-id"
              required
              value={nameId}
              onChange={(e) => setNameId(e.target.value)}
              className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md"
            />
          </div>
          <div>
            <label htmlFor="acc-name-zh" className="block font-medium text-[#334155] mb-1">
              {t.coa.nameZh} *
            </label>
            <input
              id="acc-name-zh"
              required
              value={nameZh}
              onChange={(e) => setNameZh(e.target.value)}
              className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md"
            />
          </div>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label htmlFor="acc-parent" className="block font-medium text-[#334155] mb-1">
              {t.coa.parentAccount}
            </label>
            <select
              id="acc-parent"
              value={parentId}
              onChange={(e) => setParentId(e.target.value)}
              className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white"
            >
              <option value="">-</option>
              {accounts
                .filter((a) => a.id !== editing?.id)
                .map((a) => (
                  <option key={a.id} value={a.id}>
                    {a.code} - {language === "zh" ? a.nameZh : a.nameId}
                  </option>
                ))}
            </select>
          </div>
          <div>
            <label htmlFor="acc-nb" className="block font-medium text-[#334155] mb-1">
              {t.coa.normalBalance}
            </label>
            <select
              id="acc-nb"
              value={normalBalance}
              onChange={(e) => setNormalBalance(e.target.value as NormalBalance)}
              className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white"
            >
              <option value="Debit">{t.coa.debit}</option>
              <option value="Credit">{t.coa.credit}</option>
            </select>
          </div>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label htmlFor="acc-fiscal" className="block font-medium text-[#334155] mb-1">
              {t.coa.fiscalCategory}
            </label>
            <select
              id="acc-fiscal"
              value={fiscalCategory}
              onChange={(e) => setFiscalCategory(e.target.value as FiscalCategory)}
              className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white"
            >
              <option value="DeductibleNormal">{t.coa.fiscalLabels.DeductibleNormal}</option>
              <option value="NonDeductible100">{t.coa.fiscalLabels.NonDeductible100}</option>
              <option value="NonDeductible50">{t.coa.fiscalLabels.NonDeductible50}</option>
              <option value="FinalTax">{t.coa.fiscalLabels.FinalTax}</option>
              <option value="NonTaxable">{t.coa.fiscalLabels.NonTaxable}</option>
            </select>
          </div>
          <div>
            <label htmlFor="acc-spt" className="block font-medium text-[#334155] mb-1">
              {t.coa.sptMapping}
            </label>
            <select
              id="acc-spt"
              value={sptMappingId}
              onChange={(e) => setSptMappingId(e.target.value)}
              className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white"
            >
              <option value="">-</option>
              {sptMappings.map((s) => (
                <option key={s.id} value={s.id}>
                  {language === "zh" ? s.nameZh : s.nameId}
                </option>
              ))}
            </select>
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
