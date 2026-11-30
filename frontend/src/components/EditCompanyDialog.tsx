"use client";

import React, { useState } from "react";
import { Pencil } from "lucide-react";
import { ModalShell } from "@/components/ui/ModalShell";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { useToast } from "@/context/ToastContext";
import { apiFetch } from "@/lib/api";
import { getDictionary } from "@/i18n";
import type { CompanyDto, IndustryType, Language, TaxRegime } from "@/types/accounting";

interface Props {
  company: CompanyDto;
  fiscalYear: number;
  language: Language;
  onUpdated: () => Promise<void>;
}

export function EditCompanyDialog({ company, fiscalYear, language, onUpdated }: Props) {
  const t = getDictionary(language);
  const { showToast } = useToast();
  const [open, setOpen] = useState(false);

  const [name, setName] = useState(company.name);
  const [nameZh, setNameZh] = useState(company.nameZh ?? "");
  const [npwp, setNpwp] = useState(company.npwp);
  const [industryType, setIndustryType] = useState<IndustryType>(company.industryType);
  const [taxRegime, setTaxRegime] = useState<TaxRegime>(company.taxRegime);
  const [umkmStartYear, setUmkmStartYear] = useState(String(company.umkmStartYear ?? fiscalYear));
  const [isPkp, setIsPkp] = useState(company.isPkp);
  const [requireClientReview, setRequireClientReview] = useState(company.requireClientReview);
  const [openingBalanceDate, setOpeningBalanceDate] = useState(company.openingBalanceDate);
  const [address, setAddress] = useState(company.address);
  const [city, setCity] = useState(company.city ?? "Jakarta");
  const [signatoryName, setSignatoryName] = useState(company.signatoryName ?? "");
  const [signatoryTitleId, setSignatoryTitleId] = useState(company.signatoryTitleId ?? "Direktur Utama");
  const [signatoryTitleZh, setSignatoryTitleZh] = useState(company.signatoryTitleZh ?? "总经理");
  const [isActive, setIsActive] = useState(company.isActive);
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);

  const openModal = () => {
    setName(company.name);
    setNameZh(company.nameZh ?? "");
    setNpwp(company.npwp);
    setIndustryType(company.industryType);
    setTaxRegime(company.taxRegime);
    setUmkmStartYear(String(company.umkmStartYear ?? fiscalYear));
    setIsPkp(company.isPkp);
    setRequireClientReview(company.requireClientReview);
    setOpeningBalanceDate(company.openingBalanceDate);
    setAddress(company.address);
    setCity(company.city ?? "Jakarta");
    setSignatoryName(company.signatoryName ?? "");
    setSignatoryTitleId(company.signatoryTitleId ?? "Direktur Utama");
    setSignatoryTitleZh(company.signatoryTitleZh ?? "总经理");
    setIsActive(company.isActive);
    setError("");
    setOpen(true);
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError("");
    try {
      await apiFetch(`/companies/${company.id}`, {
        method: "PUT",
        body: JSON.stringify({
          name,
          nameZh: nameZh.trim() || null,
          npwp,
          industryType,
          isPkp,
          taxRegime,
          umkmStartYear: taxRegime === "UmkmFinalPp55" ? Number(umkmStartYear) || fiscalYear : null,
          requireClientReview,
          openingBalanceDate,
          address,
          city: city.trim() || "Jakarta",
          signatoryName: signatoryName.trim(),
          signatoryTitleId: signatoryTitleId.trim() || "Direktur Utama",
          signatoryTitleZh: signatoryTitleZh.trim() || "总经理",
          isActive,
        }),
      });
      await onUpdated();
      showToast(t.auditUx.companySavedToast, "success");
      setOpen(false);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setSaving(false);
    }
  };

  const formId = `edit-co-form-${company.id}`;

  return (
    <>
      <button type="button" onClick={openModal} className="inline-flex items-center gap-1 px-2 py-1 rounded text-[11px] font-medium border border-[#cbd5e1] bg-white text-[#334155] hover:bg-[#f1f5f9]">
        <Pencil className="w-3 h-3" aria-hidden="true" />
        <span>{t.settings.editCompany}</span>
      </button>

      <ModalShell
        open={open}
        onClose={() => setOpen(false)}
        size="xl"
        closeLabel={t.companies.cancel}
        title={<span>{t.settings.editCompany}: <span className="font-mono-num text-[#1e3a8a]">{company.code}</span></span>}
        footer={
          <>
            <button type="button" onClick={() => setOpen(false)} className="h-9 px-3 rounded-md border border-[#cbd5e1] text-[#334155] hover:bg-[#f1f5f9]">{t.companies.cancel}</button>
            <button type="submit" form={formId} disabled={saving} className="h-9 px-4 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white font-semibold disabled:opacity-60">
              {saving ? t.settings.savingBtn : t.companies.saveCompany}
            </button>
          </>
        }
      >
        <form id={formId} method="post" onSubmit={handleSubmit} className="space-y-3 text-left">
          {error && <AlertBanner tone="error">{error}</AlertBanner>}

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label htmlFor={`ec-name-${company.id}`} className="block font-medium text-[#334155] mb-1">{t.companies.name} *</label>
              <input id={`ec-name-${company.id}`} name="name" required value={name} onChange={(e) => setName(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
            </div>
            <div>
              <label htmlFor={`ec-zh-${company.id}`} className="block font-medium text-[#334155] mb-1">{t.companies.nameZh}</label>
              <input id={`ec-zh-${company.id}`} name="nameZh" value={nameZh} onChange={(e) => setNameZh(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <div>
              <label htmlFor={`ec-npwp-${company.id}`} className="block font-medium text-[#334155] mb-1">{t.companies.npwp} *</label>
              <input id={`ec-npwp-${company.id}`} name="npwp" required spellCheck={false} autoCorrect="off" autoCapitalize="none" value={npwp} onChange={(e) => setNpwp(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
            </div>
            <div>
              <label htmlFor={`ec-city-${company.id}`} className="block font-medium text-[#334155] mb-1">{t.companySignatory.cityLabel}</label>
              <input id={`ec-city-${company.id}`} name="city" value={city} onChange={(e) => setCity(e.target.value)} placeholder={t.companySignatory.cityPlaceholder} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
            </div>
            <div>
              <label htmlFor={`ec-ob-${company.id}`} className="block font-medium text-[#334155] mb-1">{t.companies.openingDate}</label>
              <input id={`ec-ob-${company.id}`} name="openingBalanceDate" type="date" required value={openingBalanceDate} onChange={(e) => setOpeningBalanceDate(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
            </div>
          </div>

          <div className={`grid grid-cols-1 ${taxRegime === "UmkmFinalPp55" ? "sm:grid-cols-3" : "sm:grid-cols-2"} gap-3`}>
            <div>
              <label htmlFor={`ec-ind-${company.id}`} className="block font-medium text-[#334155] mb-1">{t.companies.industry}</label>
              <select id={`ec-ind-${company.id}`} name="industryType" value={industryType} onChange={(e) => setIndustryType(e.target.value as IndustryType)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
                <option value="PropertyConstruction">{t.industries.PropertyConstruction}</option>
                <option value="Manufacturing">{t.industries.Manufacturing}</option>
                <option value="Trading">{t.industries.Trading}</option>
                <option value="Service">{t.industries.Service}</option>
                <option value="FoodAndBeverage">{t.industries.FoodAndBeverage}</option>
                <option value="Other">{t.industries.Other}</option>
              </select>
            </div>
            <div>
              <label htmlFor={`ec-reg-${company.id}`} className="block font-medium text-[#334155] mb-1">{t.companies.taxRegime}</label>
              <select id={`ec-reg-${company.id}`} name="taxRegime" value={taxRegime} onChange={(e) => setTaxRegime(e.target.value as TaxRegime)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
                <option value="GeneralArt17">{t.regimes.GeneralArt17}</option>
                <option value="UmkmFinalPp55">{t.regimes.UmkmFinalPp55}</option>
                <option value="DominantFinalArt4_2">{t.regimes.DominantFinalArt4_2}</option>
              </select>
            </div>
            {taxRegime === "UmkmFinalPp55" && (
              <div>
                <label htmlFor={`ec-umkm-${company.id}`} className="block font-medium text-[#334155] mb-1">{t.auditUx.umkmStartYearLabel}</label>
                <input id={`ec-umkm-${company.id}`} name="umkmStartYear" type="number" min={2018} max={2050} value={umkmStartYear} onChange={(e) => setUmkmStartYear(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
              </div>
            )}
          </div>

          <div className="flex flex-wrap gap-4 pt-1">
            <div className="flex items-center gap-2">
              <input id={`ec-pkp-${company.id}`} name="isPkp" type="checkbox" checked={isPkp} onChange={(e) => setIsPkp(e.target.checked)} />
              <label htmlFor={`ec-pkp-${company.id}`} className="text-[#0f172a]">{t.companies.pkpYes}</label>
            </div>
            <div className="flex items-center gap-2">
              <input id={`ec-rev-${company.id}`} name="requireClientReview" type="checkbox" checked={requireClientReview} onChange={(e) => setRequireClientReview(e.target.checked)} />
              <label htmlFor={`ec-rev-${company.id}`} className="text-[#0f172a]">{t.companies.reviewRequired}</label>
            </div>
            <div className="flex items-center gap-2">
              <input id={`ec-act-${company.id}`} name="isActive" type="checkbox" checked={isActive} onChange={(e) => setIsActive(e.target.checked)} />
              <label htmlFor={`ec-act-${company.id}`} className="text-[#0f172a]">{t.crud.companyActiveLabel}</label>
            </div>
          </div>

          <div>
            <label htmlFor={`ec-addr-${company.id}`} className="block font-medium text-[#334155] mb-1">{t.companies.address}</label>
            <textarea id={`ec-addr-${company.id}`} name="address" rows={2} autoComplete="street-address" value={address} onChange={(e) => setAddress(e.target.value)} className="w-full p-2 border border-[#cbd5e1] rounded-md" />
          </div>

          <fieldset className="border-t border-[#e2e8f0] pt-3 space-y-2">
            <legend className="text-[11px] font-semibold text-[#1e3a8a] pr-2">{t.companySignatory.sectionTitle}</legend>
            <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
              <div>
                <label htmlFor={`ec-sig-${company.id}`} className="block font-medium text-[#334155] mb-1">{t.companySignatory.signatoryNameLabel}</label>
                <input id={`ec-sig-${company.id}`} name="signatoryName" value={signatoryName} onChange={(e) => setSignatoryName(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
              </div>
              <div>
                <label htmlFor={`ec-sig-id-${company.id}`} className="block font-medium text-[#334155] mb-1">{t.companySignatory.signatoryTitleIdLabel}</label>
                <input id={`ec-sig-id-${company.id}`} name="signatoryTitleId" value={signatoryTitleId} onChange={(e) => setSignatoryTitleId(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
              </div>
              <div>
                <label htmlFor={`ec-sig-zh-${company.id}`} className="block font-medium text-[#334155] mb-1">{t.companySignatory.signatoryTitleZhLabel}</label>
                <input id={`ec-sig-zh-${company.id}`} name="signatoryTitleZh" value={signatoryTitleZh} onChange={(e) => setSignatoryTitleZh(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
              </div>
            </div>
          </fieldset>
        </form>
      </ModalShell>
    </>
  );
}
