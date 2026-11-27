"use client";

import React, { useState } from "react";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { BrandLogoFields } from "@/components/settings/BrandLogoFields";
import { useToast } from "@/context/ToastContext";
import { apiFetch } from "@/lib/api";
import { getDictionary } from "@/i18n";
import type { Language, SystemSettingsDto, UpdateSystemSettingsRequest } from "@/types/accounting";

interface Props {
  initial: SystemSettingsDto;
  isSupervisor: boolean;
  language: Language;
  onSaved: (updated: SystemSettingsDto) => Promise<void>;
}

const IDLE_MINUTES_OPTIONS = [0, 15, 30, 60, 120] as const;

export function toUpdateSettingsPayload(s: SystemSettingsDto): UpdateSystemSettingsRequest {
  return {
    appNameId: s.appNameId,
    appNameZh: s.appNameZh,
    appSubtitleId: s.appSubtitleId,
    appSubtitleZh: s.appSubtitleZh,
    brandShortCode: s.brandShortCode,
    firmNameId: s.firmNameId,
    firmNameZh: s.firmNameZh,
    firmLicenseNo: s.firmLicenseNo,
    firmNpwp: s.firmNpwp,
    firmAddress: s.firmAddress,
    firmEmail: s.firmEmail,
    firmPhone: s.firmPhone,
    footerTextId: s.footerTextId,
    footerTextZh: s.footerTextZh,
    supportContact: s.supportContact,
    pdfFooterNoteId: s.pdfFooterNoteId,
    pdfFooterNoteZh: s.pdfFooterNoteZh,
    defaultSignatoryName: s.defaultSignatoryName,
    defaultSignatoryTitleId: s.defaultSignatoryTitleId,
    defaultSignatoryTitleZh: s.defaultSignatoryTitleZh,
    defaultCurrencyCode: s.defaultCurrencyCode,
    defaultFiscalYear: s.defaultFiscalYear,
    fiscalYearMin: s.fiscalYearMin,
    fiscalYearMax: s.fiscalYearMax,
    showLoginDemoPanel: s.showLoginDemoPanel,
    defaultExportLangMode: s.defaultExportLangMode,
    showPdfAddresses: s.showPdfAddresses,
    showPdfSignatureBlock: s.showPdfSignatureBlock,
    idleTimeoutMinutes: s.idleTimeoutMinutes,
    systemAnnouncementId: s.systemAnnouncementId ?? "",
    systemAnnouncementZh: s.systemAnnouncementZh ?? "",
    appLogoDataUrl: s.appLogoDataUrl ?? null,
    faviconDataUrl: s.faviconDataUrl ?? null,
    updateLogos: true,
  };
}

export function AppAndSessionSettingsPanel({ initial, isSupervisor, language, onSaved }: Props) {
  const t = getDictionary(language);
  const { showToast } = useToast();
  const [form, setForm] = useState<UpdateSystemSettingsRequest>(() => toUpdateSettingsPayload(initial));
  const [saving, setSaving] = useState(false);
  const [statusMsg, setStatusMsg] = useState("");
  const [errorMsg, setErrorMsg] = useState("");

  const hasUnsavedLogos =
    (form.appLogoDataUrl ?? null) !== (initial.appLogoDataUrl ?? null) ||
    (form.faviconDataUrl ?? null) !== (initial.faviconDataUrl ?? null);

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

  return (
    <form
      method="post"
      aria-labelledby="branding-master-heading"
      onSubmit={handleSubmit}
      className="bg-white border border-[#e2e8f0] rounded-md p-4 space-y-4 text-xs"
    >
      <div>
        <h2 id="branding-master-heading" className="text-sm font-semibold text-[#0f172a]">
          {t.settings.appLegend}
        </h2>
        <p className="text-[#475569] mt-0.5">{t.settings.appDesc}</p>
      </div>

      {!isSupervisor && (
        <div className="p-2.5 rounded-md bg-slate-50 border border-[#cbd5e1] text-[#334155]">
          {t.settings.supervisorOnlyNote}
        </div>
      )}
      {errorMsg && <AlertBanner tone="error">{errorMsg}</AlertBanner>}
      {statusMsg && <AlertBanner tone="success">{statusMsg}</AlertBanner>}

      <fieldset disabled={!isSupervisor} className="space-y-3">
        <legend className="sr-only">{t.settings.appLegend}</legend>

        <BrandLogoFields
          language={language}
          brandShortCode={form.brandShortCode}
          appLogoDataUrl={form.appLogoDataUrl ?? null}
          faviconDataUrl={form.faviconDataUrl ?? null}
          disabled={!isSupervisor}
          onChangeLogo={(val) => setField("appLogoDataUrl", val)}
          onChangeFavicon={(val) => setField("faviconDataUrl", val)}
          onError={(msg) => setErrorMsg(msg)}
        />
        {hasUnsavedLogos && <AlertBanner tone="info">{t.picker.unsavedLogoHint}</AlertBanner>}

        <div className="grid grid-cols-1 sm:grid-cols-5 gap-3">
          <div className="sm:col-span-2">
            <label htmlFor="ms-app-id" className="block font-medium text-[#334155] mb-1">{t.settings.appNameIdLabel} *</label>
            <input id="ms-app-id" name="appNameId" required value={form.appNameId} onChange={(e) => setField("appNameId", e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
          </div>
          <div className="sm:col-span-2">
            <label htmlFor="ms-app-zh" className="block font-medium text-[#334155] mb-1">{t.settings.appNameZhLabel}</label>
            <input id="ms-app-zh" name="appNameZh" value={form.appNameZh} onChange={(e) => setField("appNameZh", e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
          </div>
          <div>
            <label htmlFor="ms-badge" className="block font-medium text-[#334155] mb-1">{t.settings.brandCodeLabel}</label>
            <input id="ms-badge" name="brandShortCode" maxLength={4} spellCheck={false} autoCorrect="off" value={form.brandShortCode} onChange={(e) => setField("brandShortCode", e.target.value.toUpperCase())} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num uppercase" />
          </div>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label htmlFor="ms-sub-id" className="block font-medium text-[#334155] mb-1">{t.settings.appSubtitleIdLabel}</label>
            <input id="ms-sub-id" name="appSubtitleId" value={form.appSubtitleId} onChange={(e) => setField("appSubtitleId", e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
          </div>
          <div>
            <label htmlFor="ms-sub-zh" className="block font-medium text-[#334155] mb-1">{t.settings.appSubtitleZhLabel}</label>
            <input id="ms-sub-zh" name="appSubtitleZh" value={form.appSubtitleZh} onChange={(e) => setField("appSubtitleZh", e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
          </div>
        </div>

        <div className="grid grid-cols-2 sm:grid-cols-4 gap-3">
          <div>
            <label htmlFor="ms-curr" className="block font-medium text-[#334155] mb-1">{t.settings.currencyCodeLabel}</label>
            <input id="ms-curr" name="defaultCurrencyCode" maxLength={8} spellCheck={false} value={form.defaultCurrencyCode} onChange={(e) => setField("defaultCurrencyCode", e.target.value.toUpperCase())} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
          </div>
          <div>
            <label htmlFor="ms-fy-def" className="block font-medium text-[#334155] mb-1">{t.settings.defaultFiscalYearLabel}</label>
            <input id="ms-fy-def" name="defaultFiscalYear" type="number" value={form.defaultFiscalYear} onChange={(e) => setField("defaultFiscalYear", Number(e.target.value))} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
          </div>
          <div>
            <label htmlFor="ms-fy-min" className="block font-medium text-[#334155] mb-1">{t.settings.fiscalYearMinLabel}</label>
            <input id="ms-fy-min" name="fiscalYearMin" type="number" value={form.fiscalYearMin} onChange={(e) => setField("fiscalYearMin", Number(e.target.value))} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
          </div>
          <div>
            <label htmlFor="ms-fy-max" className="block font-medium text-[#334155] mb-1">{t.settings.fiscalYearMaxLabel}</label>
            <input id="ms-fy-max" name="fiscalYearMax" type="number" value={form.fiscalYearMax} onChange={(e) => setField("fiscalYearMax", Number(e.target.value))} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
          </div>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
          <div>
            <label htmlFor="ms-ann-id" className="block font-medium text-[#334155] mb-1">{t.settings.announcementIdLabel}</label>
            <input id="ms-ann-id" name="systemAnnouncementId" value={form.systemAnnouncementId ?? ""} onChange={(e) => setField("systemAnnouncementId", e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
          </div>
          <div>
            <label htmlFor="ms-ann-zh" className="block font-medium text-[#334155] mb-1">{t.settings.announcementZhLabel}</label>
            <input id="ms-ann-zh" name="systemAnnouncementZh" value={form.systemAnnouncementZh ?? ""} onChange={(e) => setField("systemAnnouncementZh", e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
          </div>
          <div>
            <label htmlFor="ms-idle" className="block font-medium text-[#334155] mb-1">{t.docSettings.idleTimeoutLabel}</label>
            <select
              id="ms-idle"
              value={String(form.idleTimeoutMinutes)}
              onChange={(e) => setField("idleTimeoutMinutes", Number(e.target.value))}
              className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white"
            >
              {IDLE_MINUTES_OPTIONS.map((m) => (
                <option key={m} value={String(m)}>
                  {t.docSettings.idleOptions[String(m) as keyof typeof t.docSettings.idleOptions]}
                </option>
              ))}
            </select>
          </div>
        </div>

        <div className="flex items-center gap-2 pt-1">
          <input id="ms-demo-toggle" name="showLoginDemoPanel" type="checkbox" checked={form.showLoginDemoPanel} onChange={(e) => setField("showLoginDemoPanel", e.target.checked)} />
          <label htmlFor="ms-demo-toggle" className="font-medium text-[#0f172a]">{t.settings.showDemoPanelLabel}</label>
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
  );
}
