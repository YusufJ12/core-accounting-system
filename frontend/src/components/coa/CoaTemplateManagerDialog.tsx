"use client";

import React, { useEffect, useState } from "react";
import { Check, Copy, Pencil, Plus, Trash2 } from "lucide-react";
import { CoaTemplateEditorDialog } from "@/components/coa/CoaTemplateEditorDialog";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { ConfirmDialog } from "@/components/ui/ConfirmDialog";
import { ModalShell } from "@/components/ui/ModalShell";
import { useToast } from "@/context/ToastContext";
import { apiFetch } from "@/lib/api";
import { getDictionary } from "@/i18n";
import type {
  AccountDto,
  AccountTypeDto,
  CoaTemplateDetailDto,
  CoaTemplateSummaryDto,
  Language,
} from "@/types/accounting";

interface Props {
  open: boolean;
  companyId: string;
  language: Language;
  templates: CoaTemplateSummaryDto[];
  accountTypes: AccountTypeDto[];
  companyAccounts: AccountDto[];
  isSupervisor: boolean;
  onClose: () => void;
  onApplied: () => Promise<void>;
  onTemplatesChanged: () => Promise<void>;
}

export function CoaTemplateManagerDialog({
  open,
  companyId,
  language,
  templates,
  accountTypes,
  companyAccounts,
  isSupervisor,
  onClose,
  onApplied,
  onTemplatesChanged,
}: Props) {
  const t = getDictionary(language);
  const { showToast } = useToast();

  const [selectedId, setSelectedId] = useState("");
  const [detailState, setDetailState] = useState<{ id: string; data: CoaTemplateDetailDto } | null>(null);
  const [applying, setApplying] = useState(false);
  const [deleting, setDeleting] = useState(false);
  const [confirmDelete, setConfirmDelete] = useState(false);
  const [error, setError] = useState("");
  const [editorState, setEditorState] = useState<{ open: boolean; initial: CoaTemplateDetailDto | null }>({
    open: false,
    initial: null,
  });

  const activeId = templates.some((x) => x.id === selectedId) ? selectedId : (templates[0]?.id ?? "");
  const detail = detailState?.id === activeId ? detailState.data : null;

  useEffect(() => {
    if (!open || !activeId) return;
    let active = true;
    apiFetch<CoaTemplateDetailDto>(`/masters/coa-templates/${activeId}`)
      .then((res) => {
        if (active) {
          setDetailState({ id: activeId, data: res });
          setError("");
        }
      })
      .catch((err) => active && setError(err instanceof Error ? err.message : "Error"));
    return () => {
      active = false;
    };
  }, [open, activeId, templates]);

  const handleApply = async () => {
    if (!activeId) return;
    setApplying(true);
    setError("");
    try {
      await apiFetch("/accounts/apply-template", {
        method: "POST",
        companyId,
        body: JSON.stringify({ templateId: activeId }),
      });
      await onApplied();
      onClose();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setApplying(false);
    }
  };

  const handleDeleteTemplate = async () => {
    if (!detail || detail.isSystem) return;
    setDeleting(true);
    try {
      await apiFetch(`/masters/coa-templates/${detail.id}`, { method: "DELETE" });
      setConfirmDelete(false);
      showToast(t.rev29.tplDeletedToast, "success");
      setSelectedId("");
      await onTemplatesChanged();
    } catch (err) {
      setConfirmDelete(false);
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setDeleting(false);
    }
  };

  return (
    <>
      <ModalShell
        open={open}
        onClose={onClose}
        size="3xl"
        closeLabel={t.companies.cancel}
        title={t.rev29.tplManagerTitle}
        headerActions={
          isSupervisor && (
            <button
              type="button"
              onClick={() => setEditorState({ open: true, initial: null })}
              className="inline-flex items-center gap-1 h-8 px-2.5 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white text-xs font-semibold"
            >
              <Plus className="w-3.5 h-3.5" aria-hidden="true" />
              <span>{t.rev29.tplNewBtn}</span>
            </button>
          )
        }
        footer={
          <>
            <button type="button" onClick={onClose} className="h-9 px-3 rounded-md border border-[#cbd5e1] bg-white text-[#334155]">
              {t.companies.cancel}
            </button>
            <button
              type="button"
              disabled={!activeId || applying}
              onClick={() => void handleApply()}
              className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-[#1e3a8a] hover:bg-[#172554] disabled:opacity-50 text-white font-semibold"
            >
              <Check className="w-3.5 h-3.5" aria-hidden="true" />
              <span>{t.rev29.tplApplyBtn}</span>
            </button>
          </>
        }
      >
        <div className="space-y-3">
          {error && <AlertBanner tone="error">{error}</AlertBanner>}
          <div className="grid grid-cols-1 lg:grid-cols-12 gap-3">
            <div className="lg:col-span-5 space-y-2 max-h-96 overflow-y-auto pr-1">
              {templates.map((tpl) => {
                const active = tpl.id === activeId;
                return (
                  <button
                    key={tpl.id}
                    type="button"
                    onClick={() => setSelectedId(tpl.id)}
                    className={`w-full text-left p-2.5 rounded-md border transition-colors ${
                      active ? "bg-[#eff6ff] border-[#1e3a8a]" : "bg-white border-[#e2e8f0] hover:bg-[#f8fafc]"
                    }`}
                  >
                    <div className="flex items-center justify-between gap-2">
                      <span className="font-mono-num text-[11px] font-semibold text-[#1e3a8a]">{tpl.code}</span>
                      <span className="text-[11px] font-mono-num text-[#475569]">{tpl.itemsCount}</span>
                    </div>
                    <div className="font-semibold text-[#0f172a] mt-0.5">
                      {language === "zh" ? tpl.nameZh : tpl.nameId}
                    </div>
                    <div className="text-[11px] text-[#475569] mt-0.5">{t.industries[tpl.industryType]}</div>
                  </button>
                );
              })}
            </div>

            <div className="lg:col-span-7 border border-[#e2e8f0] rounded-md p-3 bg-[#f8fafc] space-y-2.5">
              {detail ? (
                <>
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <div className="flex items-center gap-2">
                      <span className="font-semibold text-[#0f172a]">{t.rev29.tplPreviewTitle} ({detail.items.length})</span>
                      <span className={`px-1.5 py-0.5 rounded text-[10px] font-semibold border ${detail.isSystem ? "bg-slate-100 text-[#334155] border-[#cbd5e1]" : "bg-teal-50 text-[#0f766e] border-teal-200"}`}>
                        {detail.isSystem ? t.rev29.tplSystemBadge : t.rev29.tplCustomBadge}
                      </span>
                    </div>
                    {isSupervisor && (
                      <div className="flex flex-wrap gap-1.5">
                        <button type="button" onClick={() => setEditorState({ open: true, initial: detail })} className="inline-flex items-center gap-1 h-7 px-2 rounded border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-[11px] font-medium text-[#0f172a]">
                          <Pencil className="w-3 h-3" aria-hidden="true" />
                          <span>{t.rev29.tplEditBtn}</span>
                        </button>
                        <button type="button" onClick={() => setEditorState({ open: true, initial: { ...detail, id: "", code: `${detail.code}_COPY`, isSystem: false } })} className="inline-flex items-center gap-1 h-7 px-2 rounded border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-[11px] font-medium text-[#0f172a]">
                          <Copy className="w-3 h-3" aria-hidden="true" />
                          <span>{t.rev29.tplDuplicateBtn}</span>
                        </button>
                        {!detail.isSystem && (
                          <button type="button" onClick={() => setConfirmDelete(true)} className="inline-flex items-center gap-1 h-7 px-2 rounded border border-red-300 bg-white hover:bg-red-50 text-[11px] font-medium text-[#b91c1c]">
                            <Trash2 className="w-3 h-3" aria-hidden="true" />
                            <span>{t.rev29.tplDeleteBtn}</span>
                          </button>
                        )}
                      </div>
                    )}
                  </div>

                  <div className="table-wrapper max-h-72 overflow-y-auto bg-white">
                    <table className="fin-table">
                      <thead>
                        <tr>
                          <th scope="col">{t.coa.code}</th>
                          <th scope="col">{t.coa.nameId}</th>
                          <th scope="col">{t.rev29.tplAccountType}</th>
                        </tr>
                      </thead>
                      <tbody>
                        {detail.items.map((it) => (
                          <tr key={it.id} className={it.isHeader ? "bg-[#f8fafc] font-semibold" : ""}>
                            <td className="font-mono-num text-[#1e3a8a]">{it.code}</td>
                            <td>{language === "zh" ? it.nameZh : it.nameId}</td>
                            <td className="font-mono-num text-[11px] text-[#475569]">{it.accountTypeCode}</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                </>
              ) : (
                <div className="py-8 text-center text-[#475569]">{t.common.loading}</div>
              )}
            </div>
          </div>
        </div>
      </ModalShell>

      <CoaTemplateEditorDialog
        key={`${editorState.open}-${editorState.initial?.id ?? "new"}-${editorState.initial?.code ?? ""}`}
        open={editorState.open}
        initial={editorState.initial}
        language={language}
        accountTypes={accountTypes}
        companyAccounts={companyAccounts}
        onClose={() => setEditorState({ open: false, initial: null })}
        onSaved={onTemplatesChanged}
      />

      <ConfirmDialog
        open={confirmDelete}
        title={t.rev29.tplDeleteBtn}
        message={t.rev29.tplDeleteConfirm}
        confirmLabel={t.ux.confirmProceed}
        cancelLabel={t.companies.cancel}
        busy={deleting}
        onCancel={() => setConfirmDelete(false)}
        onConfirm={() => void handleDeleteTemplate()}
      />
    </>
  );
}
