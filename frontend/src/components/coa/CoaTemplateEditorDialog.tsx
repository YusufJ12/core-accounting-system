"use client";

import React, { useMemo, useState } from "react";
import { Download, Plus, Trash2 } from "lucide-react";
import { ModalShell } from "@/components/ui/ModalShell";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { SearchableSelect } from "@/components/ui/SearchableSelect";
import { useToast } from "@/context/ToastContext";
import { apiFetch } from "@/lib/api";
import { getDictionary } from "@/i18n";
import type {
  AccountDto,
  AccountTypeDto,
  CoaTemplateDetailDto,
  FiscalCategory,
  IndustryType,
  Language,
  SaveCoaTemplateItemInput,
} from "@/types/accounting";

interface Props {
  open: boolean;
  initial: CoaTemplateDetailDto | null;
  language: Language;
  accountTypes: AccountTypeDto[];
  companyAccounts: AccountDto[];
  onClose: () => void;
  onSaved: () => Promise<void>;
}

const makeEmptyItem = (defaultType: string, order: number): SaveCoaTemplateItemInput => ({
  code: "",
  parentCode: null,
  nameId: "",
  nameZh: "",
  accountTypeCode: defaultType,
  isHeader: false,
  fiscalCategory: "DeductibleNormal",
  sptMappingCode: null,
  sortOrder: order,
});

export function CoaTemplateEditorDialog({
  open,
  initial,
  language,
  accountTypes,
  companyAccounts,
  onClose,
  onSaved,
}: Props) {
  const t = getDictionary(language);
  const { showToast } = useToast();
  const isEdit = Boolean(initial?.id);
  const defaultType = accountTypes[0]?.code ?? "CASH_BANK";

  const [code, setCode] = useState(initial?.code ?? "");
  const [nameId, setNameId] = useState(initial?.nameId ?? "");
  const [nameZh, setNameZh] = useState(initial?.nameZh ?? "");
  const [industryType, setIndustryType] = useState<IndustryType>(initial?.industryType ?? "Trading");
  const descriptionId = initial?.descriptionId ?? "";
  const descriptionZh = initial?.descriptionZh ?? "";
  const [items, setItems] = useState<SaveCoaTemplateItemInput[]>(() =>
    initial?.items?.length
      ? initial.items.map((x, idx) => ({
          code: x.code,
          parentCode: x.parentCode,
          nameId: x.nameId,
          nameZh: x.nameZh,
          accountTypeCode: x.accountTypeCode,
          isHeader: x.isHeader,
          fiscalCategory: x.fiscalCategory,
          sptMappingCode: x.sptMappingCode,
          sortOrder: idx + 1,
        }))
      : [makeEmptyItem(defaultType, 1)]
  );
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");

  const typeOptions = useMemo(
    () =>
      accountTypes.map((at) => ({
        value: at.code,
        code: at.code,
        label: language === "zh" ? at.nameZh : at.nameId,
        searchText: `${at.nameId} ${at.nameZh}`,
      })),
    [accountTypes, language]
  );

  const loadFromCompany = () => {
    if (companyAccounts.length === 0) return;
    setItems(
      companyAccounts.map((a, idx) => ({
        code: a.code,
        parentCode: a.parentCode,
        nameId: a.nameId,
        nameZh: a.nameZh,
        accountTypeCode: a.accountTypeCode,
        isHeader: a.isHeader,
        fiscalCategory: a.fiscalCategory,
        sptMappingCode: a.sptMappingCode,
        sortOrder: idx + 1,
      }))
    );
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError("");
    try {
      const payload = {
        code: code.trim().toUpperCase(),
        nameId: nameId.trim(),
        nameZh: nameZh.trim() || nameId.trim(),
        industryType,
        descriptionId: descriptionId.trim(),
        descriptionZh: descriptionZh.trim() || descriptionId.trim(),
        items: items.map((it, idx) => ({
          ...it,
          code: it.code.trim(),
          parentCode: it.parentCode?.trim() || null,
          nameId: it.nameId.trim(),
          nameZh: it.nameZh.trim() || it.nameId.trim(),
          sortOrder: idx + 1,
        })),
      };
      if (isEdit && initial) {
        await apiFetch(`/masters/coa-templates/${initial.id}`, { method: "PUT", body: JSON.stringify(payload) });
      } else {
        await apiFetch("/masters/coa-templates", { method: "POST", body: JSON.stringify(payload) });
      }
      showToast(t.rev29.tplSavedToast, "success");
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
      size="3xl"
      closeLabel={t.companies.cancel}
      title={isEdit ? t.rev29.tplEditorEditTitle : t.rev29.tplEditorCreateTitle}
      footer={
        <>
          <button type="button" onClick={onClose} className="h-9 px-3 rounded-md border border-[#cbd5e1] bg-white text-[#334155]">
            {t.companies.cancel}
          </button>
          <button type="submit" form="coa-tpl-editor-form" disabled={saving} className="h-9 px-4 rounded-md bg-[#1e3a8a] hover:bg-[#172554] disabled:opacity-50 text-white font-semibold">
            {t.rev29.tplSaveBtn}
          </button>
        </>
      }
    >
      <form id="coa-tpl-editor-form" onSubmit={handleSubmit} className="space-y-3">
        {error && <AlertBanner tone="error">{error}</AlertBanner>}
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-2.5">
          <div>
            <label htmlFor="tpl-code" className="block text-[11px] font-medium text-[#334155] mb-1">{t.rev29.tplCodeLabel}</label>
            <input id="tpl-code" type="text" required disabled={isEdit} autoCorrect="off" autoCapitalize="characters" value={code} onChange={(e) => setCode(e.target.value.toUpperCase())} className="w-full h-8 px-2 border border-[#cbd5e1] rounded bg-white disabled:bg-[#f1f5f9] font-mono-num" />
          </div>
          <div>
            <label htmlFor="tpl-name-id" className="block text-[11px] font-medium text-[#334155] mb-1">{t.rev29.tplNameIdLabel}</label>
            <input id="tpl-name-id" type="text" required value={nameId} onChange={(e) => setNameId(e.target.value)} className="w-full h-8 px-2 border border-[#cbd5e1] rounded bg-white" />
          </div>
          <div>
            <label htmlFor="tpl-name-zh" className="block text-[11px] font-medium text-[#334155] mb-1">{t.rev29.tplNameZhLabel}</label>
            <input id="tpl-name-zh" type="text" value={nameZh} onChange={(e) => setNameZh(e.target.value)} className="w-full h-8 px-2 border border-[#cbd5e1] rounded bg-white" />
          </div>
          <div>
            <label htmlFor="tpl-industry" className="block text-[11px] font-medium text-[#334155] mb-1">{t.rev29.tplIndustryLabel}</label>
            <select id="tpl-industry" value={industryType} onChange={(e) => setIndustryType(e.target.value as IndustryType)} className="w-full h-8 px-2 border border-[#cbd5e1] rounded bg-white">
              <option value="Trading">{t.industries.Trading}</option>
              <option value="Manufacturing">{t.industries.Manufacturing}</option>
              <option value="Service">{t.industries.Service}</option>
              <option value="PropertyConstruction">{t.industries.PropertyConstruction}</option>
              <option value="FoodAndBeverage">{t.industries.FoodAndBeverage}</option>
              <option value="Other">{t.industries.Other}</option>
            </select>
          </div>
        </div>

        <div className="flex flex-wrap items-center justify-between gap-2 pt-1">
          <button type="button" onClick={() => setItems((p) => [...p, makeEmptyItem(defaultType, p.length + 1)])} className="inline-flex items-center gap-1 h-8 px-2.5 rounded border border-[#1e3a8a] text-[#1e3a8a] bg-white hover:bg-[#eff6ff] font-medium">
            <Plus className="w-3.5 h-3.5" aria-hidden="true" />
            <span>{t.rev29.tplAddRowBtn}</span>
          </button>
          {!isEdit && companyAccounts.length > 0 && (
            <button type="button" onClick={loadFromCompany} className="inline-flex items-center gap-1 h-8 px-2.5 rounded border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-[#0f172a] font-medium">
              <Download className="w-3.5 h-3.5 text-[#0f766e]" aria-hidden="true" />
              <span>{t.rev29.tplLoadFromCompanyBtn} ({companyAccounts.length})</span>
            </button>
          )}
        </div>

        <div className="table-wrapper max-h-80 overflow-y-auto overflow-x-auto">
          <table className="fin-table [&_th]:px-2 [&_td]:px-2">
            <thead>
              <tr>
                <th scope="col" className="w-24">{t.coa.code}</th>
                <th scope="col" className="min-w-[150px]">{t.coa.nameId}</th>
                <th scope="col" className="min-w-[150px]">{t.coa.nameZh}</th>
                <th scope="col" className="min-w-[170px]">{t.rev29.tplAccountType}</th>
                <th scope="col" className="w-32">{t.coa.fiscalCategory}</th>
                <th scope="col" className="w-16 text-center">{t.rev29.tplHeaderFlag}</th>
                <th scope="col" className="w-8"></th>
              </tr>
            </thead>
            <tbody>
              {items.map((it, idx) => (
                <tr key={idx}>
                  <td><input type="text" required value={it.code} onChange={(e) => setItems((p) => p.map((x, i) => (i === idx ? { ...x, code: e.target.value } : x)))} className="w-full h-8 px-1.5 border border-[#cbd5e1] rounded font-mono-num" /></td>
                  <td><input type="text" required value={it.nameId} onChange={(e) => setItems((p) => p.map((x, i) => (i === idx ? { ...x, nameId: e.target.value } : x)))} className="w-full h-8 px-1.5 border border-[#cbd5e1] rounded" /></td>
                  <td><input type="text" value={it.nameZh} onChange={(e) => setItems((p) => p.map((x, i) => (i === idx ? { ...x, nameZh: e.target.value } : x)))} className="w-full h-8 px-1.5 border border-[#cbd5e1] rounded" /></td>
                  <td>
                    <SearchableSelect size="sm" options={typeOptions} value={it.accountTypeCode} onChange={(val) => setItems((p) => p.map((x, i) => (i === idx ? { ...x, accountTypeCode: val } : x)))} language={language} ariaLabel={`${t.rev29.tplAccountType} ${idx + 1}`} dropdownMinWidth={240} />
                  </td>
                  <td>
                    <select value={it.fiscalCategory} onChange={(e) => setItems((p) => p.map((x, i) => (i === idx ? { ...x, fiscalCategory: e.target.value as FiscalCategory } : x)))} className="w-full h-8 px-1 border border-[#cbd5e1] rounded bg-white text-[11px]">
                      <option value="DeductibleNormal">{t.coa.fiscalLabels.DeductibleNormal}</option>
                      <option value="NonDeductible100">{t.coa.fiscalLabels.NonDeductible100}</option>
                      <option value="NonDeductible50">{t.coa.fiscalLabels.NonDeductible50}</option>
                      <option value="FinalTax">{t.coa.fiscalLabels.FinalTax}</option>
                      <option value="NonTaxable">{t.coa.fiscalLabels.NonTaxable}</option>
                    </select>
                  </td>
                  <td className="text-center">
                    <input type="checkbox" checked={it.isHeader} onChange={(e) => setItems((p) => p.map((x, i) => (i === idx ? { ...x, isHeader: e.target.checked } : x)))} />
                  </td>
                  <td>
                    {items.length > 1 && (
                      <button type="button" aria-label={t.journals.deleteBtn} onClick={() => setItems((p) => p.filter((_, i) => i !== idx))} className="p-1 text-[#b91c1c] hover:bg-red-50 rounded">
                        <Trash2 className="w-3.5 h-3.5" aria-hidden="true" />
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </form>
    </ModalShell>
  );
}
