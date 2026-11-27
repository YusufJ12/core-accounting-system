"use client";

import React, { useEffect, useMemo, useState } from "react";
import Link from "next/link";
import { Landmark, Play, Plus, RotateCcw } from "lucide-react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { FixedAssetFormDialog } from "@/components/assets/FixedAssetFormDialog";
import { AssetDisposeDialog } from "@/components/assets/AssetDisposeDialog";
import { ReportExportToolbar } from "@/components/reports/ReportExportToolbar";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { useToast } from "@/context/ToastContext";
import { apiFetch } from "@/lib/api";
import { formatIdr } from "@/lib/format";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type {
  AccountDto,
  CompanyProjectDto,
  FiscalDepreciationGroupDto,
  FixedAssetDto,
  RunDepreciationResultDto,
} from "@/types/accounting";

export default function FixedAssetsPage() {
  const { user, activeCompany, activeCompanyId, fiscalYear, language } = useWorkspace();
  const { showToast } = useToast();
  const t = getDictionary(language);
  const isInternal = user?.originType === "InternalFirm";

  const [assets, setAssets] = useState<FixedAssetDto[]>([]);
  const [groups, setGroups] = useState<FiscalDepreciationGroupDto[]>([]);
  const [accounts, setAccounts] = useState<AccountDto[]>([]);
  const [projects, setProjects] = useState<CompanyProjectDto[]>([]);
  const [runMonth, setRunMonth] = useState(1);
  const [formOpen, setFormOpen] = useState(false);
  const [disposing, setDisposing] = useState<FixedAssetDto | null>(null);
  const [statusMsg, setStatusMsg] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  const reloadAssets = async () => {
    if (!activeCompanyId) return;
    const list = await apiFetch<FixedAssetDto[]>("/fixed-assets", { companyId: activeCompanyId });
    setAssets(list);
  };

  useEffect(() => {
    if (!activeCompanyId) return;
    let active = true;
    apiFetch<FixedAssetDto[]>("/fixed-assets", { companyId: activeCompanyId })
      .then((list) => active && (setAssets(list), setError("")))
      .catch((err) => active && setError(err instanceof Error ? err.message : "Error"));

    if (isInternal) {
      Promise.all([
        apiFetch<FiscalDepreciationGroupDto[]>("/masters/depreciation-groups"),
        apiFetch<AccountDto[]>("/accounts", { companyId: activeCompanyId }),
        apiFetch<CompanyProjectDto[]>("/projects", { companyId: activeCompanyId }),
      ])
        .then(([grps, accs, projs]) => {
          if (!active) return;
          setGroups(grps);
          setAccounts(accs);
          setProjects(projs);
        })
        .catch(() => {});
    }
    return () => {
      active = false;
    };
  }, [activeCompanyId, isInternal]);

  const totals = useMemo(() => {
    const activeAssets = assets.filter((a) => a.status === "Active");
    return {
      cost: activeAssets.reduce((s, a) => s + a.acquisitionCost, 0),
      accum: activeAssets.reduce((s, a) => s + a.accumulatedDepreciation, 0),
      nbv: activeAssets.reduce((s, a) => s + a.currentBookValue, 0),
    };
  }, [assets]);
  const hasPeriodDep = useMemo(() => assets.some((a) => a.status === "Active" && a.entries.some((e) => e.year === fiscalYear && e.month === runMonth)), [assets, fiscalYear, runMonth]);

  const handleReverseDepreciation = async () => {
    if (!activeCompanyId) return;
    setBusy(true); setError(""); setStatusMsg("");
    try {
      await apiFetch(`/fixed-assets/depreciation?year=${fiscalYear}&month=${runMonth}`, { method: "DELETE", companyId: activeCompanyId });
      setStatusMsg(t.masterUx.reverseDepDone); showToast(t.masterUx.reverseDepDone, "success");
      await reloadAssets();
    } catch (err) { setError(err instanceof Error ? err.message : "Error"); } finally { setBusy(false); }
  };

  const handleRunDepreciation = async () => {
    if (!activeCompanyId) return;
    setBusy(true);
    setError("");
    setStatusMsg("");
    try {
      const res = await apiFetch<RunDepreciationResultDto>("/fixed-assets/run-depreciation", {
        method: "POST",
        companyId: activeCompanyId,
        body: JSON.stringify({ year: fiscalYear, month: runMonth }),
      });
      setStatusMsg(
        res.processedAssetsCount > 0
          ? `${res.processedAssetsCount} aset (${res.journalNumber}) - Rp ${formatIdr(res.totalDepreciationAmount)}`
          : "0 aset baru (periode ini sudah disusutkan atau belum mulai)."
      );
      await reloadAssets();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setBusy(false);
    }
  };

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-lg font-semibold text-[#0f172a]">{t.fixedAssets.title}</h1>
            <p className="text-xs text-[#475569] mt-0.5">{t.fixedAssets.desc}</p>
          </div>
          <div className="flex flex-wrap items-center gap-2">
            {activeCompanyId && (
              <ReportExportToolbar
                companyId={activeCompanyId}
                companyCode={activeCompany?.code}
                reportType="fixed-assets"
                year={fiscalYear}
                language={language}
              />
            )}
            {isInternal && activeCompanyId && (
              <>
                <Link href="/tax-masters?tab=depreciation" className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-[#0f172a] text-xs font-medium">
                  <Landmark className="w-3.5 h-3.5 text-[#1e3a8a]" aria-hidden="true" />
                  <span>{t.masterUx.shortcutDepGroups}</span>
                </Link>
                <button
                  type="button"
                  onClick={() => setFormOpen(true)}
                  className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-[#1e3a8a] text-white text-xs font-semibold"
                >
                  <Plus className="w-4 h-4" aria-hidden="true" />
                  <span>{t.fixedAssets.addAsset}</span>
                </button>
              </>
            )}
          </div>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-3 gap-3 text-xs">
          <div className="bg-white border border-[#e2e8f0] rounded-md p-3">
            <div className="text-[#475569]">{t.fixedAssets.totalCost}</div>
            <div className="text-base font-mono-num font-semibold text-[#0f172a] mt-0.5">{formatIdr(totals.cost)}</div>
          </div>
          <div className="bg-white border border-[#e2e8f0] rounded-md p-3">
            <div className="text-[#475569]">{t.fixedAssets.totalAccum}</div>
            <div className="text-base font-mono-num font-semibold text-[#b91c1c] mt-0.5">{formatIdr(totals.accum)}</div>
          </div>
          <div className="bg-white border border-[#e2e8f0] rounded-md p-3">
            <div className="text-[#475569]">{t.fixedAssets.totalNbv}</div>
            <div className="text-base font-mono-num font-semibold text-[#0f766e] mt-0.5">{formatIdr(totals.nbv)}</div>
          </div>
        </div>

        {isInternal && (
          <div className="bg-white border border-[#e2e8f0] rounded-md p-3 flex flex-wrap items-center justify-between gap-3 text-xs">
            <div className="flex items-center gap-2">
              <span className="font-semibold text-[#0f172a]">{t.fixedAssets.runDepTitle}:</span>
              <select aria-label={t.periods.month} value={runMonth} onChange={(e) => setRunMonth(Number(e.target.value))} className="h-8 px-2 border border-[#cbd5e1] rounded-md bg-white">
                {t.periods.months.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}
              </select>
              <span className="font-mono-num font-semibold text-[#1e3a8a]">{fiscalYear}</span>
            </div>
            <div className="flex flex-wrap items-center gap-2">
              {hasPeriodDep && (
                <button type="button" disabled={busy} onClick={handleReverseDepreciation} className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md border border-red-300 bg-white hover:bg-red-50 text-[#b91c1c] font-medium disabled:opacity-50">
                  <RotateCcw className="w-3.5 h-3.5" aria-hidden="true" />
                  <span>{t.masterUx.reverseDepBtn}</span>
                </button>
              )}
              <button type="button" disabled={busy} onClick={handleRunDepreciation} className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md bg-[#0f766e] text-white font-semibold disabled:opacity-50">
                <Play className="w-3.5 h-3.5" aria-hidden="true" />
                <span>{t.fixedAssets.runDepBtn}</span>
              </button>
            </div>
          </div>
        )}

        {error && <AlertBanner tone="error">{error}</AlertBanner>}
        {statusMsg && <AlertBanner tone="success">{statusMsg}</AlertBanner>}

        <div className="space-y-2.5">
          {assets.map((a) => (
            <details key={a.id} className="fin-details text-xs">
              <summary className="bg-white font-medium">
                <span className="flex flex-wrap items-center gap-2">
                  <span className="font-mono-num font-semibold text-[#1e3a8a]">{a.assetCode}</span>
                  <span className="font-semibold text-[#0f172a]">{language === "zh" ? a.nameZh : a.nameId}</span>
                  <span className="px-1.5 py-0.5 rounded bg-slate-100 text-[11px]">{a.depreciationGroupCode} ({a.usefulLifeYears}y)</span>
                  <span className="px-1.5 py-0.5 rounded bg-blue-50 text-[#1e3a8a] text-[11px]">{t.fixedAssets.allocations[a.allocation]}</span>
                </span>
                <span className="flex flex-wrap items-center gap-4 font-mono-num text-[11px]">
                  <span>{t.fixedAssets.acqCost}: {formatIdr(a.acquisitionCost)}</span>
                  <span>{t.fixedAssets.totalNbv}: <strong className="text-[#0f766e]">{formatIdr(a.currentBookValue)}</strong></span>
                  {a.status === "Disposed" && <span className="text-[#b91c1c] font-semibold">DISPOSED ({a.disposedDate})</span>}
                </span>
              </summary>

              <div className="p-3 border-t border-[#e2e8f0] space-y-2 bg-[#f8fafc]">
                <div className="flex flex-wrap justify-between gap-2 text-[11px] text-[#475569]">
                  <span>
                    {t.fixedAssets.acqDate}: {a.acquisitionDate} | {t.fixedAssets.methods[a.depreciationMethod]} | Akun: {a.assetAccountCode} / {a.accumDepAccountCode} / {a.depExpenseAccountCode}
                  </span>
                  {isInternal && a.status === "Active" && (
                    <button type="button" onClick={() => setDisposing(a)} className="px-2 py-1 rounded border border-red-300 bg-white text-[#b91c1c] font-semibold">
                      {t.fixedAssets.disposeBtn}
                    </button>
                  )}
                </div>

                {a.entries.length === 0 ? (
                  <div className="text-[#475569]">{t.fixedAssets.emptyHistory}</div>
                ) : (
                  <div className="table-wrapper">
                    <table className="fin-table">
                      <thead>
                        <tr>
                          <th scope="col">{t.journals.date}</th>
                          <th scope="col">{t.journals.journalNo}</th>
                          <th scope="col" className="text-right">Penyusutan</th>
                          <th scope="col" className="text-right">Akumulasi</th>
                          <th scope="col" className="text-right">{t.fixedAssets.totalNbv}</th>
                        </tr>
                      </thead>
                      <tbody>
                        {a.entries.map((e) => (
                          <tr key={e.id}>
                            <td className="font-mono-num">{e.periodDate}</td>
                            <td className="font-mono-num text-[#1e3a8a]">{e.journalNumber ?? "-"}</td>
                            <td className="text-right font-mono-num">{formatIdr(e.depreciationAmount)}</td>
                            <td className="text-right font-mono-num">{formatIdr(e.accumulatedAfter)}</td>
                            <td className="text-right font-mono-num">{formatIdr(e.bookValueAfter)}</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                )}
              </div>
            </details>
          ))}
        </div>

        {activeCompanyId && isInternal && groups.length > 0 && (
          <FixedAssetFormDialog
            key={`${formOpen}-${activeCompanyId}`}
            open={formOpen}
            companyId={activeCompanyId}
            language={language}
            groups={groups}
            accounts={accounts}
            projects={projects}
            onClose={() => setFormOpen(false)}
            onSaved={reloadAssets}
          />
        )}

        {activeCompanyId && isInternal && (
          <AssetDisposeDialog
            key={disposing?.id ?? "none"}
            asset={disposing}
            companyId={activeCompanyId}
            language={language}
            accounts={accounts}
            onClose={() => setDisposing(null)}
            onDisposed={reloadAssets}
          />
        )}
      </div>
    </WorkspaceShell>
  );
}
