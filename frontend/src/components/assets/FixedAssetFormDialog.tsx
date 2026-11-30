"use client";

import React, { useMemo, useRef, useState } from "react";
import { AccountCombobox } from "@/components/ui/AccountCombobox";
import { AmountInput } from "@/components/ui/AmountInput";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { ModalShell } from "@/components/ui/ModalShell";
import { SearchableSelect } from "@/components/ui/SearchableSelect";
import { useToast } from "@/context/ToastContext";
import { apiFetch } from "@/lib/api";
import { numberToIdrInput, parseAmountInput } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type {
  AccountDto,
  AssetCostAllocation,
  CompanyProjectDto,
  DepreciationMethod,
  FiscalDepreciationGroupDto,
  FixedAssetDto,
  Language,
} from "@/types/accounting";

interface Props {
  open: boolean;
  editing?: FixedAssetDto | null;
  companyId: string;
  fiscalYear: number;
  language: Language;
  groups: FiscalDepreciationGroupDto[];
  accounts: AccountDto[];
  projects: CompanyProjectDto[];
  onClose: () => void;
  onSaved: () => void;
}

export function FixedAssetFormDialog({ open, editing, companyId, fiscalYear, language, groups, accounts, projects, onClose, onSaved }: Props) {
  const t = getDictionary(language);
  const { showToast } = useToast();
  const formRef = useRef<HTMLFormElement>(null);
  const isEdit = Boolean(editing);
  const lockSchedule = Boolean(editing && editing.entries.length > 0);

  const assetAccs = useMemo(() => accounts.filter((a) => !a.isHeader && a.isActive && a.reportSection === "FixedAsset"), [accounts]);
  const accumAccs = useMemo(() => accounts.filter((a) => !a.isHeader && a.isActive && a.reportSection === "ContraAsset"), [accounts]);
  const expAccs = useMemo(
    () => accounts.filter((a) => !a.isHeader && a.isActive && (a.reportSection === "GeneralAdminExpense" || a.reportSection === "CogsOverhead")),
    [accounts]
  );
  const groupOptions = useMemo(
    () => groups.map((g) => ({ value: g.id, code: g.code, label: language === "zh" ? g.nameZh : g.nameId, searchText: `${g.nameId} ${g.nameZh}` })),
    [groups, language]
  );
  const projectOptions = useMemo(
    () => projects.map((p) => ({ value: p.id, code: p.code, label: language === "zh" && p.nameZh ? p.nameZh : p.nameId, searchText: `${p.nameId} ${p.nameZh ?? ""}` })),
    [projects, language]
  );

  const [assetCode, setAssetCode] = useState(editing?.assetCode ?? "");
  const [nameId, setNameId] = useState(editing?.nameId ?? "");
  const [nameZh, setNameZh] = useState(editing?.nameZh ?? "");
  const [groupId, setGroupId] = useState(editing?.depreciationGroupId ?? groups[0]?.id ?? "");
  const [method, setMethod] = useState<DepreciationMethod>(editing?.depreciationMethod ?? "StraightLine");
  const [allocation, setAllocation] = useState<AssetCostAllocation>(editing?.allocation ?? "GeneralAdmin");
  const [acqDate, setAcqDate] = useState(editing?.acquisitionDate ?? `${fiscalYear}-01-01`);
  const [acqCost, setAcqCost] = useState(editing ? numberToIdrInput(editing.acquisitionCost) : "");
  const [salvageVal, setSalvageVal] = useState(editing?.salvageValue ? numberToIdrInput(editing.salvageValue) : "");
  const [initAccum, setInitAccum] = useState(editing?.initialAccumulatedDepreciation ? numberToIdrInput(editing.initialAccumulatedDepreciation) : "");
  const [initMonths, setInitMonths] = useState(String(editing?.initialDepreciatedMonths ?? 0));
  const [assetAccountId, setAssetAccountId] = useState(editing?.assetAccountId ?? assetAccs[0]?.id ?? "");
  const [accumDepAccountId, setAccumDepAccountId] = useState(editing?.accumDepAccountId ?? accumAccs[0]?.id ?? "");
  const [depExpenseAccountId, setDepExpenseAccountId] = useState(editing?.depExpenseAccountId ?? expAccs[0]?.id ?? "");
  const [projectId, setProjectId] = useState(editing?.projectId ?? "");
  const [liveErrorAnnouncement, setLiveErrorAnnouncement] = useState("");
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);

  const selectedGroup = groups.find((g) => g.id === groupId);
  const isBuilding = selectedGroup?.assetKind === "Building";
  const effectiveMethod: DepreciationMethod = isBuilding ? "StraightLine" : method;

  const syncControlAria = (el: HTMLInputElement | HTMLSelectElement, announce = false) => {
    const invalid = !el.validity.valid && (el.matches(":user-invalid") || el.classList.contains("user-invalid-fallback"));
    if (el.validity.valid) el.classList.remove("user-invalid-fallback");
    const errId = el.dataset.error;
    el.setAttribute("aria-invalid", invalid ? "true" : "false");
    if (errId) {
      const ids = [el.dataset.hint, invalid ? errId : undefined].filter(Boolean).join(" ");
      if (ids) el.setAttribute("aria-describedby", ids);
      else el.removeAttribute("aria-describedby");
    }
    if (announce && invalid && errId) {
      const errNode = document.getElementById(errId);
      if (errNode?.textContent) setLiveErrorAnnouncement(errNode.textContent);
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    const form = formRef.current;
    if (form && !form.checkValidity()) {
      const firstInvalid = form.querySelector<HTMLElement>(":invalid");
      form.querySelectorAll<HTMLInputElement | HTMLSelectElement>(".validated-input").forEach((el) => {
        if (!el.validity.valid) el.classList.add("user-invalid-fallback");
        syncControlAria(el, false);
      });
      setError(t.polish.assetFormInvalidErr);
      firstInvalid?.focus();
      return;
    }
    const parsedCost = parseAmountInput(acqCost);
    if (parsedCost <= 0 || !assetAccountId || !accumDepAccountId || !depExpenseAccountId) {
      setError(t.polish.assetCostAccErr);
      return;
    }

    setSaving(true);
    setError("");
    try {
      const baseBody = {
        nameId,
        nameZh: nameZh || nameId,
        depreciationGroupId: groupId,
        depreciationMethod: effectiveMethod,
        allocation,
        acquisitionDate: acqDate,
        acquisitionCost: parsedCost,
        salvageValue: parseAmountInput(salvageVal),
        initialAccumulatedDepreciation: parseAmountInput(initAccum),
        initialDepreciatedMonths: Math.max(0, Math.floor(Number(initMonths) || 0)),
        assetAccountId,
        accumDepAccountId,
        depExpenseAccountId,
        projectId: projectId || null,
      };
      await apiFetch(isEdit ? `/fixed-assets/${editing!.id}` : "/fixed-assets", {
        method: isEdit ? "PUT" : "POST",
        companyId,
        body: JSON.stringify(isEdit ? baseBody : { assetCode, ...baseBody }),
      });
      showToast(t.auditUx.assetSavedToast, "success");
      onSaved();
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
      size="xl"
      closeLabel={t.companies.cancel}
      title={isEdit ? `${t.auditUx.editAssetTitle}: ${editing!.assetCode}` : t.fixedAssets.addAsset}
      bodyClassName="overflow-y-auto overflow-x-visible"
      footer={
        <>
          <button type="button" onClick={onClose} className="h-9 px-3 rounded-md border border-[#cbd5e1] bg-white">{t.companies.cancel}</button>
          <button type="submit" form="fixed-asset-form" disabled={saving} className="h-9 px-4 rounded-md bg-[#1e3a8a] text-white font-semibold disabled:opacity-50">{t.polish.saveBtn}</button>
        </>
      }
    >
      <form id="fixed-asset-form" ref={formRef} noValidate onSubmit={handleSubmit} className="space-y-3">
        <div aria-live="polite" className="visually-hidden">{liveErrorAnnouncement}</div>
        {error && <AlertBanner tone="error">{error}</AlertBanner>}
        {lockSchedule && <AlertBanner tone="info">{t.auditUx.assetHasDepLockNote}</AlertBanner>}

        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-3">
          <div>
            <label htmlFor="fa-code" className="block font-medium mb-0.5">{t.fixedAssets.assetCode}</label>
            <span id="fa-code-hint" className="block text-[11px] text-[#475569] mb-1">{t.polish.assetCodeHint}</span>
            <input id="fa-code" required disabled={isEdit} autoFocus={!isEdit} pattern="[A-Za-z0-9-]{2,32}" aria-invalid="false" aria-describedby="fa-code-hint" data-hint="fa-code-hint" data-error="fa-code-err" autoCorrect="off" autoCapitalize="none" spellCheck={false} value={assetCode} onChange={(e) => { setAssetCode(e.target.value); syncControlAria(e.currentTarget); }} onBlur={(e) => syncControlAria(e.currentTarget, true)} className="validated-input w-full h-9 px-2 border border-[#cbd5e1] rounded-md font-mono-num disabled:bg-[#f8fafc]" />
            <div id="fa-code-err" className="field-error-msg">{t.polish.assetCodeErr}</div>
          </div>

          <div>
            <label htmlFor="fa-date" className="block font-medium mb-0.5">{t.fixedAssets.acqDate}</label>
            <span className="block text-[11px] text-[#475569] mb-1">&nbsp;</span>
            <input id="fa-date" type="date" required disabled={lockSchedule} aria-invalid="false" value={acqDate} onChange={(e) => setAcqDate(e.target.value)} className="validated-input w-full h-9 px-2 border border-[#cbd5e1] rounded-md font-mono-num disabled:bg-[#f8fafc]" />
          </div>

          <div>
            <label htmlFor="fa-cost" className="block font-medium mb-0.5">{t.fixedAssets.acqCost} (IDR)</label>
            <span className="block text-[11px] text-[#475569] mb-1">&nbsp;</span>
            <AmountInput id="fa-cost" disabled={lockSchedule} value={acqCost} onChange={setAcqCost} placeholder="240.000.000" className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md text-right font-mono-num bg-white disabled:bg-[#f8fafc]" />
          </div>

          <div className="lg:col-span-2">
            <label htmlFor="fa-name-id" className="block font-medium mb-1">{t.polish.assetNameId}</label>
            <input id="fa-name-id" required autoFocus={isEdit} aria-invalid="false" data-error="fa-name-err" value={nameId} onChange={(e) => { setNameId(e.target.value); syncControlAria(e.currentTarget); }} onBlur={(e) => syncControlAria(e.currentTarget, true)} className="validated-input w-full h-9 px-2 border border-[#cbd5e1] rounded-md" />
            <div id="fa-name-err" className="field-error-msg">{t.polish.assetNameErr}</div>
          </div>

          <div>
            <label htmlFor="fa-name-zh" className="block font-medium mb-1">{t.polish.assetNameZh}</label>
            <input id="fa-name-zh" value={nameZh} onChange={(e) => setNameZh(e.target.value)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md" />
          </div>

          <div>
            <label htmlFor="fa-group" className="block font-medium mb-1">{t.fixedAssets.depGroup}</label>
            <SearchableSelect id="fa-group" required disabled={lockSchedule} size="md" options={groupOptions} value={groupId} onChange={setGroupId} language={language} dropdownMinWidth={260} />
          </div>

          <div>
            <label htmlFor="fa-method" className="block font-medium mb-1">{t.fixedAssets.method}</label>
            <select id="fa-method" value={effectiveMethod} disabled={lockSchedule || isBuilding} onChange={(e) => setMethod(e.target.value as DepreciationMethod)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white disabled:bg-[#f8fafc]">
              <option value="StraightLine">{t.fixedAssets.methods.StraightLine}</option>
              {!isBuilding && <option value="DecliningBalance">{t.fixedAssets.methods.DecliningBalance}</option>}
            </select>
            {isBuilding && <div className="text-[11px] text-[#475569] mt-0.5">{t.fixedAssets.buildingSlOnly}</div>}
          </div>

          <div>
            <label htmlFor="fa-alloc" className="block font-medium mb-1">{t.fixedAssets.allocation}</label>
            <select id="fa-alloc" value={allocation} onChange={(e) => setAllocation(e.target.value as AssetCostAllocation)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
              <option value="GeneralAdmin">{t.fixedAssets.allocations.GeneralAdmin}</option>
              <option value="FactoryOverhead">{t.fixedAssets.allocations.FactoryOverhead}</option>
            </select>
          </div>

          <div>
            <label htmlFor="fa-init-accum" className="block font-medium mb-1">{t.fixedAssets.initAccumDep}</label>
            <AmountInput id="fa-init-accum" disabled={lockSchedule} value={initAccum} onChange={setInitAccum} placeholder="0" className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md text-right font-mono-num bg-white disabled:bg-[#f8fafc]" />
          </div>

          <div>
            <label htmlFor="fa-init-months" className="block font-medium mb-1">{t.fixedAssets.initDepMonths}</label>
            <input id="fa-init-months" type="number" min={0} max={(selectedGroup?.usefulLifeYears ?? 20) * 12} disabled={lockSchedule} value={initMonths} onChange={(e) => setInitMonths(e.target.value)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md text-right font-mono-num bg-white disabled:bg-[#f8fafc]" />
          </div>

          <div>
            <label htmlFor="fa-salvage" className="block font-medium mb-1">{t.fixedAssets.salvageCommercial}</label>
            <AmountInput id="fa-salvage" disabled={lockSchedule} value={salvageVal} onChange={setSalvageVal} placeholder="0" className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md text-right font-mono-num bg-white disabled:bg-[#f8fafc]" />
            <div className="text-[10px] text-[#64748b] mt-0.5">{t.fixedAssets.salvageCommercialHint}</div>
          </div>

          <div>
            <label htmlFor="fa-asset-acc" className="block font-medium mb-1">{t.fixedAssets.assetAcc}</label>
            <AccountCombobox id="fa-asset-acc" size="md" accounts={assetAccs} value={assetAccountId} onChange={setAssetAccountId} language={language} className="w-full" />
          </div>

          <div>
            <label htmlFor="fa-accum-acc" className="block font-medium mb-1">{t.fixedAssets.accumAcc}</label>
            <AccountCombobox id="fa-accum-acc" size="md" accounts={accumAccs} value={accumDepAccountId} onChange={setAccumDepAccountId} language={language} className="w-full" />
          </div>

          <div>
            <label htmlFor="fa-exp-acc" className="block font-medium mb-1">{t.fixedAssets.expAcc}</label>
            <AccountCombobox id="fa-exp-acc" size="md" accounts={expAccs} value={depExpenseAccountId} onChange={setDepExpenseAccountId} language={language} className="w-full" />
          </div>

          <div>
            <label htmlFor="fa-proj" className="block font-medium mb-1">{t.journals.lineProject}</label>
            <SearchableSelect id="fa-proj" size="md" allowEmpty emptyLabel="-" placeholder="-" options={projectOptions} value={projectId} onChange={setProjectId} language={language} dropdownMinWidth={240} />
          </div>
        </div>
      </form>
    </ModalShell>
  );
}
