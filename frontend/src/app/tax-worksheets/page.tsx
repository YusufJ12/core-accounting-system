"use client";

import React, { useCallback, useEffect, useMemo, useState } from "react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { LossCarryforwardPanel } from "@/components/tax/LossCarryforwardPanel";
import { TaxTopSummaryCards, type LiveTaxPreview } from "@/components/tax/TaxSummaryWaterfallCard";
import { ManualAdjustmentsAndCreditsForm, type ManualRowDraft } from "@/components/tax/ManualAdjustmentsAndCreditsForm";
import { ReportExportToolbar } from "@/components/reports/ReportExportToolbar";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { useToast } from "@/context/ToastContext";
import { apiFetch } from "@/lib/api";
import { formatIdr, numberToIdrInput, parseAmountInput } from "@/lib/format";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { CorporateTaxComputationDto, ManualFiscalAdjustmentDto, TaxLossCarryforwardDto } from "@/types/accounting";

function toDraftRows(rows: ManualFiscalAdjustmentDto[]): ManualRowDraft[] {
  return rows.map((r) => ({
    id: r.id,
    description: r.description,
    regulationRef: r.regulationRef,
    posInput: r.positiveCorrection > 0 ? numberToIdrInput(r.positiveCorrection) : "",
    negInput: r.negativeCorrection > 0 ? numberToIdrInput(r.negativeCorrection) : "",
  }));
}

export default function TaxWorksheetsPage() {
  const { user, activeCompany, activeCompanyId, fiscalYear, language } = useWorkspace();
  const { showToast } = useToast();
  const t = getDictionary(language);
  const isInternal = user?.originType === "InternalFirm";

  const [tab, setTab] = useState<"spt" | "loss">("spt");
  const [data, setData] = useState<CorporateTaxComputationDto | null>(null);
  const [losses, setLosses] = useState<TaxLossCarryforwardDto[]>([]);
  const [manualRows, setManualRows] = useState<ManualRowDraft[]>([]);
  const [c22, setC22] = useState("0");
  const [c23, setC23] = useState("0");
  const [c24, setC24] = useState("0");
  const [c25, setC25] = useState("0");
  const [notes, setNotes] = useState("");
  const [error, setError] = useState("");
  const [statusMsg, setStatusMsg] = useState("");
  const [saving, setSaving] = useState(false);

  const hydrate = useCallback((ws: CorporateTaxComputationDto) => {
    setData(ws);
    setManualRows(toDraftRows(ws.manualAdjustments));
    setC22(ws.creditPph22 > 0 ? numberToIdrInput(ws.creditPph22) : "0");
    setC23(ws.creditPph23 > 0 ? numberToIdrInput(ws.creditPph23) : "0");
    setC24(ws.creditPph24 > 0 ? numberToIdrInput(ws.creditPph24) : "0");
    setC25(ws.creditPph25 > 0 ? numberToIdrInput(ws.creditPph25) : "0");
    setNotes(ws.notes ?? "");
  }, []);

  const reloadAll = useCallback(async () => {
    if (!activeCompanyId) return;
    const [ws, lc] = await Promise.all([
      apiFetch<CorporateTaxComputationDto>(`/tax-worksheets?year=${fiscalYear}`, { companyId: activeCompanyId }),
      apiFetch<TaxLossCarryforwardDto[]>("/tax-worksheets/loss-carryforwards", { companyId: activeCompanyId }),
    ]);
    hydrate(ws);
    setLosses(lc);
  }, [activeCompanyId, fiscalYear, hydrate]);

  useEffect(() => {
    if (!activeCompanyId) return;
    let active = true;
    Promise.all([
      apiFetch<CorporateTaxComputationDto>(`/tax-worksheets?year=${fiscalYear}`, { companyId: activeCompanyId }),
      apiFetch<TaxLossCarryforwardDto[]>("/tax-worksheets/loss-carryforwards", { companyId: activeCompanyId }),
    ])
      .then(([ws, lc]) => { if (active) { hydrate(ws); setLosses(lc); setError(""); } })
      .catch((err) => active && setError(err instanceof Error ? err.message : "Error"));
    return () => { active = false; };
  }, [activeCompanyId, fiscalYear, hydrate]);

  const livePreview: LiveTaxPreview | null = useMemo(() => {
    if (!data) return null;
    const autoPos = data.accountReconciliations.reduce((s, r) => s + r.positiveCorrection, 0);
    const autoNeg = data.accountReconciliations.reduce((s, r) => s + r.negativeCorrection, 0);
    const manPos = manualRows.reduce((s, r) => s + parseAmountInput(r.posInput), 0);
    const manNeg = manualRows.reduce((s, r) => s + parseAmountInput(r.negInput), 0);
    const totalPos = autoPos + manPos;
    const totalNeg = autoNeg + manNeg;
    const fiscalNetIncome = data.commercialProfitBeforeTax + totalPos - totalNeg;

    let rem = Math.max(0, fiscalNetIncome);
    let totalLossCompensated = 0;
    const eligible = [...losses].filter((l) => l.lossYear < data.taxYear && l.expiresInYear >= data.taxYear).sort((a, b) => a.lossYear - b.lossYear);
    for (const lr of eligible) {
      const used = data.appliedRegime === "UmkmFinalPp55" ? 0 : Math.min(lr.remainingAvailable, rem);
      rem -= used;
      totalLossCompensated += used;
    }

    const pkpRounded = rem <= 0 ? 0 : Math.floor(rem / 1000) * 1000;
    let corporateTaxPayable = 0;
    let umkmFinalTaxEstimate = 0;
    if (data.appliedRegime === "UmkmFinalPp55") {
      umkmFinalTaxEstimate = Math.round(data.commercialTurnover * 0.005 * 100) / 100;
    } else if (pkpRounded > 0) {
      let facPkp = 0;
      let nonFacPkp = pkpRounded;
      if (data.commercialTurnover <= 4_800_000_000) { facPkp = pkpRounded; nonFacPkp = 0; }
      else if (data.commercialTurnover <= 50_000_000_000) {
        facPkp = Math.round((4_800_000_000 / data.commercialTurnover) * pkpRounded);
        nonFacPkp = Math.max(0, pkpRounded - facPkp);
      }
      corporateTaxPayable = Math.round((facPkp * (data.facilityRatePercent / 100) + nonFacPkp * (data.standardRatePercent / 100)) * 100) / 100;
    }

    const cr22 = parseAmountInput(c22), cr23 = parseAmountInput(c23), cr24 = parseAmountInput(c24), cr25 = parseAmountInput(c25);
    const totalTaxCredits = cr22 + cr23 + cr24 + cr25;
    const underOrOverPaymentAmount = corporateTaxPayable - totalTaxCredits;
    const settlementStatus = underOrOverPaymentAmount > 0 ? "KurangBayar_PPh29" : underOrOverPaymentAmount < 0 ? "LebihBayar_PPh28A" : "Nihil";
    const estimatedNextYearMonthlyPph25 = Math.round((Math.max(0, corporateTaxPayable - cr22 - cr23 - cr24) / 12) * 100) / 100;

    return {
      totalPos, totalNeg, fiscalNetIncome, totalLossCompensated, pkpRounded,
      corporateTaxPayable, umkmFinalTaxEstimate, totalTaxCredits,
      underOrOverPaymentAmount, settlementStatus, estimatedNextYearMonthlyPph25,
    };
  }, [data, manualRows, losses, c22, c23, c24, c25]);

  const hasUnsavedChanges = useMemo(() => {
    if (!data || !livePreview) return false;
    return (
      livePreview.totalPos !== data.totalPositiveCorrections ||
      livePreview.totalNeg !== data.totalNegativeCorrections ||
      livePreview.totalTaxCredits !== data.totalTaxCredits ||
      notes.trim() !== (data.notes ?? "").trim()
    );
  }, [data, livePreview, notes]);

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!activeCompanyId) return;

    const missingIdx = manualRows.findIndex((r) => (parseAmountInput(r.posInput) > 0 || parseAmountInput(r.negInput) > 0) && !r.description.trim());
    if (missingIdx !== -1) {
      setError(t.masterUx.taxMissingDescErr);
      showToast(t.masterUx.taxMissingDescErr, "error");
      document.getElementById(`adj-desc-${missingIdx}`)?.focus();
      return;
    }

    setSaving(true);
    setError("");
    setStatusMsg("");
    try {
      const payloadRows: ManualFiscalAdjustmentDto[] = manualRows
        .map((r) => ({
          id: r.id,
          description: r.description.trim(),
          regulationRef: r.regulationRef.trim() || "PMK",
          positiveCorrection: parseAmountInput(r.posInput),
          negativeCorrection: parseAmountInput(r.negInput),
        }))
        .filter((r) => r.description || r.positiveCorrection > 0 || r.negativeCorrection > 0);

      const updated = await apiFetch<CorporateTaxComputationDto>(`/tax-worksheets?year=${fiscalYear}`, {
        method: "PUT",
        companyId: activeCompanyId,
        body: JSON.stringify({
          manualAdjustments: payloadRows,
          creditPph22: parseAmountInput(c22),
          creditPph23: parseAmountInput(c23),
          creditPph24: parseAmountInput(c24),
          creditPph25: parseAmountInput(c25),
          notes,
        }),
      });
      hydrate(updated);
      setStatusMsg(t.masterUx.taxSavedToast);
      showToast(t.masterUx.taxSavedToast, "success");
    } catch (err) {
      const msg = err instanceof Error ? err.message : "Error";
      setError(msg);
      showToast(msg, "error");
    } finally {
      setSaving(false);
    }
  };

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-lg font-semibold text-[#0f172a]">{t.taxWorksheets.title}</h1>
            <p className="text-xs text-[#475569] mt-0.5">{t.taxWorksheets.desc}</p>
          </div>
          {activeCompanyId && (
            <ReportExportToolbar companyId={activeCompanyId} companyCode={activeCompany?.code} reportType="tax-reconciliation" year={fiscalYear} language={language} />
          )}
        </div>

        <div className="flex flex-wrap gap-2 border-b border-[#e2e8f0] pb-2" role="tablist">
          <button type="button" role="tab" aria-selected={tab === "spt"} onClick={() => setTab("spt")} className={`px-3 py-1.5 rounded-md text-xs font-semibold ${tab === "spt" ? "bg-[#1e3a8a] text-white" : "bg-white border border-[#cbd5e1] text-[#334155]"}`}>
            {t.taxWorksheets.tabReconciliation}
          </button>
          <button type="button" role="tab" aria-selected={tab === "loss"} onClick={() => setTab("loss")} className={`px-3 py-1.5 rounded-md text-xs font-semibold ${tab === "loss" ? "bg-[#1e3a8a] text-white" : "bg-white border border-[#cbd5e1] text-[#334155]"}`}>
            {t.taxWorksheets.tabLossCarryforward} ({losses.length})
          </button>
        </div>

        {error && <AlertBanner tone="error">{error}</AlertBanner>}
        {statusMsg && <AlertBanner tone="success">{statusMsg}</AlertBanner>}

        {tab === "spt" && data && livePreview && (
          <div className="space-y-4 text-xs">
            <TaxTopSummaryCards data={data} live={livePreview} hasUnsaved={hasUnsavedChanges} language={language} />

            <div className="table-wrapper">
              <table className="fin-table">
                <thead>
                  <tr>
                    <th scope="col">{t.coa.code}</th>
                    <th scope="col">{t.taxWorksheets.autoSection}</th>
                    <th scope="col" className="text-right">Komersial</th>
                    <th scope="col" className="text-right">{t.taxWorksheets.posCorrection}</th>
                    <th scope="col" className="text-right">{t.taxWorksheets.negCorrection}</th>
                    <th scope="col" className="text-right">Fiskal</th>
                    <th scope="col">Dasar Koreksi</th>
                  </tr>
                </thead>
                <tbody>
                  {data.accountReconciliations.map((r) => (
                    <tr key={r.accountId}>
                      <td className="font-mono-num font-semibold text-[#1e3a8a]">{r.accountCode}</td>
                      <td>{language === "zh" ? r.nameZh : r.nameId}</td>
                      <td className="text-right font-mono-num">{formatIdr(r.commercialAmount)}</td>
                      <td className="text-right font-mono-num text-[#b91c1c]">{r.positiveCorrection > 0 ? formatIdr(r.positiveCorrection) : "-"}</td>
                      <td className="text-right font-mono-num text-[#0f766e]">{r.negativeCorrection > 0 ? formatIdr(r.negativeCorrection) : "-"}</td>
                      <td className="text-right font-mono-num font-semibold">{formatIdr(r.fiscalAmount)}</td>
                      <td className="text-[11px] text-[#475569]">{r.reasonCode}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <ManualAdjustmentsAndCreditsForm
              data={data}
              live={livePreview}
              language={language}
              isInternal={Boolean(isInternal)}
              saving={saving}
              manualRows={manualRows}
              c22={c22} c23={c23} c24={c24} c25={c25} notes={notes}
              onAddManualRow={() => setManualRows((p) => [...p, { id: `ADJ-${Date.now()}`, description: "", regulationRef: "PMK", posInput: "", negInput: "" }])}
              onChangeManualRow={(idx, patch) => setManualRows((p) => p.map((x, i) => (i === idx ? { ...x, ...patch } : x)))}
              onRemoveManualRow={(idx) => setManualRows((p) => p.filter((_, i) => i !== idx))}
              onChangeCredit={(k, v) => { if (k === "c22") setC22(v); else if (k === "c23") setC23(v); else if (k === "c24") setC24(v); else setC25(v); }}
              onChangeNotes={setNotes}
              onSyncFromLedger={() => {
                setC22(data.ledgerPrepaidPph22 > 0 ? numberToIdrInput(data.ledgerPrepaidPph22) : "0");
                setC23(data.ledgerPrepaidPph23 > 0 ? numberToIdrInput(data.ledgerPrepaidPph23) : "0");
                setC25(data.ledgerPrepaidPph25 > 0 ? numberToIdrInput(data.ledgerPrepaidPph25) : "0");
              }}
              onSubmit={handleSave}
            />
          </div>
        )}

        {tab === "loss" && activeCompanyId && (
          <LossCarryforwardPanel companyId={activeCompanyId} language={language} isInternal={Boolean(isInternal)} items={losses} onChanged={() => void reloadAll()} />
        )}
      </div>
    </WorkspaceShell>
  );
}
