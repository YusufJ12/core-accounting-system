"use client";

import React, { useCallback, useEffect, useMemo, useState } from "react";
import { FileSpreadsheet, Save, Search } from "lucide-react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { OpeningRolloverPanel } from "@/components/journals/OpeningRolloverPanel";
import { ReportExportToolbar } from "@/components/reports/ReportExportToolbar";
import { CompanySetupBanner } from "@/components/shell/CompanySetupBanner";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { AmountInput } from "@/components/ui/AmountInput";
import { ExcelMasterImportDialog } from "@/components/ui/ExcelMasterImportDialog";
import { useToast } from "@/context/ToastContext";
import { apiFetch } from "@/lib/api";
import { formatIdr, numberToIdrInput, parseAmountInput } from "@/lib/format";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { OpeningBalanceSheetDto, RolloverPreviewDto } from "@/types/accounting";

export default function OpeningBalancesPage() {
  const { activeCompany, activeCompanyId, fiscalYear, language, refreshCompanies } = useWorkspace();
  const { showToast } = useToast();
  const t = getDictionary(language);
  const canEdit = activeCompany?.effectiveRole !== "ClientViewer";

  const [tab, setTab] = useState<"input" | "rollover">("input");
  const [sheet, setSheet] = useState<OpeningBalanceSheetDto | null>(null);
  const [edits, setEdits] = useState<Record<string, { debit: string; credit: string }>>({});
  const [searchQuery, setSearchQuery] = useState("");
  const [filledOnly, setFilledOnly] = useState(false);
  const [rollover, setRollover] = useState<RolloverPreviewDto | null>(null);
  const [targetYear, setTargetYear] = useState<number>(fiscalYear + 1);
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);
  const [savedBanner, setSavedBanner] = useState(false);
  const [excelImportOpen, setExcelImportOpen] = useState(false);

  const loadOpening = useCallback(async () => {
    if (!activeCompanyId) return;
    const data = await apiFetch<OpeningBalanceSheetDto>("/opening-balances", { companyId: activeCompanyId });
    setSheet(data);
    const nextEdits: Record<string, { debit: string; credit: string }> = {};
    for (const r of data.rows) {
      nextEdits[r.accountId] = { debit: numberToIdrInput(r.debit), credit: numberToIdrInput(r.credit) };
    }
    setEdits(nextEdits);
    await refreshCompanies();
  }, [activeCompanyId, refreshCompanies]);

  useEffect(() => {
    if (!activeCompanyId) return;
    let active = true;
    apiFetch<OpeningBalanceSheetDto>("/opening-balances", { companyId: activeCompanyId })
      .then((data) => {
        if (!active) return;
        setSheet(data);
        const nextEdits: Record<string, { debit: string; credit: string }> = {};
        for (const r of data.rows) {
          nextEdits[r.accountId] = { debit: numberToIdrInput(r.debit), credit: numberToIdrInput(r.credit) };
        }
        setEdits(nextEdits);
        setError("");
      })
      .catch((err) => active && setError(err instanceof Error ? err.message : "Error"));
    return () => { active = false; };
  }, [activeCompanyId]);

  useEffect(() => {
    if (!activeCompanyId || tab !== "rollover") return;
    let active = true;
    apiFetch<RolloverPreviewDto>(`/opening-balances/rollover-preview?targetYear=${targetYear}`, { companyId: activeCompanyId })
      .then((data) => { if (active) { setRollover(data); setError(""); } })
      .catch((err) => active && setError(err instanceof Error ? err.message : "Error"));
    return () => { active = false; };
  }, [activeCompanyId, tab, targetYear]);

  const totals = useMemo(() => {
    let debit = 0;
    let credit = 0;
    for (const val of Object.values(edits)) {
      debit += parseAmountInput(val.debit);
      credit += parseAmountInput(val.credit);
    }
    return { debit, credit, diff: Math.round((debit - credit) * 10000) / 10000 };
  }, [edits]);

  const visibleRows = useMemo(() => {
    if (!sheet) return [];
    const q = searchQuery.trim().toLowerCase();
    return sheet.rows.filter((r) => {
      const rowEdit = edits[r.accountId] ?? { debit: "", credit: "" };
      if (filledOnly && parseAmountInput(rowEdit.debit) === 0 && parseAmountInput(rowEdit.credit) === 0) {
        return false;
      }
      if (!q) return true;
      return r.accountCode.toLowerCase().includes(q) || r.nameId.toLowerCase().includes(q) || r.nameZh.toLowerCase().includes(q);
    });
  }, [sheet, edits, searchQuery, filledOnly]);

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!activeCompanyId || !sheet) return;
    setSaving(true);
    setError("");
    setSavedBanner(false);
    try {
      const lines = sheet.rows
        .map((r) => ({
          accountId: r.accountId,
          debit: parseAmountInput(edits[r.accountId]?.debit ?? ""),
          credit: parseAmountInput(edits[r.accountId]?.credit ?? ""),
        }))
        .filter((x) => x.debit > 0 || x.credit > 0);

      await apiFetch("/opening-balances", { method: "PUT", companyId: activeCompanyId, body: JSON.stringify({ lines }) });
      await loadOpening();
      setSavedBanner(true);
      showToast(t.onboarding.toastOpeningSaved, "success");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setSaving(false);
    }
  };

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-lg font-semibold text-[#0f172a]">{t.openingBalances.title}</h1>
            <p className="text-xs text-[#475569] mt-0.5">{t.openingBalances.desc}</p>
          </div>
          <div className="flex flex-wrap items-center gap-2">
            {activeCompanyId && (
              <ReportExportToolbar
                companyId={activeCompanyId}
                companyCode={activeCompany?.code}
                reportType="opening-balances"
                year={fiscalYear}
                language={language}
              />
            )}
            {canEdit && activeCompanyId && (
              <button type="button" onClick={() => setExcelImportOpen(true)} className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-[#0f172a] text-xs font-medium">
                <FileSpreadsheet className="w-3.5 h-3.5 text-[#0f766e]" aria-hidden="true" />
                <span>{t.doc.importExcelBtn}</span>
              </button>
            )}
          </div>
        </div>

        <div className="flex flex-wrap items-center gap-2 border-b border-[#e2e8f0] pb-2" role="tablist">
          <button type="button" role="tab" aria-selected={tab === "input"} onClick={() => setTab("input")} className={`px-3 py-1.5 rounded-md text-xs font-semibold ${tab === "input" ? "bg-[#1e3a8a] text-white" : "bg-white border border-[#cbd5e1] text-[#334155]"}`}>
            {t.openingBalances.tabInput}
          </button>
          <button type="button" role="tab" aria-selected={tab === "rollover"} onClick={() => setTab("rollover")} className={`px-3 py-1.5 rounded-md text-xs font-semibold ${tab === "rollover" ? "bg-[#1e3a8a] text-white" : "bg-white border border-[#cbd5e1] text-[#334155]"}`}>
            {t.openingBalances.tabRollover}
          </button>
        </div>

        {error && <AlertBanner tone="error">{error}</AlertBanner>}
        {savedBanner && sheet && (
          <AlertBanner tone="success" onDismiss={() => setSavedBanner(false)} dismissLabel={t.alerts.dismissLabel}>
            {t.onboarding.toastOpeningSaved} {sheet.journalNumber ? `(${sheet.journalNumber})` : ""}
          </AlertBanner>
        )}

        {tab === "input" && sheet && sheet.rows.length === 0 && (
          <CompanySetupBanner company={activeCompany} language={language} />
        )}

        {tab === "input" && sheet && sheet.rows.length > 0 && (
          <form onSubmit={handleSave} className="space-y-3">
            <div className="bg-white border border-[#e2e8f0] rounded-md p-3 flex flex-wrap items-center justify-between gap-3 text-xs">
              <div className="flex flex-wrap items-center gap-4">
                <div><span className="text-[#475569] mr-1">{t.openingBalances.effectiveDate}:</span><span className="font-mono-num font-semibold text-[#0f172a]">{sheet.openingBalanceDate}</span></div>
                <div><span className="text-[#475569] mr-1">{t.openingBalances.totalDebit}:</span><span className="font-mono-num font-semibold text-[#0f172a]">{formatIdr(totals.debit)}</span></div>
                <div><span className="text-[#475569] mr-1">{t.openingBalances.totalCredit}:</span><span className="font-mono-num font-semibold text-[#0f172a]">{formatIdr(totals.credit)}</span></div>
                <div>
                  <span className="text-[#475569] mr-1">{t.openingBalances.difference}:</span>
                  <span className={`font-mono-num font-semibold ${totals.diff === 0 ? "text-[#0f766e]" : "text-[#b91c1c]"}`}>{formatIdr(totals.diff)}</span>
                </div>
              </div>
              {canEdit && (
                <button type="submit" disabled={saving || totals.diff !== 0 || totals.debit <= 0} className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md bg-[#1e3a8a] hover:bg-[#172554] disabled:opacity-50 text-white text-xs font-semibold">
                  <Save className="w-3.5 h-3.5" aria-hidden="true" />
                  <span>{t.openingBalances.saveBtn}</span>
                </button>
              )}
            </div>

            <search className="bg-white border border-[#e2e8f0] rounded-md p-2.5 flex flex-wrap items-center justify-between gap-3 text-xs">
              <div className="relative flex-1 min-w-[220px]">
                <Search className="w-3.5 h-3.5 text-[#64748b] absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none" aria-hidden="true" />
                <label htmlFor="ob-search" className="sr-only">{t.onboarding.searchAccountPlaceholder}</label>
                <input
                  id="ob-search"
                  type="search"
                  value={searchQuery}
                  onChange={(e) => setSearchQuery(e.target.value)}
                  placeholder={t.onboarding.searchAccountPlaceholder}
                  className="w-full h-8 pl-8 pr-2.5 border border-[#cbd5e1] rounded-md"
                />
              </div>
              <label className="inline-flex items-center gap-2 text-[#334155] font-medium">
                <input type="checkbox" checked={filledOnly} onChange={(e) => setFilledOnly(e.target.checked)} />
                <span>{t.onboarding.filterFilledOnly}</span>
              </label>
            </search>

            <div className="table-wrapper">
              <table className="fin-table">
                <thead>
                  <tr>
                    <th scope="col">{t.coa.code}</th>
                    <th scope="col">{t.coa.nameId}</th>
                    <th scope="col">{t.coa.normalBalance}</th>
                    <th scope="col" className="text-right">{t.journals.debit}</th>
                    <th scope="col" className="text-right">{t.journals.credit}</th>
                  </tr>
                </thead>
                <tbody>
                  {visibleRows.map((r) => {
                    const rowEdit = edits[r.accountId] ?? { debit: "", credit: "" };
                    return (
                      <tr key={r.accountId}>
                        <td className="font-mono-num font-semibold text-[#1e3a8a]">{r.accountCode}</td>
                        <td>
                          <div className="font-medium text-[#0f172a]">{language === "zh" ? r.nameZh : r.nameId}</div>
                          <div className="text-[11px] text-[#475569]">{language === "zh" ? r.nameId : r.nameZh}</div>
                        </td>
                        <td>{r.normalBalance === "Debit" ? t.coa.debit : t.coa.credit}</td>
                        <td className="text-right">
                          {canEdit ? (
                            <AmountInput ariaLabel={`${r.accountCode} Debit`} value={rowEdit.debit} onChange={(val) => setEdits((prev) => ({ ...prev, [r.accountId]: { debit: val, credit: val ? "" : rowEdit.credit } }))} className="w-36 h-8 px-2 text-right font-mono-num border border-[#cbd5e1] rounded bg-white" />
                          ) : (
                            <span className="font-mono-num">{r.debit > 0 ? formatIdr(r.debit) : "-"}</span>
                          )}
                        </td>
                        <td className="text-right">
                          {canEdit ? (
                            <AmountInput ariaLabel={`${r.accountCode} Credit`} value={rowEdit.credit} onChange={(val) => setEdits((prev) => ({ ...prev, [r.accountId]: { debit: val ? "" : rowEdit.debit, credit: val } }))} className="w-36 h-8 px-2 text-right font-mono-num border border-[#cbd5e1] rounded bg-white" />
                          ) : (
                            <span className="font-mono-num">{r.credit > 0 ? formatIdr(r.credit) : "-"}</span>
                          )}
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          </form>
        )}

        {tab === "rollover" && <OpeningRolloverPanel targetYear={targetYear} rollover={rollover} language={language} onChangeYear={setTargetYear} />}

        {activeCompanyId && canEdit && (
          <ExcelMasterImportDialog open={excelImportOpen} mode="opening-balances" companyId={activeCompanyId} companyCode={activeCompany?.code} language={language} onClose={() => setExcelImportOpen(false)} onImported={loadOpening} />
        )}
      </div>
    </WorkspaceShell>
  );
}
