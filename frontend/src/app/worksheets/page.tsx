"use client";

import React, { useCallback, useEffect, useMemo, useState } from "react";
import { ClipboardPaste, Plus, Save, Settings2 } from "lucide-react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { WorksheetGridTable, type WorksheetGridRow } from "@/components/worksheets/WorksheetGridTable";
import { WorksheetPasteDialog, type ParsedPasteRow } from "@/components/worksheets/WorksheetPasteDialog";
import { WorksheetTemplateDialog } from "@/components/worksheets/WorksheetTemplateDialog";
import { AlertBanner } from "@/components/ui/AlertBanner";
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
  const { user, activeCompanyId, fiscalYear, language } = useWorkspace();
  const { showToast } = useToast();
  const t = getDictionary(language);
  const isInternal = user?.originType === "InternalFirm";

  const [templates, setTemplates] = useState<WorksheetTemplateDto[]>([]);
  const [selectedId, setSelectedId] = useState<string>("");
  const [accounts, setAccounts] = useState<AccountDto[]>([]);
  const [projects, setProjects] = useState<CompanyProjectDto[]>([]);
  const [rows, setRows] = useState<WorksheetGridRow[]>(() => [
    makeEmptyRow(1, fiscalYear),
    makeEmptyRow(2, fiscalYear),
  ]);
  const [groupMode, setGroupMode] = useState<"Summary" | "PerRow">("Summary");
  const [summaryRef, setSummaryRef] = useState("WS-REKAP");
  const [summaryDesc, setSummaryDesc] = useState("");
  const [pasteOpen, setPasteOpen] = useState(false);
  const [tplDialogOpen, setTplDialogOpen] = useState(false);
  const [editingTpl, setEditingTpl] = useState<WorksheetTemplateDto | null>(null);
  const [error, setError] = useState("");
  const [statusMsg, setStatusMsg] = useState("");
  const [submitting, setSubmitting] = useState(false);

  const loadAll = useCallback(async () => {
    if (!activeCompanyId) return;
    const [tpls, accs, projs] = await Promise.all([
      apiFetch<WorksheetTemplateDto[]>("/worksheets/templates", { companyId: activeCompanyId }),
      apiFetch<AccountDto[]>("/accounts", { companyId: activeCompanyId }),
      apiFetch<CompanyProjectDto[]>("/projects", { companyId: activeCompanyId }),
    ]);
    setTemplates(tpls);
    setAccounts(accs);
    setProjects(projs);
    setSelectedId((prev) => (tpls.some((x) => x.id === prev) ? prev : tpls[0]?.id ?? ""));
  }, [activeCompanyId]);

  useEffect(() => {
    if (!activeCompanyId) return;
    let active = true;
    Promise.all([
      apiFetch<WorksheetTemplateDto[]>("/worksheets/templates", { companyId: activeCompanyId }),
      apiFetch<AccountDto[]>("/accounts", { companyId: activeCompanyId }),
      apiFetch<CompanyProjectDto[]>("/projects", { companyId: activeCompanyId }),
    ])
      .then(([tpls, accs, projs]) => {
        if (!active) return;
        setTemplates(tpls);
        setAccounts(accs);
        setProjects(projs);
        setSelectedId(tpls[0]?.id ?? "");
      })
      .catch((err) => active && setError(err instanceof Error ? err.message : "Error"));
    return () => {
      active = false;
    };
  }, [activeCompanyId]);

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
        key: `p-${Date.now()}-${idx}`,
        entryDate: p.entryDate,
        referenceNo: p.referenceNo,
        description: p.description,
        projectId: "",
        cells: p.cells,
      }))
    );
  };

  const handleSubmit = async () => {
    if (!activeCompanyId || !activeTpl) return;
    setSubmitting(true);
    setError("");
    setStatusMsg("");
    try {
      const payload = {
        groupMode,
        summaryDate: rows[rows.length - 1]?.entryDate ?? defaultDateForFiscalYear(fiscalYear),
        referenceNo: summaryRef || activeTpl.code,
        summaryDescription: summaryDesc || activeTpl.nameId,
        rows: rows.map((r) => ({
          entryDate: r.entryDate,
          referenceNo: r.referenceNo,
          description: r.description,
          projectId: r.projectId || null,
          cells: activeTpl.columns
            .map((c) => ({ columnId: c.id, amount: parseAmountInput(r.cells[c.id] ?? "") }))
            .filter((c) => c.amount > 0),
        })),
      };
      const res = await apiFetch<{ createdJournalsCount: number; totalAmount: number }>(
        `/worksheets/templates/${activeTpl.id}/submit`,
        { method: "POST", companyId: activeCompanyId, body: JSON.stringify(payload) }
      );
      const msg = `${res.createdJournalsCount} jurnal (Rp ${formatIdr(res.totalAmount)})`;
      setStatusMsg(msg);
      showToast(msg);
      setRows([makeEmptyRow(1, fiscalYear), makeEmptyRow(2, fiscalYear)]);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-lg font-semibold text-[#0f172a]">{t.worksheets.title}</h1>
            <p className="text-xs text-[#475569] mt-0.5">{t.worksheets.desc}</p>
          </div>
          {isInternal && activeCompanyId && (
            <div className="flex gap-2">
              {activeTpl && (
                <button
                  type="button"
                  onClick={() => {
                    setEditingTpl(activeTpl);
                    setTplDialogOpen(true);
                  }}
                  className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md border border-[#cbd5e1] bg-white text-xs font-medium"
                >
                  <Settings2 className="w-3.5 h-3.5" aria-hidden="true" />
                  <span>{t.worksheets.manageTemplate}</span>
                </button>
              )}
              <button
                type="button"
                onClick={() => {
                  setEditingTpl(null);
                  setTplDialogOpen(true);
                }}
                className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-[#1e3a8a] text-white text-xs font-semibold"
              >
                <Plus className="w-4 h-4" aria-hidden="true" />
                <span>{t.worksheets.newTemplate}</span>
              </button>
            </div>
          )}
        </div>

        <div className="bg-white border border-[#e2e8f0] rounded-md p-3 flex flex-wrap items-center justify-between gap-3 text-xs">
          <div className="flex flex-wrap items-center gap-3">
            <label htmlFor="ws-tpl-select" className="font-medium text-[#334155]">{t.worksheets.selectTemplate}:</label>
            <SearchableSelect
              id="ws-tpl-select"
              size="md"
              options={templates.map((tpl) => ({
                value: tpl.id,
                code: tpl.primaryAccountCode,
                label: language === "zh" ? tpl.nameZh : tpl.nameId,
                searchText: `${tpl.code} ${tpl.nameId} ${tpl.nameZh}`,
              }))}
              value={selectedId}
              onChange={setSelectedId}
              language={language}
              className="w-72"
              dropdownMinWidth={280}
            />
          </div>

          {activeTpl && (
            <button type="button" onClick={() => setPasteOpen(true)} className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md border border-[#1e3a8a] text-[#1e3a8a] bg-white font-semibold">
              <ClipboardPaste className="w-3.5 h-3.5" aria-hidden="true" />
              <span>{t.worksheets.pasteExcel}</span>
            </button>
          )}
        </div>

        {error && <AlertBanner tone="error">{error}</AlertBanner>}
        {statusMsg && <AlertBanner tone="success">{statusMsg}</AlertBanner>}

        {activeTpl && (
          <>
            <WorksheetGridTable
              template={activeTpl}
              rows={rows}
              colTotals={colTotals}
              projects={projects}
              language={language}
              onChangeRows={setRows}
            />

            <div className="bg-white border border-[#e2e8f0] rounded-md p-3 flex flex-wrap items-center justify-between gap-3 text-xs">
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
                    <input aria-label={t.worksheets.summaryDesc} value={summaryDesc} onChange={(e) => setSummaryDesc(e.target.value)} placeholder={activeTpl.nameId} className="w-52 h-8 px-2 border border-[#cbd5e1] rounded-md" />
                  </>
                )}
              </div>

              <button type="button" disabled={submitting} onClick={() => void handleSubmit()} className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white font-semibold">
                <Save className="w-3.5 h-3.5" aria-hidden="true" />
                <span>{t.worksheets.submitWorksheet}</span>
              </button>
            </div>
          </>
        )}

        {activeTpl && (
          <WorksheetPasteDialog open={pasteOpen} language={language} columns={activeTpl.columns} onClose={() => setPasteOpen(false)} onApply={handleApplyPaste} />
        )}

        {activeCompanyId && isInternal && (
          <WorksheetTemplateDialog
            key={`${tplDialogOpen}-${editingTpl?.id ?? "new"}`}
            open={tplDialogOpen}
            editing={editingTpl}
            companyId={activeCompanyId}
            language={language}
            accounts={accounts}
            onClose={() => setTplDialogOpen(false)}
            onSaved={loadAll}
          />
        )}
      </div>
    </WorkspaceShell>
  );
}
