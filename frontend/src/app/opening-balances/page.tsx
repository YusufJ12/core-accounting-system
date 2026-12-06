"use client";

import React, { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { FileSpreadsheet } from "lucide-react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { JournalDetailDialog } from "@/components/journals/JournalDetailDialog";
import { OpeningBalanceGridSection } from "@/components/journals/OpeningBalanceGridSection";
import { OpeningRolloverPanel } from "@/components/journals/OpeningRolloverPanel";
import { ReportExportToolbar } from "@/components/reports/ReportExportToolbar";
import { CompanySetupBanner } from "@/components/shell/CompanySetupBanner";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { ExcelMasterImportDialog } from "@/components/ui/ExcelMasterImportDialog";
import { UnderlineTabs } from "@/components/ui/UnderlineTabs";
import { useToast } from "@/context/ToastContext";
import { useJournalQuickView } from "@/hooks/useJournalQuickView";
import { apiFetch } from "@/lib/api";
import { formatIdr, numberToIdrInput, parseAmountInput } from "@/lib/format";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { OpeningBalanceSheetDto, RolloverPreviewDto } from "@/types/accounting";

export default function OpeningBalancesPage() {
  const { user, activeCompany, activeCompanyId, fiscalYear, language, systemSettings, refreshCompanies } = useWorkspace();
  const { showToast } = useToast();
  const t = getDictionary(language);
  const isInternal = user?.originType === "InternalFirm";
  const canEdit = activeCompany?.effectiveRole !== "ClientViewer";
  const errorRef = useRef<HTMLDivElement>(null);

  const [tab, setTab] = useState<"input" | "rollover">("input");
  const [loadedSheet, setLoadedSheet] = useState<{ co: string; data: OpeningBalanceSheetDto } | null>(null);
  const [editState, setEditState] = useState<{ co: string; map: Record<string, { debit: string; credit: string }> }>({ co: "", map: {} });
  const [searchQuery, setSearchQuery] = useState("");
  const [filledOnly, setFilledOnly] = useState(false);
  const [rolloverState, setRolloverState] = useState<{ key: string; data: RolloverPreviewDto } | null>(null);
  const [yearChoice, setYearChoice] = useState<{ base: number; chosen: number }>({ base: fiscalYear, chosen: fiscalYear + 1 });
  const [errorState, setErrorState] = useState<{ co: string; msg: string } | null>(null);
  const [saving, setSaving] = useState(false);
  const [savedBanner, setSavedBanner] = useState<{ co: string; msg: string } | null>(null);
  const [excelImportOpen, setExcelImportOpen] = useState(false);

  const coKey = activeCompanyId ?? "";
  const targetYear = yearChoice.base === fiscalYear ? yearChoice.chosen : fiscalYear + 1;
  const setTargetYear = (y: number) => setYearChoice({ base: fiscalYear, chosen: y });
  const yearOptions = useMemo(() => {
    const min = Math.min(systemSettings.fiscalYearMin, fiscalYear);
    const max = Math.max(systemSettings.fiscalYearMax + 1, targetYear);
    return Array.from({ length: Math.max(1, max - min + 1) }, (_, i) => min + i);
  }, [systemSettings.fiscalYearMin, systemSettings.fiscalYearMax, fiscalYear, targetYear]);

  const sheet = loadedSheet?.co === coKey ? loadedSheet.data : null;
  const edits = useMemo(() => (editState.co === coKey ? editState.map : {}), [editState, coKey]);
  const rolloverKey = `${coKey}:${targetYear}`;
  const rollover = rolloverState?.key === rolloverKey ? rolloverState.data : null;
  const error = errorState?.co === coKey ? errorState.msg : "";
  const savedBannerMsg = savedBanner?.co === coKey ? savedBanner.msg : "";

  const { inspecting, openJournal, closeJournal } = useJournalQuickView(activeCompanyId, (msg) =>
    setErrorState({ co: coKey, msg })
  );

  const applySheetData = useCallback((companyId: string, data: OpeningBalanceSheetDto) => {
    setLoadedSheet({ co: companyId, data });
    const nextEdits: Record<string, { debit: string; credit: string }> = {};
    for (const r of data.rows) {
      nextEdits[r.accountId] = { debit: numberToIdrInput(r.debit), credit: numberToIdrInput(r.credit) };
    }
    setEditState({ co: companyId, map: nextEdits });
  }, []);

  const loadOpening = useCallback(async () => {
    if (!activeCompanyId) return;
    const data = await apiFetch<OpeningBalanceSheetDto>("/opening-balances", { companyId: activeCompanyId });
    applySheetData(activeCompanyId, data);
    await refreshCompanies();
  }, [activeCompanyId, applySheetData, refreshCompanies]);

  useEffect(() => {
    if (!activeCompanyId) return;
    let active = true;
    apiFetch<OpeningBalanceSheetDto>("/opening-balances", { companyId: activeCompanyId })
      .then((data) => { if (active) { applySheetData(activeCompanyId, data); setErrorState(null); } })
      .catch((err) => active && setErrorState({ co: activeCompanyId, msg: err instanceof Error ? err.message : "Error" }));
    return () => { active = false; };
  }, [activeCompanyId, applySheetData]);

  useEffect(() => {
    if (!activeCompanyId || tab !== "rollover") return;
    let active = true;
    apiFetch<RolloverPreviewDto>(`/opening-balances/rollover-preview?targetYear=${targetYear}`, { companyId: activeCompanyId })
      .then((data) => { if (active) { setRolloverState({ key: `${activeCompanyId}:${targetYear}`, data }); setErrorState(null); } })
      .catch((err) => active && setErrorState({ co: activeCompanyId, msg: err instanceof Error ? err.message : "Error" }));
    return () => { active = false; };
  }, [activeCompanyId, tab, targetYear]);

  const totals = useMemo(() => {
    let debit = 0, credit = 0;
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
      if (filledOnly && parseAmountInput(rowEdit.debit) === 0 && parseAmountInput(rowEdit.credit) === 0) return false;
      if (!q) return true;
      return r.accountCode.toLowerCase().includes(q) || r.nameId.toLowerCase().includes(q) || r.nameZh.toLowerCase().includes(q);
    });
  }, [sheet, edits, searchQuery, filledOnly]);

  const equityAccount = useMemo(
    () => sheet?.rows.find((r) => r.accountCode === "312") ?? sheet?.rows.find((r) => r.accountCode === "300") ?? sheet?.rows.find((r) => r.accountCode.startsWith("3")),
    [sheet]
  );

  const handleChangeEdit = (accountId: string, side: "debit" | "credit", val: string) => {
    setEditState((prev) => {
      const baseMap = prev.co === coKey ? prev.map : {};
      const cur = baseMap[accountId] ?? { debit: "", credit: "" };
      const num = parseAmountInput(val);
      const next = side === "debit"
        ? { debit: val === "0" && parseAmountInput(cur.credit) > 0 ? "" : val, credit: num > 0 ? "" : cur.credit }
        : { debit: num > 0 ? "" : cur.debit, credit: val === "0" && parseAmountInput(cur.debit) > 0 ? "" : val };
      return { co: coKey, map: { ...baseMap, [accountId]: next } };
    });
  };

  const handleAutoBalanceEquity = () => {
    if (!sheet || !equityAccount) return;
    let otherDebit = 0, otherCredit = 0;
    for (const r of sheet.rows) {
      if (r.accountId === equityAccount.accountId) continue;
      const cur = edits[r.accountId];
      if (!cur) continue;
      otherDebit += parseAmountInput(cur.debit);
      otherCredit += parseAmountInput(cur.credit);
    }
    const needed = Math.round((otherDebit - otherCredit) * 10000) / 10000;
    setEditState({
      co: coKey,
      map: {
        ...edits,
        [equityAccount.accountId]: needed > 0
          ? { debit: "", credit: numberToIdrInput(needed) }
          : needed < 0 ? { debit: numberToIdrInput(Math.abs(needed)), credit: "" } : { debit: "", credit: "" },
      },
    });
    setErrorState(null);
  };

  const showValidationError = (msg: string) => {
    setErrorState({ co: coKey, msg });
    showToast(msg, "error");
    window.setTimeout(() => errorRef.current?.focus(), 0);
  };

  const persistOpening = async (submitForPosting: boolean) => {
    if (!activeCompanyId || !sheet) return;
    const lines = sheet.rows
      .map((r) => ({ accountId: r.accountId, debit: parseAmountInput(edits[r.accountId]?.debit ?? ""), credit: parseAmountInput(edits[r.accountId]?.credit ?? "") }))
      .filter((x) => x.debit > 0 || x.credit > 0);
    if (lines.length === 0) { showValidationError(t.picker.obEmptyErr); return; }
    if (submitForPosting && totals.diff !== 0) {
      showValidationError(`${t.picker.obUnbalancedErr} (${t.openingBalances.difference}: ${formatIdr(totals.diff)})`);
      return;
    }

    setSaving(true);
    setErrorState(null);
    setSavedBanner(null);
    try {
      await apiFetch("/opening-balances", { method: "PUT", companyId: activeCompanyId, body: JSON.stringify({ lines, submitForPosting }) });
      await loadOpening();
      const okMsg = submitForPosting ? t.onboarding.toastOpeningSaved : t.picker.obDraftSaved;
      setSavedBanner({ co: activeCompanyId, msg: okMsg });
      showToast(okMsg, "success");
    } catch (err) {
      showValidationError(err instanceof Error ? err.message : "Error");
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
          <div data-tour="ob-actions" className="flex flex-wrap items-center gap-2">
            {activeCompanyId && <ReportExportToolbar companyId={activeCompanyId} companyCode={activeCompany?.code} reportType="opening-balances" year={fiscalYear} language={language} />}
            {canEdit && activeCompanyId && (
              <button type="button" onClick={() => setExcelImportOpen(true)} className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-[#0f172a] text-xs font-medium">
                <FileSpreadsheet className="w-3.5 h-3.5 text-[#0f766e]" aria-hidden="true" />
                <span>{t.doc.importExcelBtn}</span>
              </button>
            )}
          </div>
        </div>

        <div data-tour="ob-tabs">
          <UnderlineTabs
            activeKey={tab}
            onChange={setTab}
            ariaLabel={t.openingBalances.title}
            items={[
              { key: "input", label: t.openingBalances.tabInput },
              { key: "rollover", label: t.openingBalances.tabRollover },
            ]}
          />
        </div>

        {error && <div ref={errorRef} tabIndex={-1} className="outline-none"><AlertBanner tone="error">{error}</AlertBanner></div>}
        {tab === "input" && <AlertBanner tone="info">{t.rev29.obFlexibleNote}</AlertBanner>}
        {savedBannerMsg && sheet && (
          <AlertBanner tone="success" onDismiss={() => setSavedBanner(null)} dismissLabel={t.alerts.dismissLabel}>
            {savedBannerMsg} {sheet.journalNumber ? `(${sheet.journalNumber})` : ""}
          </AlertBanner>
        )}

        {tab === "input" && !sheet && !error && (
          <div className="bg-white border border-[#e2e8f0] rounded-md p-6 text-center text-xs text-[#475569]">{t.common.loading}</div>
        )}

        {tab === "input" && sheet && sheet.rows.length === 0 && <CompanySetupBanner company={activeCompany} language={language} />}

        {tab === "input" && sheet && sheet.rows.length > 0 && (
          <div data-tour="ob-grid">
            <OpeningBalanceGridSection
              sheet={sheet}
              visibleRows={visibleRows}
              edits={edits}
              totals={totals}
              searchQuery={searchQuery}
              filledOnly={filledOnly}
              canEdit={canEdit}
              canAutoBalance={Boolean(equityAccount)}
              saving={saving}
              language={language}
              onChangeSearch={setSearchQuery}
              onChangeFilledOnly={setFilledOnly}
              onChangeEdit={handleChangeEdit}
              onAutoBalanceEquity={handleAutoBalanceEquity}
              onSaveDraft={() => void persistOpening(false)}
              onSubmitPost={(e) => { e.preventDefault(); void persistOpening(true); }}
              onInspectJournal={(id) => void openJournal(id)}
            />
          </div>
        )}

        {tab === "rollover" && <OpeningRolloverPanel targetYear={targetYear} yearOptions={yearOptions} rollover={rollover} language={language} onChangeYear={setTargetYear} />}

        {activeCompanyId && canEdit && (
          <ExcelMasterImportDialog open={excelImportOpen} mode="opening-balances" companyId={activeCompanyId} companyCode={activeCompany?.code} language={language} onClose={() => setExcelImportOpen(false)} onImported={loadOpening} />
        )}

        {activeCompanyId && (
          <JournalDetailDialog key={inspecting?.id ?? "none"} journal={inspecting} companyId={activeCompanyId} language={language} isInternal={Boolean(isInternal)} onClose={closeJournal} onUpdated={loadOpening} />
        )}
      </div>
    </WorkspaceShell>
  );
}
