"use client";

import React, { useState } from "react";
import { ModalShell } from "@/components/ui/ModalShell";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { apiFetch } from "@/lib/api";
import { getDictionary } from "@/i18n";
import type { CoaTemplateSummaryDto, CompanyDto, Language } from "@/types/accounting";

interface Props {
  mode: "template" | "copy" | null;
  companyId: string;
  language: Language;
  templates: CoaTemplateSummaryDto[];
  companies: CompanyDto[];
  onClose: () => void;
  onCompleted: () => Promise<void>;
}

export function CoaImportToolsDialog({
  mode,
  companyId,
  language,
  templates,
  companies,
  onClose,
  onCompleted,
}: Props) {
  const t = getDictionary(language);

  const otherCompanies = companies.filter((c) => c.id !== companyId);
  const [templateId, setTemplateId] = useState("");
  const [sourceCompanyId, setSourceCompanyId] = useState("");
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);

  const activeTemplateId = templates.some((x) => x.id === templateId)
    ? templateId
    : (templates[0]?.id ?? "");
  const activeSourceCompanyId = otherCompanies.some((c) => c.id === sourceCompanyId)
    ? sourceCompanyId
    : (otherCompanies[0]?.id ?? "");

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError("");
    try {
      if (mode === "template") {
        await apiFetch("/accounts/apply-template", {
          method: "POST",
          companyId,
          body: JSON.stringify({ templateId: activeTemplateId }),
        });
      } else if (mode === "copy") {
        await apiFetch("/accounts/copy-from-company", {
          method: "POST",
          companyId,
          body: JSON.stringify({ sourceCompanyId: activeSourceCompanyId }),
        });
      }
      await onCompleted();
      onClose();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setSaving(false);
    }
  };

  return (
    <ModalShell
      open={Boolean(mode)}
      onClose={onClose}
      size="md"
      closeLabel={t.companies.cancel}
      title={mode === "template" ? t.coa.applyTemplate : t.coa.copyFromCompany}
      footer={
        <>
          <button
            type="button"
            onClick={onClose}
            className="h-9 px-3 rounded-md border border-[#cbd5e1] bg-white text-[#334155]"
          >
            {t.companies.cancel}
          </button>
          <button
            type="submit"
            form="coa-tools-form"
            disabled={saving}
            className="h-9 px-4 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white font-semibold"
          >
            {mode === "template" ? t.coa.executeApply : t.coa.executeCopy}
          </button>
        </>
      }
    >
      <form id="coa-tools-form" onSubmit={handleSubmit} className="space-y-3">
        {error && <AlertBanner tone="error">{error}</AlertBanner>}

        {mode === "template" ? (
          <div>
            <label htmlFor="tpl-select" className="block font-medium text-[#334155] mb-1">
              {t.coa.selectTemplate}
            </label>
            <select
              id="tpl-select"
              required
              value={activeTemplateId}
              onChange={(e) => setTemplateId(e.target.value)}
              className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white"
            >
              {templates.map((tpl) => (
                <option key={tpl.id} value={tpl.id}>
                  {language === "zh" ? tpl.nameZh : tpl.nameId} ({tpl.itemsCount})
                </option>
              ))}
            </select>
            {templates.find((x) => x.id === activeTemplateId) && (
              <p className="mt-2 text-[11px] text-[#475569]">
                {language === "zh"
                  ? templates.find((x) => x.id === activeTemplateId)?.descriptionZh
                  : templates.find((x) => x.id === activeTemplateId)?.descriptionId}
              </p>
            )}
          </div>
        ) : (
          <div>
            <label htmlFor="src-co-select" className="block font-medium text-[#334155] mb-1">
              {t.coa.selectSourceCompany}
            </label>
            <select
              id="src-co-select"
              required
              value={activeSourceCompanyId}
              onChange={(e) => setSourceCompanyId(e.target.value)}
              className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white"
            >
              {otherCompanies.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.code} - {language === "zh" && c.nameZh ? c.nameZh : c.name}
                </option>
              ))}
            </select>
          </div>
        )}
      </form>
    </ModalShell>
  );
}
