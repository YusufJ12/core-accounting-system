"use client";

import React, { useState } from "react";
import { Plus } from "lucide-react";
import { ModalShell } from "@/components/ui/ModalShell";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { useToast } from "@/context/ToastContext";
import { apiFetch } from "@/lib/api";
import { getDictionary } from "@/i18n";
import type { CreateCompanyRequest, IndustryType, Language, TaxRegime } from "@/types/accounting";

interface Props {
  fiscalYear: number;
  language: Language;
  onCreated: () => Promise<void>;
}

export function AddCompanyDialog({ fiscalYear, language, onCreated }: Props) {
  const t = getDictionary(language);
  const { showToast } = useToast();
  const [open, setOpen] = useState(false);

  const [code, setCode] = useState("");
  const [name, setName] = useState("");
  const [nameZh, setNameZh] = useState("");
  const [npwp, setNpwp] = useState("");
  const [industryType, setIndustryType] = useState<IndustryType>("Trading");
  const [taxRegime, setTaxRegime] = useState<TaxRegime>("GeneralArt17");
  const [umkmStartYear, setUmkmStartYear] = useState(String(fiscalYear));
  const [isPkp, setIsPkp] = useState(true);
  const [requireClientReview, setRequireClientReview] = useState(true);
  const [openingBalanceDate, setOpeningBalanceDate] = useState(`${fiscalYear}-01-01`);
  const [address, setAddress] = useState("");
  const [city, setCity] = useState("Jakarta");
  const [signatoryName, setSignatoryName] = useState("");
  const [signatoryTitleId, setSignatoryTitleId] = useState("Direktur Utama");
  const [signatoryTitleZh, setSignatoryTitleZh] = useState("董事长 / 总经理");
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);

  const openModal = () => {
    setError("");
    setOpeningBalanceDate(`${fiscalYear}-01-01`);
    setUmkmStartYear(String(fiscalYear));
    setOpen(true);
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError("");
    try {
      const payload: CreateCompanyRequest = {
        code,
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
      };
      await apiFetch("/companies", { method: "POST", body: JSON.stringify(payload) });
      await onCreated();
      showToast(t.auditUx.companySavedToast, "success");
      setCode("");
      setName("");
      setNameZh("");
      setNpwp("");
      setAddress("");
      setSignatoryName("");
      setOpen(false);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setSaving(false);
    }
  };

  return (
    <>
      <button type="button" onClick={openModal} className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white text-xs font-semibold">
        <Plus className="w-4 h-4" aria-hidden="true" />
        <span>{t.companies.addCompany}</span>
      </button>

      <ModalShell
        open={open}
        onClose={() => setOpen(false)}
        size="xl"
        closeLabel={t.companies.cancel}
        title={t.companies.addCompany}
        footer={
          <>
            <button type="button" onClick={() => setOpen(false)} className="h-9 px-3 rounded-md border border-[#cbd5e1] text-[#334155] hover:bg-[#f1f5f9]">{t.companies.cancel}</button>
            <button type="submit" form="add-company-form" disabled={saving} className="h-9 px-4 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white font-semibold disabled:opacity-60">{t.companies.saveCompany}</button>
          </>
        }
      >
        <form id="add-company-form" onSubmit={handleSubmit} className="space-y-3">
          {error && <AlertBanner tone="error">{error}</AlertBanner>}

          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <div>
              <label htmlFor="co-code" className="block font-medium text-[#334155] mb-1">{t.companies.code} *</label>
              <input id="co-code" name="code" required autoCorrect="off" autoCapitalize="none" spellCheck={false} value={code} onChange={(e) => setCode(e.target.value.toUpperCase())} placeholder="CKP" className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
            </div>
            <div>
              <label htmlFor="co-npwp" className="block font-medium text-[#334155] mb-1">{t.companies.npwp} *</label>
              <input id="co-npwp" name="npwp" required autoCorrect="off" autoCapitalize="none" spellCheck={false} value={npwp} onChange={(e) => setNpwp(e.target.value)} placeholder="01.234.567.8-508.000" className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
            </div>
            <div>
              <label htmlFor="co-city" className="block font-medium text-[#334155] mb-1">{t.companySignatory.cityLabel}</label>
              <input id="co-city" value={city} onChange={(e) => setCity(e.target.value)} placeholder={t.companySignatory.cityPlaceholder} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label htmlFor="co-name" className="block font-medium text-[#334155] mb-1">{t.companies.name} *</label>
              <input id="co-name" name="name" required value={name} onChange={(e) => setName(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
            </div>
            <div>
              <label htmlFor="co-name-zh" className="block font-medium text-[#334155] mb-1">{t.companies.nameZh}</label>
              <input id="co-name-zh" name="nameZh" value={nameZh} onChange={(e) => setNameZh(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
            </div>
          </div>

          <div className={`grid grid-cols-1 ${taxRegime === "UmkmFinalPp55" ? "sm:grid-cols-4" : "sm:grid-cols-3"} gap-3 items-end`}>
            <div>
              <label htmlFor="co-industry" className="block font-medium text-[#334155] mb-1">{t.companies.industry}</label>
              <select id="co-industry" value={industryType} onChange={(e) => setIndustryType(e.target.value as IndustryType)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
                <option value="PropertyConstruction">{t.industries.PropertyConstruction}</option>
                <option value="Manufacturing">{t.industries.Manufacturing}</option>
                <option value="Trading">{t.industries.Trading}</option>
                <option value="Service">{t.industries.Service}</option>
                <option value="FoodAndBeverage">{t.industries.FoodAndBeverage}</option>
                <option value="Other">{t.industries.Other}</option>
              </select>
            </div>
            <div>
              <label htmlFor="co-regime" className="block font-medium text-[#334155] mb-1">{t.companies.taxRegime}</label>
              <select id="co-regime" value={taxRegime} onChange={(e) => setTaxRegime(e.target.value as TaxRegime)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
                <option value="GeneralArt17">{t.regimes.GeneralArt17}</option>
                <option value="UmkmFinalPp55">{t.regimes.UmkmFinalPp55}</option>
                <option value="DominantFinalArt4_2">{t.regimes.DominantFinalArt4_2}</option>
              </select>
            </div>
            {taxRegime === "UmkmFinalPp55" && (
              <div>
                <label htmlFor="co-umkm-yr" className="block font-medium text-[#334155] mb-1">{t.auditUx.umkmStartYearLabel}</label>
                <input id="co-umkm-yr" type="number" min={2018} max={2050} value={umkmStartYear} onChange={(e) => setUmkmStartYear(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
              </div>
            )}
            <div>
              <label htmlFor="co-date" className="block font-medium text-[#334155] mb-1">{t.companies.openingDate}</label>
              <input id="co-date" type="date" required value={openingBalanceDate} onChange={(e) => setOpeningBalanceDate(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
            </div>
          </div>

          <div className="flex flex-wrap gap-4 pt-1">
            <label className="inline-flex items-center gap-2 text-[#0f172a]">
              <input type="checkbox" checked={isPkp} onChange={(e) => setIsPkp(e.target.checked)} />
              <span>{t.companies.pkpYes}</span>
            </label>
            <label className="inline-flex items-center gap-2 text-[#0f172a]">
              <input type="checkbox" checked={requireClientReview} onChange={(e) => setRequireClientReview(e.target.checked)} />
              <span>{t.companies.reviewRequired}</span>
            </label>
          </div>

          <div>
            <label htmlFor="co-address" className="block font-medium text-[#334155] mb-1">{t.companies.address}</label>
            <input id="co-address" name="address" value={address} onChange={(e) => setAddress(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
          </div>

          <fieldset className="border-t border-[#e2e8f0] pt-3 space-y-2">
            <legend className="text-[11px] font-semibold text-[#1e3a8a] pr-2">{t.companySignatory.sectionTitle}</legend>
            <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
              <div>
                <label htmlFor="co-sig-name" className="block font-medium text-[#334155] mb-1">{t.companySignatory.signatoryNameLabel}</label>
                <input id="co-sig-name" value={signatoryName} onChange={(e) => setSignatoryName(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
              </div>
              <div>
                <label htmlFor="co-sig-id" className="block font-medium text-[#334155] mb-1">{t.companySignatory.signatoryTitleIdLabel}</label>
                <input id="co-sig-id" value={signatoryTitleId} onChange={(e) => setSignatoryTitleId(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
              </div>
              <div>
                <label htmlFor="co-sig-zh" className="block font-medium text-[#334155] mb-1">{t.companySignatory.signatoryTitleZhLabel}</label>
                <input id="co-sig-zh" value={signatoryTitleZh} onChange={(e) => setSignatoryTitleZh(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
              </div>
            </div>
          </fieldset>
        </form>
      </ModalShell>
    </>
  );
}
