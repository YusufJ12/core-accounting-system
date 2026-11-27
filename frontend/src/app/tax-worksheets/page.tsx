"use client";

import React, { useEffect, useState } from "react";
import { Plus, Save, Trash2 } from "lucide-react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { LossCarryforwardPanel } from "@/components/tax/LossCarryforwardPanel";
import { ReportExportToolbar } from "@/components/reports/ReportExportToolbar";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { AmountInput } from "@/components/ui/AmountInput";
import { apiFetch } from "@/lib/api";
import { formatIdr, numberToIdrInput, parseAmountInput } from "@/lib/format";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { CorporateTaxComputationDto, ManualFiscalAdjustmentDto, TaxLossCarryforwardDto } from "@/types/accounting";

export default function TaxWorksheetsPage() {
  const { user, activeCompany, activeCompanyId, fiscalYear, language } = useWorkspace();
  const t = getDictionary(language);
  const isInternal = user?.originType === "InternalFirm";

  const [tab, setTab] = useState<"spt" | "loss">("spt");
  const [data, setData] = useState<CorporateTaxComputationDto | null>(null);
  const [losses, setLosses] = useState<TaxLossCarryforwardDto[]>([]);
  const [manualRows, setManualRows] = useState<ManualFiscalAdjustmentDto[]>([]);
  const [c22, setC22] = useState("0");
  const [c23, setC23] = useState("0");
  const [c24, setC24] = useState("0");
  const [c25, setC25] = useState("0");
  const [notes, setNotes] = useState("");
  const [error, setError] = useState("");
  const [statusMsg, setStatusMsg] = useState("");
  const [saving, setSaving] = useState(false);

  const hydrate = (ws: CorporateTaxComputationDto) => {
    setData(ws);
    setManualRows(ws.manualAdjustments);
    setC22(ws.creditPph22 > 0 ? numberToIdrInput(ws.creditPph22) : "0");
    setC23(ws.creditPph23 > 0 ? numberToIdrInput(ws.creditPph23) : "0");
    setC24(ws.creditPph24 > 0 ? numberToIdrInput(ws.creditPph24) : "0");
    setC25(ws.creditPph25 > 0 ? numberToIdrInput(ws.creditPph25) : "0");
    setNotes(ws.notes ?? "");
  };

  const reloadAll = async () => {
    if (!activeCompanyId) return;
    const [ws, lc] = await Promise.all([
      apiFetch<CorporateTaxComputationDto>(`/tax-worksheets?year=${fiscalYear}`, { companyId: activeCompanyId }),
      apiFetch<TaxLossCarryforwardDto[]>("/tax-worksheets/loss-carryforwards", { companyId: activeCompanyId }),
    ]);
    hydrate(ws);
    setLosses(lc);
  };

  useEffect(() => {
    if (!activeCompanyId) return;
    let active = true;
    Promise.all([
      apiFetch<CorporateTaxComputationDto>(`/tax-worksheets?year=${fiscalYear}`, { companyId: activeCompanyId }),
      apiFetch<TaxLossCarryforwardDto[]>("/tax-worksheets/loss-carryforwards", { companyId: activeCompanyId }),
    ])
      .then(([ws, lc]) => {
        if (!active) return;
        hydrate(ws);
        setLosses(lc);
        setError("");
      })
      .catch((err) => active && setError(err instanceof Error ? err.message : "Error"));
    return () => {
      active = false;
    };
  }, [activeCompanyId, fiscalYear]);

  const handleSave = async () => {
    if (!activeCompanyId) return;
    setSaving(true);
    setError("");
    setStatusMsg("");
    try {
      const updated = await apiFetch<CorporateTaxComputationDto>(`/tax-worksheets?year=${fiscalYear}`, {
        method: "PUT",
        companyId: activeCompanyId,
        body: JSON.stringify({
          manualAdjustments: manualRows.filter((r) => r.description.trim()),
          creditPph22: parseAmountInput(c22),
          creditPph23: parseAmountInput(c23),
          creditPph24: parseAmountInput(c24),
          creditPph25: parseAmountInput(c25),
          notes,
        }),
      });
      hydrate(updated);
      setStatusMsg(t.taxWorksheets.saveWorksheet);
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
            <h1 className="text-lg font-semibold text-[#0f172a]">{t.taxWorksheets.title}</h1>
            <p className="text-xs text-[#475569] mt-0.5">{t.taxWorksheets.desc}</p>
          </div>
          {activeCompanyId && (
            <ReportExportToolbar
              companyId={activeCompanyId}
              companyCode={activeCompany?.code}
              reportType="tax-reconciliation"
              year={fiscalYear}
              language={language}
            />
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

        {tab === "spt" && data && (
          <div className="space-y-4 text-xs">
            <div className="grid grid-cols-2 lg:grid-cols-4 gap-3">
              <div className="bg-white border border-[#e2e8f0] rounded-md p-3">
                <div className="text-[#475569]">{t.taxWorksheets.commercialTurnover}</div>
                <div className="text-base font-mono-num font-semibold text-[#0f172a] mt-0.5">{formatIdr(data.commercialTurnover)}</div>
                <div className="text-[11px] text-[#475569]">{t.regimes[data.appliedRegime]}</div>
              </div>
              <div className="bg-white border border-[#e2e8f0] rounded-md p-3">
                <div className="text-[#475569]">{t.taxWorksheets.fiscalIncome}</div>
                <div className={`text-base font-mono-num font-semibold mt-0.5 ${data.fiscalNetIncome < 0 ? "text-[#b91c1c]" : "text-[#0f172a]"}`}>
                  {formatIdr(data.fiscalNetIncome)}
                </div>
                <div className="text-[11px] text-[#475569]">{t.taxWorksheets.pkpRounded}: {formatIdr(data.taxableIncomePkpRounded)}</div>
              </div>
              <div className="bg-white border border-[#e2e8f0] rounded-md p-3">
                <div className="text-[#475569]">{t.taxWorksheets.taxPayable}</div>
                <div className="text-base font-mono-num font-semibold text-[#1e3a8a] mt-0.5">
                  {formatIdr(data.appliedRegime === "UmkmFinalPp55" ? data.umkmFinalTaxEstimate : data.corporateTaxPayable)}
                </div>
                <div className="text-[11px] text-[#475569]">{data.appliedRegulationRef}</div>
              </div>
              <div className="bg-white border border-[#e2e8f0] rounded-md p-3">
                <div className="text-[#475569]">{t.taxWorksheets.settlement}</div>
                <div className={`text-base font-mono-num font-semibold mt-0.5 ${data.underOrOverPaymentAmount > 0 ? "text-[#b91c1c]" : "text-[#0f766e]"}`}>
                  {formatIdr(data.underOrOverPaymentAmount)}
                </div>
                <div className="text-[11px] text-[#475569]">
                  {t.taxWorksheets.statuses[data.settlementStatus as keyof typeof t.taxWorksheets.statuses] ?? data.settlementStatus}
                </div>
              </div>
            </div>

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

            <section className="bg-white border border-[#e2e8f0] rounded-md p-4 space-y-3">
              <div className="flex items-center justify-between">
                <h2 className="font-semibold text-[#0f172a]">{t.taxWorksheets.manualSection}</h2>
                {isInternal && (
                  <button
                    type="button"
                    onClick={() =>
                      setManualRows((p) => [
                        ...p,
                        { id: `ADJ-${Date.now()}`, description: "", regulationRef: "PMK", positiveCorrection: 0, negativeCorrection: 0 },
                      ])
                    }
                    className="inline-flex items-center gap-1 h-8 px-2.5 rounded border border-[#cbd5e1] bg-white"
                  >
                    <Plus className="w-3.5 h-3.5" aria-hidden="true" />
                    <span>{t.taxWorksheets.addManualRow}</span>
                  </button>
                )}
              </div>

              {manualRows.map((m, idx) => (
                <div key={m.id} className="grid grid-cols-1 sm:grid-cols-12 gap-2 items-center">
                  <input
                    disabled={!isInternal}
                    placeholder={t.journals.description}
                    value={m.description}
                    onChange={(e) => setManualRows((p) => p.map((x, i) => (i === idx ? { ...x, description: e.target.value } : x)))}
                    className="sm:col-span-5 h-8 px-2 border border-[#cbd5e1] rounded"
                  />
                  <input
                    disabled={!isInternal}
                    placeholder="Dasar PMK"
                    value={m.regulationRef}
                    onChange={(e) => setManualRows((p) => p.map((x, i) => (i === idx ? { ...x, regulationRef: e.target.value } : x)))}
                    className="sm:col-span-2 h-8 px-2 border border-[#cbd5e1] rounded"
                  />
                  <AmountInput
                    disabled={!isInternal}
                    ariaLabel={`+ Positif ${idx + 1}`}
                    placeholder="+ Positif"
                    value={m.positiveCorrection > 0 ? numberToIdrInput(m.positiveCorrection) : ""}
                    onChange={(val) =>
                      setManualRows((p) => p.map((x, i) => (i === idx ? { ...x, positiveCorrection: parseAmountInput(val) } : x)))
                    }
                    className="sm:col-span-2 h-8 px-2 border border-[#cbd5e1] rounded text-right font-mono-num bg-white disabled:bg-[#f8fafc]"
                  />
                  <AmountInput
                    disabled={!isInternal}
                    ariaLabel={`- Negatif ${idx + 1}`}
                    placeholder="- Negatif"
                    value={m.negativeCorrection > 0 ? numberToIdrInput(m.negativeCorrection) : ""}
                    onChange={(val) =>
                      setManualRows((p) => p.map((x, i) => (i === idx ? { ...x, negativeCorrection: parseAmountInput(val) } : x)))
                    }
                    className="sm:col-span-2 h-8 px-2 border border-[#cbd5e1] rounded text-right font-mono-num bg-white disabled:bg-[#f8fafc]"
                  />
                  {isInternal && (
                    <button type="button" onClick={() => setManualRows((p) => p.filter((_, i) => i !== idx))} className="sm:col-span-1 p-1 text-[#b91c1c]">
                      <Trash2 className="w-3.5 h-3.5" aria-hidden="true" />
                    </button>
                  )}
                </div>
              ))}

              <div className="pt-2 border-t border-[#e2e8f0]">
                <h3 className="font-semibold text-[#0f172a] mb-2">{t.taxWorksheets.creditsSection}</h3>
                <div className="grid grid-cols-2 sm:grid-cols-4 gap-3">
                  <div>
                    <label htmlFor="cr-22" className="block text-[#475569] mb-1">PPh Pasal 22</label>
                    <AmountInput id="cr-22" disabled={!isInternal} value={c22} onChange={setC22} className="w-full h-8 px-2 border border-[#cbd5e1] rounded text-right font-mono-num bg-white disabled:bg-[#f8fafc]" />
                  </div>
                  <div>
                    <label htmlFor="cr-23" className="block text-[#475569] mb-1">PPh Pasal 23</label>
                    <AmountInput id="cr-23" disabled={!isInternal} value={c23} onChange={setC23} className="w-full h-8 px-2 border border-[#cbd5e1] rounded text-right font-mono-num bg-white disabled:bg-[#f8fafc]" />
                  </div>
                  <div>
                    <label htmlFor="cr-24" className="block text-[#475569] mb-1">PPh Pasal 24 (LN)</label>
                    <AmountInput id="cr-24" disabled={!isInternal} value={c24} onChange={setC24} className="w-full h-8 px-2 border border-[#cbd5e1] rounded text-right font-mono-num bg-white disabled:bg-[#f8fafc]" />
                  </div>
                  <div>
                    <label htmlFor="cr-25" className="block text-[#475569] mb-1">Angsuran PPh 25</label>
                    <AmountInput id="cr-25" disabled={!isInternal} value={c25} onChange={setC25} className="w-full h-8 px-2 border border-[#cbd5e1] rounded text-right font-mono-num bg-white disabled:bg-[#f8fafc]" />
                  </div>
                </div>
              </div>

              <div className="flex flex-wrap items-center justify-between gap-3 pt-2">
                <div className="text-[#334155]">
                  {t.taxWorksheets.nextPph25}:{" "}
                  <strong className="font-mono-num text-[#1e3a8a]">{formatIdr(data.estimatedNextYearMonthlyPph25)}</strong>
                </div>
                {isInternal && (
                  <button type="button" disabled={saving} onClick={handleSave} className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-[#1e3a8a] text-white font-semibold">
                    <Save className="w-3.5 h-3.5" aria-hidden="true" />
                    <span>{t.taxWorksheets.saveWorksheet}</span>
                  </button>
                )}
              </div>
            </section>
          </div>
        )}

        {tab === "loss" && activeCompanyId && (
          <LossCarryforwardPanel
            companyId={activeCompanyId}
            language={language}
            isInternal={Boolean(isInternal)}
            items={losses}
            onChanged={() => void reloadAll()}
          />
        )}
      </div>
    </WorkspaceShell>
  );
}
