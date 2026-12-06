"use client";

import React, { useCallback, useEffect, useMemo, useState } from "react";
import Link from "next/link";
import { ArrowRight, ClipboardPaste, Plus, Save, Settings2 } from "lucide-react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { WorksheetGridTable, type WorksheetGridRow } from "@/components/worksheets/WorksheetGridTable";
import { WorksheetPasteDialog, type ParsedPasteRow } from "@/components/worksheets/WorksheetPasteDialog";
import { WorksheetTemplateDialog } from "@/components/worksheets/WorksheetTemplateDialog";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { ConfirmDialog } from "@/components/ui/ConfirmDialog";
import { ForbiddenView } from "@/components/ui/ForbiddenView";
import { SearchableSelect } from "@/components/ui/SearchableSelect";
import { useToast } from "@/context/ToastContext";
import { apiFetch } from "@/lib/api";
import { defaultDateForFiscalYear, formatIdr, parseAmountInput } from "@/lib/format";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { AccountDto, CompanyProjectDto, WorksheetTemplateDto } from "@/types/accounting";

const makeEmptyRow = (n: number, fiscalYear: number): WorksheetGridRow => ({
  key: `r-${Date.now()}-${n}`,
  entryDate: defaultDateForFiscalYear(fiscalYear),
  referenceNo: "",
  description: "",
  projectId: "",
  cells: {},
});

export default function WorksheetsPage() {
  const { user, activeCompany, activeCompanyId, fiscalYear, language, refreshCompanies } = useWorkspace();
  const { showToast } = useToast();
  const t = getDictionary(language);
  const isInternal = user?.originType === "InternalFirm";
  const isBlocked = user?.originType === "ExternalClient" || activeCompany?.effectiveRole === "ClientViewer";

  const coKey = activeCompanyId ?? "";
  const gridScope = `${coKey}:${fiscalYear}`;

  const [meta, setMeta] = useState<{ co: string; templates: WorksheetTemplateDto[]; accounts: AccountDto[]; projects: CompanyProjectDto[] }>({
    co: "", templates: [], accounts: [], projects: [],
  });
  const [tplChoice, setTplChoice] = useState<{ co: string; id: string }>({ co: "", id: "" });
  const [rowState, setRowState] = useState<{ scope: string; rows: WorksheetGridRow[] }>(() => ({
    scope: gridScope, rows: [makeEmptyRow(1, fiscalYear), makeEmptyRow(2, fiscalYear)],
  }));
  const [groupMode, setGroupMode] = useState<"Summary" | "PerRow">("Summary");
  const [summaryRef, setSummaryRef] = useState("WS-REKAP");
  const [summaryDesc, setSummaryDesc] = useState("");
  const [pasteOpen, setPasteOpen] = useState(false);
  const [tplDialogOpen, setTplDialogOpen] = useState(false);
  const [editingTpl, setEditingTpl] = useState<WorksheetTemplateDto | null>(null);
  const [pendingDeleteTpl, setPendingDeleteTpl] = useState<WorksheetTemplateDto | null>(null);
  const [errorState, setErrorState] = useState<{ scope: string; msg: string } | null>(null);
  const [statusState, setStatusState] = useState<{ scope: string; msg: string } | null>(null);
  const [submitting, setSubmitting] = useState(false);

  const templates = useMemo(() => (meta.co === coKey ? meta.templates : []), [meta, coKey]);
  const accounts = meta.co === coKey ? meta.accounts : [];
  const projects = meta.co === coKey ? meta.projects : [];
  const selectedId = tplChoice.co === coKey && templates.some((x) => x.id === tplChoice.id) ? tplChoice.id : templates[0]?.id ?? "";
  const rows = useMemo(
    () => (rowState.scope === gridScope ? rowState.rows : [makeEmptyRow(1, fiscalYear), makeEmptyRow(2, fiscalYear)]),
    [rowState, gridScope, fiscalYear]
  );
  const setRows = (next: WorksheetGridRow[] | ((prev: WorksheetGridRow[]) => WorksheetGridRow[])) =>
    setRowState((prev) => {
      const base = prev.scope === gridScope ? prev.rows : [makeEmptyRow(1, fiscalYear), makeEmptyRow(2, fiscalYear)];
      return { scope: gridScope, rows: typeof next === "function" ? next(base) : next };
    });
  const error = errorState?.scope === gridScope ? errorState.msg : "";
  const statusMsg = statusState?.scope === gridScope ? statusState.msg : "";

  const loadAll = useCallback(async () => {
    if (!activeCompanyId) return;
    const [tpls, accs, projs] = await Promise.all([
      apiFetch<WorksheetTemplateDto[]>("/worksheets/templates", { companyId: activeCompanyId }),
      apiFetch<AccountDto[]>("/accounts", { companyId: activeCompanyId }),
      apiFetch<CompanyProjectDto[]>("/projects", { companyId: activeCompanyId }),
    ]);
    setMeta({ co: activeCompanyId, templates: tpls, accounts: accs, projects: projs });
  }, [activeCompanyId]);

  useEffect(() => {
    if (!activeCompanyId || isBlocked) return;
    let active = true;
    Promise.all([
      apiFetch<WorksheetTemplateDto[]>("/worksheets/templates", { companyId: activeCompanyId }),
      apiFetch<AccountDto[]>("/accounts", { companyId: activeCompanyId }),
      apiFetch<CompanyProjectDto[]>("/projects", { companyId: activeCompanyId }),
    ])
      .then(([tpls, accs, projs]) => active && (setMeta({ co: activeCompanyId, templates: tpls, accounts: accs, projects: projs }), setErrorState(null)))
      .catch((err) => active && setErrorState({ scope: gridScope, msg: err instanceof Error ? err.message : "Error" }));
    return () => { active = false; };
  }, [activeCompanyId, isBlocked, gridScope]);

  const activeTpl = useMemo(() => templates.find((x) => x.id === selectedId) ?? null, [templates, selectedId]);

  const colTotals = useMemo(() => {
    const totals: Record<string, number> = {};
    if (!activeTpl) return totals;
    for (const col of activeTpl.columns) {
      totals[col.id] = rows.reduce((sum, r) => sum + parseAmountInput(r.cells[col.id] ?? ""), 0);
    }
    return totals;
  }, [activeTpl, rows]);

  const handleApplyPaste = (parsed: ParsedPasteRow[]) => {
    if (parsed.length === 0) return;
    setRows(
      parsed.map((p, idx) => ({
        key: `p-${Date.now()}-${idx}`, entryDate: p.entryDate, referenceNo: p.referenceNo,
        description: p.description, projectId: "", cells: p.cells,
      }))
    );
  };

  const handleSubmit = async () => {
    if (!activeCompanyId || !activeTpl) return;
    setSubmitting(true); setErrorState(null); setStatusState(null);
    try {
      const payload = {
        groupMode,
        summaryDate: rows[rows.length - 1]?.entryDate ?? defaultDateForFiscalYear(fiscalYear),
        referenceNo: summaryRef || activeTpl.code,
        summaryDescription: summaryDesc || (language === "zh" ? activeTpl.nameZh : activeTpl.nameId),
        rows: rows.map((r) => ({
          entryDate: r.entryDate, referenceNo: r.referenceNo, description: r.description, projectId: r.projectId || null,
          cells: activeTpl.columns.map((c) => ({ columnId: c.id, amount: parseAmountInput(r.cells[c.id] ?? "") })).filter((c) => c.amount > 0),
        })),
      };
      const res = await apiFetch<{ createdJournalsCount: number; totalAmount: number }>(
        `/worksheets/templates/${activeTpl.id}/submit`,
        { method: "POST", companyId: activeCompanyId, body: JSON.stringify(payload) }
      );
      const msg = `${res.createdJournalsCount} ${t.polish.wsCreatedJournalsUnit} (Rp ${formatIdr(res.totalAmount)})`;
      setStatusState({ scope: gridScope, msg });
      showToast(msg, "success");
      setRows([makeEmptyRow(1, fiscalYear), makeEmptyRow(2, fiscalYear)]);
      await refreshCompanies();
    } catch (err) {
      setErrorState({ scope: gridScope, msg: err instanceof Error ? err.message : "Error" });
    } finally { setSubmitting(false); }
  };

  if (isBlocked) return <ForbiddenView language={language} />;

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-lg font-semibold text-[#0f172a]">{t.worksheets.title}</h1>
            <p className="text-xs text-[#475569] mt-0.5">{t.worksheets.desc}</p>
          </div>
          <div className="flex flex-wrap gap-2">
            <Link href="/journals?sourceType=CashBankWorksheet" className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-xs font-medium text-[#1e3a8a]">
              <span>{t.auditUx.openJournalsLink}</span>
              <ArrowRight className="w-3.5 h-3.5" aria-hidden="true" />
            </Link>
            {isInternal && activeCompanyId && (
              <>
                {activeTpl && (
                  <button type="button" onClick={() => { setEditingTpl(activeTpl); setTplDialogOpen(true); }} className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md border border-[#cbd5e1] bg-white text-xs font-medium">
                    <Settings2 className="w-3.5 h-3.5" aria-hidden="true" />
                    <span>{t.worksheets.manageTemplate}</span>
                  </button>
                )}
                <button type="button" onClick={() => { setEditingTpl(null); setTplDialogOpen(true); }} className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-[#1e3a8a] text-white text-xs font-semibold">
                  <Plus className="w-4 h-4" aria-hidden="true" />
                  <span>{t.worksheets.newTemplate}</span>
                </button>
              </>
            )}
          </div>
        </div>

        <div data-tour="ws-template-bar" className="bg-white border border-[#e2e8f0] rounded-md p-3 flex flex-wrap items-center justify-between gap-3 text-xs">
          <div className="flex flex-wrap items-center gap-3">
            <label htmlFor="ws-tpl-select" className="font-medium text-[#334155]">{t.worksheets.selectTemplate}:</label>
            <SearchableSelect
              id="ws-tpl-select"
              size="md"
              options={templates.map((tpl) => ({
                value: tpl.id,
                code: tpl.primaryAccountCode,
                label: `${language === "zh" ? tpl.nameZh : tpl.nameId}${tpl.isActive ? "" : ` (${t.crud.inactiveBadge})`}`,
                searchText: `${tpl.code} ${tpl.nameId} ${tpl.nameZh}`,
              }))}
              value={selectedId}
              onChange={(id) => setTplChoice({ co: coKey, id })}
              language={language}
              className="w-72"
              dropdownMinWidth={280}
            />
          </div>
          {activeTpl && (
            <button type="button" data-tour="ws-paste-btn" onClick={() => setPasteOpen(true)} className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md border border-[#1e3a8a] text-[#1e3a8a] bg-white font-semibold">
              <ClipboardPaste className="w-3.5 h-3.5" aria-hidden="true" />
              <span>{t.worksheets.pasteExcel}</span>
            </button>
          )}
        </div>

        {error && <AlertBanner tone="error">{error}</AlertBanner>}
        {statusMsg && (
          <AlertBanner tone="success">
            <span className="inline-flex flex-wrap items-center gap-2">
              <span>{statusMsg}</span>
              <Link href="/journals?sourceType=CashBankWorksheet" className="font-semibold underline text-[#1e3a8a]">
                {t.auditUx.openJournalsLink}
              </Link>
            </span>
          </AlertBanner>
        )}

        {activeTpl && (
          <>
            <div data-tour="ws-grid"><WorksheetGridTable template={activeTpl} rows={rows} colTotals={colTotals} projects={projects} language={language} onChangeRows={setRows} /></div>
            <div data-tour="ws-submit-bar" className="bg-white border border-[#e2e8f0] rounded-md p-3 flex flex-wrap items-center justify-between gap-3 text-xs">
              <div className="flex flex-wrap items-center gap-3">
                <button type="button" onClick={() => setRows((p) => [...p, makeEmptyRow(p.length + 1, fiscalYear)])} className="inline-flex items-center gap-1 h-8 px-2.5 rounded-md border border-[#cbd5e1] bg-white">
                  <Plus className="w-3.5 h-3.5" aria-hidden="true" />
                  <span>{t.worksheets.addRow}</span>
                </button>
                <select aria-label={t.worksheets.groupModeLabel} value={groupMode} onChange={(e) => setGroupMode(e.target.value as "Summary" | "PerRow")} className="h-8 px-2 border border-[#cbd5e1] rounded-md bg-white">
                  <option value="Summary">{t.worksheets.modeSummary}</option>
                  <option value="PerRow">{t.worksheets.modePerRow}</option>
                </select>
                {groupMode === "Summary" && (
                  <>
                    <input aria-label={t.worksheets.summaryRef} value={summaryRef} onChange={(e) => setSummaryRef(e.target.value)} placeholder={t.worksheets.summaryRef} className="w-28 h-8 px-2 border border-[#cbd5e1] rounded-md" />
                    <input aria-label={t.worksheets.summaryDesc} value={summaryDesc} onChange={(e) => setSummaryDesc(e.target.value)} placeholder={language === "zh" ? activeTpl.nameZh : activeTpl.nameId} className="w-52 h-8 px-2 border border-[#cbd5e1] rounded-md" />
                  </>
                )}
              </div>
              <button type="button" disabled={submitting || !activeTpl.isActive} onClick={() => void handleSubmit()} className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-[#1e3a8a] hover:bg-[#172554] disabled:opacity-50 text-white font-semibold">
                <Save className="w-3.5 h-3.5" aria-hidden="true" />
                <span>{t.worksheets.submitWorksheet}</span>
              </button>
            </div>
          </>
        )}

        {activeTpl && <WorksheetPasteDialog open={pasteOpen} fiscalYear={fiscalYear} language={language} columns={activeTpl.columns} onClose={() => setPasteOpen(false)} onApply={handleApplyPaste} />}

        {activeCompanyId && isInternal && (
          <WorksheetTemplateDialog key={`${tplDialogOpen}-${editingTpl?.id ?? "new"}`} open={tplDialogOpen} editing={editingTpl} companyId={activeCompanyId} language={language} accounts={accounts} onClose={() => setTplDialogOpen(false)} onSaved={loadAll} onRequestDelete={(tpl) => setPendingDeleteTpl(tpl)} />
        )}

        <ConfirmDialog
          open={pendingDeleteTpl !== null}
          title={t.crud.confirmDeleteTemplateTitle}
          message={pendingDeleteTpl ? `${pendingDeleteTpl.code} - ${language === "zh" ? pendingDeleteTpl.nameZh : pendingDeleteTpl.nameId}. ${t.crud.confirmDeleteTemplateMsg}` : t.crud.confirmDeleteTemplateMsg}
          confirmLabel={t.ux.confirmProceed}
          cancelLabel={t.companies.cancel}
          busy={submitting}
          onCancel={() => setPendingDeleteTpl(null)}
          onConfirm={async () => {
            if (!activeCompanyId || !pendingDeleteTpl) return;
            setSubmitting(true);
            try {
              await apiFetch(`/worksheets/templates/${pendingDeleteTpl.id}`, { method: "DELETE", companyId: activeCompanyId });
              setPendingDeleteTpl(null);
              showToast(t.crud.toastTemplateDeleted, "success");
              await loadAll();
            } catch (err) {
              setPendingDeleteTpl(null);
              setErrorState({ scope: gridScope, msg: err instanceof Error ? err.message : "Error" });
            } finally { setSubmitting(false); }
          }}
        />
      </div>
    </WorkspaceShell>
  );
}
