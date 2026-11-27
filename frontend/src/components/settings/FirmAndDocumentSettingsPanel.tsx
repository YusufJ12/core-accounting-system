"use client";

import React, { useState } from "react";
import { Eye } from "lucide-react";
import { apiFetch } from "@/lib/api";
import { getDictionary } from "@/i18n";
import { DocumentPreviewModal } from "@/components/reports/DocumentPreviewModal";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { useToast } from "@/context/ToastContext";
import { toUpdateSettingsPayload } from "@/components/settings/AppAndSessionSettingsPanel";
import type { Language, SystemSettingsDto, UpdateSystemSettingsRequest } from "@/types/accounting";

interface Props {
  initial: SystemSettingsDto;
  isSupervisor: boolean;
  companyId: string;
  language: Language;
  onSaved: (updated: SystemSettingsDto) => Promise<void>;
}

export function FirmAndDocumentSettingsPanel({
  initial,
  isSupervisor,
  companyId,
  language,
  onSaved,
}: Props) {
  const t = getDictionary(language);
  const { showToast } = useToast();
  const [form, setForm] = useState<UpdateSystemSettingsRequest>(() => toUpdateSettingsPayload(initial));
  const [saving, setSaving] = useState(false);
  const [statusMsg, setStatusMsg] = useState("");
  const [errorMsg, setErrorMsg] = useState("");
  const [previewOpen, setPreviewOpen] = useState(false);

  const setField = <K extends keyof UpdateSystemSettingsRequest>(key: K, val: UpdateSystemSettingsRequest[K]) => {
    setForm((prev) => ({ ...prev, [key]: val }));
    if (statusMsg) setStatusMsg("");
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!isSupervisor) return;
    setSaving(true);
    setStatusMsg("");
    setErrorMsg("");
    try {
      const updated = await apiFetch<SystemSettingsDto>("/system-settings", {
        method: "PUT",
        body: JSON.stringify({
          ...form,
          systemAnnouncementId: form.systemAnnouncementId?.trim() || null,
          systemAnnouncementZh: form.systemAnnouncementZh?.trim() || null,
        }),
      });
      await onSaved(updated);
      setStatusMsg(t.settings.masterSaved);
      showToast(t.settings.masterSaved, "success");
    } catch (err) {
      setErrorMsg(err instanceof Error ? err.message : "Error");
    } finally {
      setSaving(false);
    }
  };

  const previewLang = form.defaultExportLangMode === "bilingual" ? "bilingual" : language;

  return (
    <>
      <form
        method="post"
        aria-labelledby="firm-footer-heading"
        onSubmit={handleSubmit}
        className="bg-white border border-[#e2e8f0] rounded-md p-4 space-y-4 text-xs"
      >
        <div className="flex flex-wrap items-center justify-between gap-2">
          <h2 id="firm-footer-heading" className="text-sm font-semibold text-[#0f172a]">
            {t.settings.firmLegend}
          </h2>
          {companyId && (
            <button
              type="button"
              onClick={() => setPreviewOpen(true)}
              className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md border border-[#1e3a8a] text-[#1e3a8a] bg-white hover:bg-[#eff6ff] font-semibold"
            >
              <Eye className="w-3.5 h-3.5" aria-hidden="true" />
              <span>{t.docSettings.previewLetterheadBtn}</span>
            </button>
          )}
        </div>

        {!isSupervisor && (
          <div className="p-2.5 rounded-md bg-slate-50 border border-[#cbd5e1] text-[#334155]">
            {t.settings.supervisorOnlyNote}
          </div>
        )}
        {errorMsg && <AlertBanner tone="error">{errorMsg}</AlertBanner>}
        {statusMsg && <AlertBanner tone="success">{statusMsg}</AlertBanner>}

        <fieldset disabled={!isSupervisor} className="space-y-3">
          <legend className="font-semibold text-[#0f172a] pb-1">{t.settings.firmLegend}</legend>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label htmlFor="ms-firm-id" className="block font-medium text-[#334155] mb-1">{t.settings.firmNameIdLabel} *</label>
              <input id="ms-firm-id" name="firmNameId" required autoComplete="organization" value={form.firmNameId} onChange={(e) => setField("firmNameId", e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
            </div>
            <div>
              <label htmlFor="ms-firm-zh" className="block font-medium text-[#334155] mb-1">{t.settings.firmNameZhLabel}</label>
              <input id="ms-firm-zh" name="firmNameZh" value={form.firmNameZh} onChange={(e) => setField("firmNameZh", e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
            </div>
            <div>
              <label htmlFor="ms-lic" className="block font-medium text-[#334155] mb-1">{t.settings.firmLicenseLabel}</label>
              <input id="ms-lic" name="firmLicenseNo" spellCheck={false} value={form.firmLicenseNo} onChange={(e) => setField("firmLicenseNo", e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
            </div>
            <div>
              <label htmlFor="ms-fnpwp" className="block font-medium text-[#334155] mb-1">{t.settings.firmNpwpLabel}</label>
              <input id="ms-fnpwp" name="firmNpwp" spellCheck={false} value={form.firmNpwp} onChange={(e) => setField("firmNpwp", e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
            </div>
            <div>
              <label htmlFor="ms-femail" className="block font-medium text-[#334155] mb-1">{t.settings.firmEmailLabel}</label>
              <input id="ms-femail" name="firmEmail" type="email" autoComplete="email" spellCheck={false} value={form.firmEmail} onChange={(e) => setField("firmEmail", e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
            </div>
            <div>
              <label htmlFor="ms-fphone" className="block font-medium text-[#334155] mb-1">{t.settings.firmPhoneLabel}</label>
              <input id="ms-fphone" name="firmPhone" autoComplete="tel" value={form.firmPhone} onChange={(e) => setField("firmPhone", e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
            </div>
          </div>
          <div>
            <label htmlFor="ms-faddr" className="block font-medium text-[#334155] mb-1">{t.settings.firmAddressLabel}</label>
            <textarea id="ms-faddr" name="firmAddress" rows={2} autoComplete="street-address" value={form.firmAddress} onChange={(e) => setField("firmAddress", e.target.value)} className="w-full p-2 border border-[#cbd5e1] rounded-md" />
          </div>
        </fieldset>

        <fieldset disabled={!isSupervisor} className="space-y-3 pt-3 border-t border-[#e2e8f0]">
          <legend className="font-semibold text-[#0f172a] pb-1">{t.docSettings.sectionTitle}</legend>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 items-end">
            <div>
              <label htmlFor="ms-doc-lang" className="block font-medium text-[#334155] mb-1">{t.docSettings.exportLangModeLabel}</label>
              <select
                id="ms-doc-lang"
                value={form.defaultExportLangMode}
                onChange={(e) => setField("defaultExportLangMode", e.target.value as "auto" | "bilingual")}
                className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white"
              >
                <option value="auto">{t.docSettings.exportLangAuto}</option>
                <option value="bilingual">{t.docSettings.exportLangBilingual}</option>
              </select>
            </div>
            <div className="space-y-1.5 pb-0.5">
              <label className="flex items-center gap-2 text-[#0f172a]">
                <input type="checkbox" checked={form.showPdfAddresses} onChange={(e) => setField("showPdfAddresses", e.target.checked)} />
                <span>{t.docSettings.showPdfAddressesLabel}</span>
              </label>
              <label className="flex items-center gap-2 text-[#0f172a]">
                <input type="checkbox" checked={form.showPdfSignatureBlock} onChange={(e) => setField("showPdfSignatureBlock", e.target.checked)} />
                <span>{t.docSettings.showPdfSigLabel}</span>
              </label>
            </div>
          </div>
        </fieldset>

        <fieldset disabled={!isSupervisor} className="space-y-3 pt-3 border-t border-[#e2e8f0]">
          <legend className="font-semibold text-[#0f172a] pb-1">{t.settings.footerLegend}</legend>
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <div>
              <label htmlFor="ms-ft-id" className="block font-medium text-[#334155] mb-1">{t.settings.footerTextIdLabel}</label>
              <input id="ms-ft-id" name="footerTextId" value={form.footerTextId} onChange={(e) => setField("footerTextId", e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
            </div>
            <div>
              <label htmlFor="ms-ft-zh" className="block font-medium text-[#334155] mb-1">{t.settings.footerTextZhLabel}</label>
              <input id="ms-ft-zh" name="footerTextZh" value={form.footerTextZh} onChange={(e) => setField("footerTextZh", e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
            </div>
            <div>
              <label htmlFor="ms-sup" className="block font-medium text-[#334155] mb-1">{t.settings.supportContactLabel}</label>
              <input id="ms-sup" name="supportContact" spellCheck={false} value={form.supportContact} onChange={(e) => setField("supportContact", e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label htmlFor="ms-pdf-id" className="block font-medium text-[#334155] mb-1">{t.settings.pdfNoteIdLabel}</label>
              <input id="ms-pdf-id" name="pdfFooterNoteId" value={form.pdfFooterNoteId} onChange={(e) => setField("pdfFooterNoteId", e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
            </div>
            <div>
              <label htmlFor="ms-pdf-zh" className="block font-medium text-[#334155] mb-1">{t.settings.pdfNoteZhLabel}</label>
              <input id="ms-pdf-zh" name="pdfFooterNoteZh" value={form.pdfFooterNoteZh} onChange={(e) => setField("pdfFooterNoteZh", e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <div>
              <label htmlFor="ms-sig-name" className="block font-medium text-[#334155] mb-1">{t.settings.signatoryNameLabel}</label>
              <input id="ms-sig-name" name="defaultSignatoryName" value={form.defaultSignatoryName} onChange={(e) => setField("defaultSignatoryName", e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
            </div>
            <div>
              <label htmlFor="ms-sig-id" className="block font-medium text-[#334155] mb-1">{t.settings.signatoryTitleIdLabel}</label>
              <input id="ms-sig-id" name="defaultSignatoryTitleId" value={form.defaultSignatoryTitleId} onChange={(e) => setField("defaultSignatoryTitleId", e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
            </div>
            <div>
              <label htmlFor="ms-sig-zh" className="block font-medium text-[#334155] mb-1">{t.settings.signatoryTitleZhLabel}</label>
              <input id="ms-sig-zh" name="defaultSignatoryTitleZh" value={form.defaultSignatoryTitleZh} onChange={(e) => setField("defaultSignatoryTitleZh", e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
            </div>
          </div>
        </fieldset>

        {isSupervisor && (
          <div className="pt-3 border-t border-[#e2e8f0] flex justify-end">
            <button type="submit" disabled={saving} className="h-9 px-4 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white font-semibold disabled:opacity-60">
              {saving ? t.settings.savingBtn : t.settings.saveMasterBtn}
            </button>
          </div>
        )}
      </form>

      {companyId && (
        <DocumentPreviewModal
          open={previewOpen}
          companyId={companyId}
          pdfPath={`/exports/letterhead-preview/pdf?lang=${previewLang}`}
          fileName={`Kop_Dokumen_${previewLang}.pdf`}
          title={t.docSettings.previewLetterheadBtn}
          language={language}
          onClose={() => setPreviewOpen(false)}
        />
      )}
    </>
  );
}
