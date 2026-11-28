"use client";

import React, { useState } from "react";
import { ModalShell } from "@/components/ui/ModalShell";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { useToast } from "@/context/ToastContext";
import { apiFetch } from "@/lib/api";
import { getDictionary } from "@/i18n";
import type { CompanyProjectDto, Language } from "@/types/accounting";

interface Props {
  open: boolean;
  editing: CompanyProjectDto | null;
  companyId: string;
  language: Language;
  onClose: () => void;
  onSaved: () => Promise<void>;
}

/** Modal form to create or edit a project, production line, or department cost center. */
export function ProjectFormDialog({ open, editing, companyId, language, onClose, onSaved }: Props) {
  const t = getDictionary(language);
  const { showToast } = useToast();

  const [code, setCode] = useState(editing?.code ?? "");
  const [nameId, setNameId] = useState(editing?.nameId ?? "");
  const [nameZh, setNameZh] = useState(editing?.nameZh ?? "");
  const [category, setCategory] = useState(editing?.category ?? "Proyek");
  const [isActive, setIsActive] = useState(editing?.isActive ?? true);
  const [formError, setFormError] = useState("");
  const [saving, setSaving] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setFormError("");
    try {
      if (editing) {
        await apiFetch(`/projects/${editing.id}`, {
          method: "PUT",
          companyId,
          body: JSON.stringify({
            nameId,
            nameZh: nameZh.trim() || null,
            category,
            isActive,
          }),
        });
      } else {
        await apiFetch("/projects", {
          method: "POST",
          companyId,
          body: JSON.stringify({
            code,
            nameId,
            nameZh: nameZh.trim() || null,
            category,
          }),
        });
      }
      await onSaved();
      showToast(t.auditUx.projectSavedToast, "success");
      onClose();
    } catch (err) {
      setFormError(err instanceof Error ? err.message : "Error");
    } finally {
      setSaving(false);
    }
  };

  return (
    <ModalShell
      open={open}
      onClose={onClose}
      size="md"
      closeLabel={t.companies.cancel}
      title={editing ? t.projects.editProject : t.projects.addProject}
      footer={
        <>
          <button type="button" onClick={onClose} className="h-9 px-3 rounded-md border border-[#cbd5e1] text-[#334155]">
            {t.companies.cancel}
          </button>
          <button type="submit" form="project-form" disabled={saving} className="h-9 px-4 rounded-md bg-[#1e3a8a] text-white font-semibold disabled:opacity-50">
            {t.projects.save}
          </button>
        </>
      }
    >
      <form id="project-form" onSubmit={handleSubmit} className="space-y-3">
        {formError && <AlertBanner tone="error">{formError}</AlertBanner>}
        <div className="grid grid-cols-2 gap-3">
          <div>
            <label htmlFor="pr-code" className="block font-medium text-[#334155] mb-1">{t.projects.code} *</label>
            <input id="pr-code" required disabled={Boolean(editing)} autoCorrect="off" autoCapitalize="none" spellCheck={false} value={code} onChange={(e) => setCode(e.target.value.toUpperCase())} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num disabled:bg-[#f1f5f9]" />
          </div>
          <div>
            <label htmlFor="pr-cat" className="block font-medium text-[#334155] mb-1">{t.projects.category}</label>
            <input id="pr-cat" required value={category} onChange={(e) => setCategory(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
          </div>
        </div>
        <div>
          <label htmlFor="pr-name-id" className="block font-medium text-[#334155] mb-1">{t.projects.nameId} *</label>
          <input id="pr-name-id" required value={nameId} onChange={(e) => setNameId(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
        </div>
        <div>
          <label htmlFor="pr-name-zh" className="block font-medium text-[#334155] mb-1">{t.projects.nameZh}</label>
          <input id="pr-name-zh" value={nameZh} onChange={(e) => setNameZh(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
        </div>
        {editing && (
          <label htmlFor="pr-active" className="inline-flex items-center gap-2 text-[#0f172a] pt-1">
            <input id="pr-active" type="checkbox" checked={isActive} onChange={(e) => setIsActive(e.target.checked)} />
            <span>{t.coa.active}</span>
          </label>
        )}
      </form>
    </ModalShell>
  );
}
