"use client";

import React, { useMemo, useState } from "react";
import { Plus, Trash2 } from "lucide-react";
import { ModalShell } from "@/components/ui/ModalShell";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { AccountCombobox } from "@/components/ui/AccountCombobox";
import { apiFetch } from "@/lib/api";
import { getDictionary } from "@/i18n";
import type { AccountDto, Language, WorksheetDirection, WorksheetTemplateDto } from "@/types/accounting";

interface ColDraft {
  key: string;
  headerId: string;
  headerZh: string;
  contraAccountId: string;
  direction: WorksheetDirection;
}

interface Props {
  open: boolean;
  editing: WorksheetTemplateDto | null;
  companyId: string;
  language: Language;
  accounts: AccountDto[];
  onClose: () => void;
  onSaved: () => void;
  onRequestDelete?: (tpl: WorksheetTemplateDto) => void;
}

export function WorksheetTemplateDialog({ open, editing, companyId, language, accounts, onClose, onSaved, onRequestDelete }: Props) {
  const t = getDictionary(language);
  const leafAccounts = useMemo(() => accounts.filter((a) => !a.isHeader && a.isActive), [accounts]);

  const [code, setCode] = useState(editing?.code ?? "");
  const [nameId, setNameId] = useState(editing?.nameId ?? "");
  const [nameZh, setNameZh] = useState(editing?.nameZh ?? "");
  const [primaryAccountId, setPrimaryAccountId] = useState(editing?.primaryAccountId ?? leafAccounts[0]?.id ?? "");
  const [isActive, setIsActive] = useState(editing?.isActive ?? true);
  const [columns, setColumns] = useState<ColDraft[]>(
    editing
      ? editing.columns.map((c) => ({
          key: c.id,
          headerId: c.headerId,
          headerZh: c.headerZh,
          contraAccountId: c.contraAccountId,
          direction: c.direction,
        }))
      : [{ key: "col-1", headerId: "", headerZh: "", contraAccountId: "", direction: "Outflow" }]
  );
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError("");
    try {
      const payload = {
        code,
        nameId,
        nameZh: nameZh || nameId,
        primaryAccountId,
        description: null,
        isActive,
        columns: columns
          .filter((c) => c.headerId.trim() && c.contraAccountId)
          .map((c) => ({
            headerId: c.headerId,
            headerZh: c.headerZh || c.headerId,
            contraAccountId: c.contraAccountId,
            direction: c.direction,
          })),
      };
      const url = editing ? `/worksheets/templates/${editing.id}` : "/worksheets/templates";
      await apiFetch(url, { method: editing ? "PUT" : "POST", companyId, body: JSON.stringify(payload) });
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
      size="2xl"
      closeLabel={t.companies.cancel}
      title={editing ? t.worksheets.manageTemplate : t.worksheets.newTemplate}
      footer={
        <div className="w-full flex flex-wrap items-center justify-between gap-2">
          <div>
            {editing && onRequestDelete && (
              <button
                type="button"
                onClick={() => { onClose(); onRequestDelete(editing); }}
                className="inline-flex items-center gap-1 h-9 px-3 rounded-md border border-red-300 text-[#b91c1c] bg-white hover:bg-red-50 text-xs font-medium"
              >
                <Trash2 className="w-3.5 h-3.5" aria-hidden="true" />
                <span>{t.crud.deleteTemplateBtn}</span>
              </button>
            )}
          </div>
          <div className="flex gap-2">
            <button type="button" onClick={onClose} className="h-9 px-3 rounded-md border border-[#cbd5e1] bg-white">
              {t.companies.cancel}
            </button>
            <button type="submit" form="ws-tpl-form" disabled={saving} className="h-9 px-3 rounded-md bg-[#1e3a8a] text-white font-semibold">
              {t.polish.saveBtn}
            </button>
          </div>
        </div>
      }
    >
      <form id="ws-tpl-form" onSubmit={handleSave} className="space-y-3">
        {error && <AlertBanner tone="error">{error}</AlertBanner>}
        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label htmlFor="ws-code" className="block font-medium mb-1">{t.companies.code}</label>
            <input id="ws-code" required disabled={Boolean(editing)} autoCorrect="off" autoCapitalize="none" spellCheck={false} value={code} onChange={(e) => setCode(e.target.value)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md font-mono-num" />
          </div>
          <div>
            <label htmlFor="ws-primary" className="block font-medium mb-1">{t.worksheets.primaryAccount}</label>
            <AccountCombobox
              id="ws-primary"
              size="md"
              accounts={leafAccounts}
              value={primaryAccountId}
              onChange={setPrimaryAccountId}
              language={language}
              className="w-full"
            />
          </div>
          <div>
            <label htmlFor="ws-name-id" className="block font-medium mb-1">{t.polish.nameIdGeneric}</label>
            <input id="ws-name-id" required value={nameId} onChange={(e) => setNameId(e.target.value)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md" />
          </div>
          <div>
            <label htmlFor="ws-name-zh" className="block font-medium mb-1">{t.polish.nameZhGeneric}</label>
            <input id="ws-name-zh" value={nameZh} onChange={(e) => setNameZh(e.target.value)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md" />
          </div>
        </div>

        <label className="inline-flex items-center gap-2 text-xs text-[#0f172a]">
          <input type="checkbox" checked={isActive} onChange={(e) => setIsActive(e.target.checked)} />
          <span>{t.crud.templateActiveLabel}</span>
        </label>

        <div className="space-y-2">
          {columns.map((col, idx) => (
            <div key={col.key} className="grid grid-cols-12 gap-2 items-center">
              <input
                aria-label={`${t.polish.headerIdPlaceholder} ${idx + 1}`}
                placeholder={t.polish.headerIdPlaceholder}
                value={col.headerId}
                onChange={(e) => setColumns((p) => p.map((x, i) => (i === idx ? { ...x, headerId: e.target.value } : x)))}
                className="col-span-3 h-8 px-2 border border-[#cbd5e1] rounded"
              />
              <input
                aria-label={`${t.polish.headerZhPlaceholder} ${idx + 1}`}
                placeholder={t.polish.headerZhPlaceholder}
                value={col.headerZh}
                onChange={(e) => setColumns((p) => p.map((x, i) => (i === idx ? { ...x, headerZh: e.target.value } : x)))}
                className="col-span-3 h-8 px-2 border border-[#cbd5e1] rounded"
              />
              <AccountCombobox
                ariaLabel={`${t.journals.lineAccount} ${idx + 1}`}
                size="sm"
                accounts={leafAccounts}
                value={col.contraAccountId}
                onChange={(val) => setColumns((p) => p.map((x, i) => (i === idx ? { ...x, contraAccountId: val } : x)))}
                language={language}
                allowEmpty
                emptyLabel={t.polish.contraAccountEmpty}
                className="col-span-3 w-full"
              />
              <select
                aria-label={`${t.coa.normalBalance} ${idx + 1}`}
                value={col.direction}
                onChange={(e) => setColumns((p) => p.map((x, i) => (i === idx ? { ...x, direction: e.target.value as WorksheetDirection } : x)))}
                className="col-span-2 h-8 px-1.5 border border-[#cbd5e1] rounded bg-white"
              >
                <option value="Outflow">{t.worksheets.outflowTag}</option>
                <option value="Inflow">{t.worksheets.inflowTag}</option>
              </select>
              <button type="button" aria-label={t.journals.deleteBtn} onClick={() => setColumns((p) => p.filter((_, i) => i !== idx))} className="col-span-1 p-1 text-[#b91c1c]">
                <Trash2 className="w-3.5 h-3.5" aria-hidden="true" />
              </button>
            </div>
          ))}
          <button
            type="button"
            onClick={() => setColumns((p) => [...p, { key: `${Date.now()}`, headerId: "", headerZh: "", contraAccountId: "", direction: "Outflow" }])}
            className="inline-flex items-center gap-1 h-8 px-2.5 rounded border border-[#cbd5e1] bg-white"
          >
            <Plus className="w-3.5 h-3.5" aria-hidden="true" />
            <span>{t.journals.addLine}</span>
          </button>
        </div>
      </form>
    </ModalShell>
  );
}
