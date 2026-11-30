"use client";

import React, { useCallback, useEffect, useMemo, useState } from "react";
import Link from "next/link";
import { CalendarClock, Plus } from "lucide-react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { LossCarryforwardPanel } from "@/components/tax/LossCarryforwardPanel";
import { TaxTopSummaryCards, type LiveTaxPreview } from "@/components/tax/TaxSummaryWaterfallCard";
import { ManualAdjustmentsAndCreditsForm, type ManualRowDraft } from "@/components/tax/ManualAdjustmentsAndCreditsForm";
import { ReportExportToolbar } from "@/components/reports/ReportExportToolbar";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { ForbiddenView } from "@/components/ui/ForbiddenView";
import { UnderlineTabs } from "@/components/ui/UnderlineTabs";
import { useToast } from "@/context/ToastContext";
import { apiFetch } from "@/lib/api";
import { formatIdr, numberToIdrInput, parseAmountInput } from "@/lib/format";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { CorporateTaxComputationDto, ManualFiscalAdjustmentDto, TaxLossCarryforwardDto } from "@/types/accounting";

function toDraftRows(rows: ManualFiscalAdjustmentDto[]): ManualRowDraft[] {
  return rows.map((r) => ({
    id: r.id, description: r.description, regulationRef: r.regulationRef,
    posInput: r.positiveCorrection > 0 ? numberToIdrInput(r.positiveCorrection) : "",
    negInput: r.negativeCorrection > 0 ? numberToIdrInput(r.negativeCorrection) : "",
  }));
}

export default function TaxWorksheetsPage() {
  const { user, activeCompany, activeCompanyId, fiscalYear, language } = useWorkspace();
  const { showToast } = useToast();
  const t = getDictionary(language);
  const isInternal = user?.originType === "InternalFirm";
  const isBlocked = activeCompany?.effectiveRole === "ClientInput";
  const scopeKey = activeCompanyId ? `${activeCompanyId}:${fiscalYear}` : "";

  const [tab, setTab] = useState<"spt" | "loss">("spt");
  const [loaded, setLoaded] = useState<{ key: string; data: CorporateTaxComputationDto; losses: TaxLossCarryforwardDto[] } | null>(null);
  const [manualRows, setManualRows] = useState<ManualRowDraft[]>([]);
  const [c22, setC22] = useState("0");
  const [c23, setC23] = useState("0");
  const [c24, setC24] = useState("0");
  const [c25, setC25] = useState("0");
  const [notes, setNotes] = useState("");
  const [errorState, setErrorState] = useState<{ key: string; msg: string } | null>(null);
  const [statusState, setStatusState] = useState<{ key: string; msg: string } | null>(null);
  const [saving, setSaving] = useState(false);

  const data = loaded?.key === scopeKey ? loaded.data : null;
  const losses = useMemo(() => (loaded?.key === scopeKey ? loaded.losses : []), [loaded, scopeKey]);
  const error = errorState?.key === scopeKey ? errorState.msg : "";
  const statusMsg = statusState?.key === scopeKey ? statusState.msg : "";

  const hydrate = useCallback((key: string, ws: CorporateTaxComputationDto, lc: TaxLossCarryforwardDto[]) => {
    setLoaded({ key, data: ws, losses: lc });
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
    hydrate(`${activeCompanyId}:${fiscalYear}`, ws, lc);
  }, [activeCompanyId, fiscalYear, hydrate]);

  useEffect(() => {
    if (!activeCompanyId || isBlocked) return;
    let active = true;
    Promise.all([
      apiFetch<CorporateTaxComputationDto>(`/tax-worksheets?year=${fiscalYear}`, { companyId: activeCompanyId }),
      apiFetch<TaxLossCarryforwardDto[]>("/tax-worksheets/loss-carryforwards", { companyId: activeCompanyId }),
    ])
      .then(([ws, lc]) => { if (active) { hydrate(scopeKey, ws, lc); setErrorState(null); } })
      .catch((err) => active && setErrorState({ key: scopeKey, msg: err instanceof Error ? err.message : "Error" }));
    return () => { active = false; };
  }, [activeCompanyId, fiscalYear, isBlocked, scopeKey, hydrate]);

  const livePreview: LiveTaxPreview | null = useMemo(() => {
    if (!data) return null;
    const totalPos = data.accountReconciliations.reduce((s, r) => s + r.positiveCorrection, 0) + manualRows.reduce((s, r) => s + parseAmountInput(r.posInput), 0);
    const totalNeg = data.accountReconciliations.reduce((s, r) => s + r.negativeCorrection, 0) + manualRows.reduce((s, r) => s + parseAmountInput(r.negInput), 0);
    const fiscalNetIncome = data.commercialProfitBeforeTax + totalPos - totalNeg;
    const isUmkm = data.appliedRegime === "UmkmFinalPp55";

    let rem = Math.max(0, fiscalNetIncome), totalLossCompensated = 0;
    const eligible = [...losses].filter((l) => l.lossYear < data.taxYear && l.expiresInYear >= data.taxYear).sort((a, b) => a.lossYear - b.lossYear);
    for (const lr of eligible) {
      const used = isUmkm ? 0 : Math.min(lr.remainingAvailable, rem);
      rem -= used;
      totalLossCompensated += used;
    }

    const roundUnit = data.pkpRoundingUnit ?? 1000, smallLimit = data.smallTurnoverLimit ?? 4_800_000_000;
    const capLimit = data.facilityTurnoverCap ?? 50_000_000_000, umkmRate = (data.umkmRatePercent ?? 0.5) / 100;
    const gross31E = data.art31EGrossTurnover ?? data.commercialTurnover;
    const pkpRounded = rem <= 0 ? 0 : Math.floor(rem / roundUnit) * roundUnit;
    let corporateTaxPayable = 0, umkmFinalTaxEstimate = 0;
    if (isUmkm) {
      umkmFinalTaxEstimate = Math.round(Math.max(0, data.nonFinalTurnover) * umkmRate * 100) / 100;
    } else if (pkpRounded > 0) {
      let facPkp = 0, nonFacPkp = pkpRounded;
      if (gross31E <= smallLimit) { facPkp = pkpRounded; nonFacPkp = 0; }
      else if (gross31E <= capLimit && gross31E > 0) {
        facPkp = Math.round((smallLimit / gross31E) * pkpRounded);
        nonFacPkp = Math.max(0, pkpRounded - facPkp);
      }
      corporateTaxPayable = Math.round((facPkp * (data.facilityRatePercent / 100) + nonFacPkp * (data.standardRatePercent / 100)) * 100) / 100;
    }
    const cr22 = parseAmountInput(c22), cr23 = parseAmountInput(c23), cr24 = parseAmountInput(c24), cr25 = parseAmountInput(c25);
    const totalTaxCredits = cr22 + cr23 + cr24 + cr25;
    const underOrOverPaymentAmount = isUmkm ? (totalTaxCredits > 0 ? -totalTaxCredits : 0) : corporateTaxPayable - totalTaxCredits;
    const settlementStatus = isUmkm
      ? (totalTaxCredits > 0 ? "LebihBayar_PPh28A" : "Final_UMKM_PP55")
      : (underOrOverPaymentAmount > 0 ? "KurangBayar_PPh29" : underOrOverPaymentAmount < 0 ? "LebihBayar_PPh28A" : "Nihil");
    const estimatedNextYearMonthlyPph25 = isUmkm ? 0 : Math.round((Math.max(0, corporateTaxPayable - cr22 - cr23 - cr24) / 12) * 100) / 100;
    return { totalPos, totalNeg, fiscalNetIncome, totalLossCompensated, pkpRounded, corporateTaxPayable, umkmFinalTaxEstimate, totalTaxCredits, underOrOverPaymentAmount, settlementStatus, estimatedNextYearMonthlyPph25 };
  }, [data, manualRows, losses, c22, c23, c24, c25]);

  const hasUnsavedChanges = useMemo(() => {
    if (!data || !livePreview) return false;
    return livePreview.totalPos !== data.totalPositiveCorrections || livePreview.totalNeg !== data.totalNegativeCorrections || livePreview.totalTaxCredits !== data.totalTaxCredits || notes.trim() !== (data.notes ?? "").trim();
  }, [data, livePreview, notes]);

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!activeCompanyId) return;
    const missingIdx = manualRows.findIndex((r) => (parseAmountInput(r.posInput) > 0 || parseAmountInput(r.negInput) > 0) && !r.description.trim());
    if (missingIdx !== -1) {
      setErrorState({ key: scopeKey, msg: t.masterUx.taxMissingDescErr });
      showToast(t.masterUx.taxMissingDescErr, "error");
      document.getElementById(`adj-desc-${missingIdx}`)?.focus();
      return;
    }

    setSaving(true); setErrorState(null); setStatusState(null);
    try {
      const payloadRows: ManualFiscalAdjustmentDto[] = manualRows
        .map((r) => ({ id: r.id, description: r.description.trim(), regulationRef: r.regulationRef.trim() || "PMK", positiveCorrection: parseAmountInput(r.posInput), negativeCorrection: parseAmountInput(r.negInput) }))
        .filter((r) => r.description || r.positiveCorrection > 0 || r.negativeCorrection > 0);

      const updated = await apiFetch<CorporateTaxComputationDto>(`/tax-worksheets?year=${fiscalYear}`, {
        method: "PUT", companyId: activeCompanyId,
        body: JSON.stringify({ manualAdjustments: payloadRows, creditPph22: parseAmountInput(c22), creditPph23: parseAmountInput(c23), creditPph24: parseAmountInput(c24), creditPph25: parseAmountInput(c25), notes }),
      });
      hydrate(scopeKey, updated, losses);
      setStatusState({ key: scopeKey, msg: t.masterUx.taxSavedToast });
      showToast(t.masterUx.taxSavedToast, "success");
    } catch (err) {
      const msg = err instanceof Error ? err.message : "Error";
      setErrorState({ key: scopeKey, msg });
      showToast(msg, "error");
    } finally { setSaving(false); }
  };

  if (isBlocked) return <ForbiddenView language={language} />;

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-lg font-semibold text-[#0f172a]">{t.taxWorksheets.title}</h1>
            <p className="text-xs text-[#475569] mt-0.5">{t.taxWorksheets.desc}</p>
          </div>
          <div data-tour="tw-actions" className="flex flex-wrap items-center gap-2">
            {activeCompanyId && <ReportExportToolbar companyId={activeCompanyId} companyCode={activeCompany?.code} reportType="tax-reconciliation" year={fiscalYear} language={language} />}
            <Link href="/periods" className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-xs font-medium text-[#0f172a]">
              <CalendarClock className="w-3.5 h-3.5 text-[#1e3a8a]" aria-hidden="true" />
              <span>{t.auditUx.goAnnualCloseLink}</span>
            </Link>
            {isInternal && (
              <Link href="/journals?action=new" className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md border border-[#1e3a8a] bg-white hover:bg-[#eff6ff] text-xs font-semibold text-[#1e3a8a]">
                <Plus className="w-3.5 h-3.5" aria-hidden="true" />
                <span>{t.auditUx.recordPph29Link}</span>
              </Link>
            )}
          </div>
        </div>

        <div data-tour="tw-tabs">
          <UnderlineTabs
            activeKey={tab}
            onChange={setTab}
            ariaLabel={t.taxWorksheets.title}
            items={[
              { key: "spt", label: t.taxWorksheets.tabReconciliation },
              { key: "loss", label: `${t.taxWorksheets.tabLossCarryforward} (${losses.length})` },
            ]}
          />
        </div>

        {error && <AlertBanner tone="error">{error}</AlertBanner>}
        {statusMsg && <AlertBanner tone="success">{statusMsg}</AlertBanner>}

        {tab === "spt" && !data && !error && (
          <div className="bg-white border border-[#e2e8f0] rounded-md p-6 text-center text-xs text-[#475569]">{t.common.loading}</div>
        )}

        {tab === "spt" && data && livePreview && (
          <div className="space-y-4 text-xs">
            <div data-tour="tw-summary"><TaxTopSummaryCards data={data} live={livePreview} hasUnsaved={hasUnsavedChanges} language={language} /></div>
            <div data-tour="tw-recon-table" className="table-wrapper">
              <table className="fin-table">
                <thead>
                  <tr>
                    <th scope="col">{t.coa.code}</th>
                    <th scope="col">{t.taxWorksheets.autoSection}</th>
                    <th scope="col" className="text-right">{t.polish.commercialCol}</th>
                    <th scope="col" className="text-right">{t.taxWorksheets.posCorrection}</th>
                    <th scope="col" className="text-right">{t.taxWorksheets.negCorrection}</th>
                    <th scope="col" className="text-right">{t.polish.fiscalCol}</th>
                    <th scope="col">{t.polish.reasonBasisCol}</th>
                  </tr>
                </thead>
                <tbody>
                  {data.accountReconciliations.map((r) => (
                    <tr key={r.accountId}>
                      <td className="font-mono-num font-semibold text-[#1e3a8a]">
                        <Link href={`/general-ledger?accountId=${encodeURIComponent(r.accountId)}&fromMonth=1&toMonth=12`} title={t.auditUx.viewLedgerLink} className="hover:underline">
                          {r.accountCode}
                        </Link>
                      </td>
                      <td>{language === "zh" ? r.nameZh : r.nameId}</td>
                      <td className={`text-right font-mono-num ${r.commercialAmount < 0 ? "text-[#b91c1c]" : ""}`}>{formatIdr(r.commercialAmount)}</td>
                      <td className="text-right font-mono-num text-[#b91c1c]">{r.positiveCorrection > 0 ? formatIdr(r.positiveCorrection) : "-"}</td>
                      <td className="text-right font-mono-num text-[#0f766e]">{r.negativeCorrection > 0 ? formatIdr(r.negativeCorrection) : "-"}</td>
                      <td className={`text-right font-mono-num font-semibold ${r.fiscalAmount < 0 ? "text-[#b91c1c]" : ""}`}>{formatIdr(r.fiscalAmount)}</td>
                      <td className="text-[11px] text-[#475569]">{language === "zh" && r.reasonZh ? r.reasonZh : r.reasonCode}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <div data-tour="tw-manual-form">
              <ManualAdjustmentsAndCreditsForm
                data={data} live={livePreview} language={language} isInternal={Boolean(isInternal)} saving={saving}
                manualRows={manualRows} c22={c22} c23={c23} c24={c24} c25={c25} notes={notes}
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
          </div>
        )}

        {tab === "loss" && activeCompanyId && (
          <LossCarryforwardPanel companyId={activeCompanyId} language={language} isInternal={Boolean(isInternal)} items={losses} onChanged={() => void reloadAll()} />
        )}
      </div>
    </WorkspaceShell>
  );
}
