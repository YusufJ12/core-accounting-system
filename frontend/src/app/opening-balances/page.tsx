"use client";

import React, { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { FileSpreadsheet } from "lucide-react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { OpeningBalanceGridSection } from "@/components/journals/OpeningBalanceGridSection";
import { OpeningRolloverPanel } from "@/components/journals/OpeningRolloverPanel";
import { ReportExportToolbar } from "@/components/reports/ReportExportToolbar";
import { CompanySetupBanner } from "@/components/shell/CompanySetupBanner";
import { AlertBanner } from "@/components/ui/AlertBanner";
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
  const errorRef = useRef<HTMLDivElement>(null);

  const [tab, setTab] = useState<"input" | "rollover">("input");
  const [sheet, setSheet] = useState<OpeningBalanceSheetDto | null>(null);
  const [edits, setEdits] = useState<Record<string, { debit: string; credit: string }>>({});
  const [searchQuery, setSearchQuery] = useState("");
  const [filledOnly, setFilledOnly] = useState(false);
  const [rollover, setRollover] = useState<RolloverPreviewDto | null>(null);
  const [targetYear, setTargetYear] = useState<number>(fiscalYear + 1);
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);
  const [savedBannerMsg, setSavedBannerMsg] = useState("");
  const [excelImportOpen, setExcelImportOpen] = useState(false);

  const applySheetData = useCallback((data: OpeningBalanceSheetDto) => {
    setSheet(data);
    const nextEdits: Record<string, { debit: string; credit: string }> = {};
    for (const r of data.rows) {
      nextEdits[r.accountId] = { debit: numberToIdrInput(r.debit), credit: numberToIdrInput(r.credit) };
    }
    setEdits(nextEdits);
  }, []);

  const loadOpening = useCallback(async () => {
    if (!activeCompanyId) return;
    const data = await apiFetch<OpeningBalanceSheetDto>("/opening-balances", { companyId: activeCompanyId });
    applySheetData(data);
    await refreshCompanies();
  }, [activeCompanyId, applySheetData, refreshCompanies]);

  useEffect(() => {
    if (!activeCompanyId) return;
    let active = true;
    apiFetch<OpeningBalanceSheetDto>("/opening-balances", { companyId: activeCompanyId })
      .then((data) => {
        if (!active) return;
        applySheetData(data);
        setError("");
      })
      .catch((err) => active && setError(err instanceof Error ? err.message : "Error"));
    return () => { active = false; };
  }, [activeCompanyId, applySheetData]);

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

  const equityAccount = useMemo(
    () =>
      sheet?.rows.find((r) => r.accountCode === "312") ??
      sheet?.rows.find((r) => r.accountCode === "300") ??
      sheet?.rows.find((r) => r.accountCode.startsWith("3")),
    [sheet]
  );

  const handleChangeEdit = (accountId: string, side: "debit" | "credit", val: string) => {
    setEdits((prev) => {
      const cur = prev[accountId] ?? { debit: "", credit: "" };
      const num = parseAmountInput(val);
      if (side === "debit") {
        const nextDebit = val === "0" && parseAmountInput(cur.credit) > 0 ? "" : val;
        return { ...prev, [accountId]: { debit: nextDebit, credit: num > 0 ? "" : cur.credit } };
      }
      const nextCredit = val === "0" && parseAmountInput(cur.debit) > 0 ? "" : val;
      return { ...prev, [accountId]: { debit: num > 0 ? "" : cur.debit, credit: nextCredit } };
    });
  };

  const handleAutoBalanceEquity = () => {
    if (!sheet || !equityAccount) return;
    let otherDebit = 0;
    let otherCredit = 0;
    for (const r of sheet.rows) {
      if (r.accountId === equityAccount.accountId) continue;
      const cur = edits[r.accountId];
      if (!cur) continue;
      otherDebit += parseAmountInput(cur.debit);
      otherCredit += parseAmountInput(cur.credit);
    }
    const needed = Math.round((otherDebit - otherCredit) * 10000) / 10000;
    setEdits((prev) => ({
      ...prev,
      [equityAccount.accountId]:
        needed > 0
          ? { debit: "", credit: numberToIdrInput(needed) }
          : needed < 0
            ? { debit: numberToIdrInput(Math.abs(needed)), credit: "" }
            : { debit: "", credit: "" },
    }));
    setError("");
  };

  const buildLinesPayload = () =>
    (sheet?.rows ?? [])
      .map((r) => ({
        accountId: r.accountId,
        debit: parseAmountInput(edits[r.accountId]?.debit ?? ""),
        credit: parseAmountInput(edits[r.accountId]?.credit ?? ""),
      }))
      .filter((x) => x.debit > 0 || x.credit > 0);

  const showValidationError = (msg: string) => {
    setError(msg);
    showToast(msg, "error");
    window.setTimeout(() => errorRef.current?.focus(), 0);
  };

  const persistOpening = async (submitForPosting: boolean) => {
    if (!activeCompanyId || !sheet) return;
    const lines = buildLinesPayload();
    if (lines.length === 0) {
      showValidationError(t.picker.obEmptyErr);
      return;
    }
    if (submitForPosting && totals.diff !== 0) {
      showValidationError(`${t.picker.obUnbalancedErr} (${t.openingBalances.difference}: ${formatIdr(totals.diff)})`);
      return;
    }

    setSaving(true);
    setError("");
    setSavedBannerMsg("");
    try {
      await apiFetch("/opening-balances", {
        method: "PUT",
        companyId: activeCompanyId,
        body: JSON.stringify({ lines, submitForPosting }),
      });
      await loadOpening();
      const okMsg = submitForPosting ? t.onboarding.toastOpeningSaved : t.picker.obDraftSaved;
      setSavedBannerMsg(okMsg);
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
          <div className="flex flex-wrap items-center gap-2">
            {activeCompanyId && (
              <ReportExportToolbar companyId={activeCompanyId} companyCode={activeCompany?.code} reportType="opening-balances" year={fiscalYear} language={language} />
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

        {error && (
          <div ref={errorRef} tabIndex={-1} className="outline-none">
            <AlertBanner tone="error">{error}</AlertBanner>
          </div>
        )}
        {savedBannerMsg && sheet && (
          <AlertBanner tone="success" onDismiss={() => setSavedBannerMsg("")} dismissLabel={t.alerts.dismissLabel}>
            {savedBannerMsg} {sheet.journalNumber ? `(${sheet.journalNumber})` : ""}
          </AlertBanner>
        )}

        {tab === "input" && sheet && sheet.rows.length === 0 && <CompanySetupBanner company={activeCompany} language={language} />}

        {tab === "input" && sheet && sheet.rows.length > 0 && (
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
            onSubmitPost={(e) => {
              e.preventDefault();
              void persistOpening(true);
            }}
          />
        )}

        {tab === "rollover" && <OpeningRolloverPanel targetYear={targetYear} rollover={rollover} language={language} onChangeYear={setTargetYear} />}

        {activeCompanyId && canEdit && (
          <ExcelMasterImportDialog open={excelImportOpen} mode="opening-balances" companyId={activeCompanyId} companyCode={activeCompany?.code} language={language} onClose={() => setExcelImportOpen(false)} onImported={loadOpening} />
        )}
      </div>
    </WorkspaceShell>
  );
}
