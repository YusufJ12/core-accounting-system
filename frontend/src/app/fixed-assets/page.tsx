"use client";

import React, { useEffect, useMemo, useState } from "react";
import Link from "next/link";
import { Landmark, Play, Plus, RotateCcw } from "lucide-react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { FixedAssetCardList } from "@/components/assets/FixedAssetCardList";
import { FixedAssetFormDialog } from "@/components/assets/FixedAssetFormDialog";
import { AssetDisposeDialog } from "@/components/assets/AssetDisposeDialog";
import { JournalDetailDialog } from "@/components/journals/JournalDetailDialog";
import { ReportExportToolbar } from "@/components/reports/ReportExportToolbar";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { ConfirmDialog } from "@/components/ui/ConfirmDialog";
import { ForbiddenView } from "@/components/ui/ForbiddenView";
import { useToast } from "@/context/ToastContext";
import { useJournalQuickView } from "@/hooks/useJournalQuickView";
import { apiFetch } from "@/lib/api";
import { formatIdr } from "@/lib/format";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { AccountDto, CompanyProjectDto, FiscalDepreciationGroupDto, FixedAssetDto, RunDepreciationResultDto } from "@/types/accounting";

export default function FixedAssetsPage() {
  const { user, activeCompany, activeCompanyId, fiscalYear, language, refreshCompanies } = useWorkspace();
  const { showToast } = useToast();
  const t = getDictionary(language);
  const isInternal = user?.originType === "InternalFirm";
  const isBlocked = activeCompany?.effectiveRole === "ClientInput";

  const [loaded, setLoaded] = useState<{ co: string; assets: FixedAssetDto[] }>({ co: "", assets: [] });
  const [meta, setMeta] = useState<{ co: string; groups: FiscalDepreciationGroupDto[]; accounts: AccountDto[]; projects: CompanyProjectDto[] }>({ co: "", groups: [], accounts: [], projects: [] });
  const [runMonth, setRunMonth] = useState(1);
  const [assetSearch, setAssetSearch] = useState("");
  const [statusFilter, setStatusFilter] = useState<"ALL" | "Active" | "Disposed">("ALL");
  const [formOpen, setFormOpen] = useState(false);
  const [editing, setEditing] = useState<FixedAssetDto | null>(null);
  const [disposing, setDisposing] = useState<FixedAssetDto | null>(null);
  const [assetAction, setAssetAction] = useState<{ kind: "delete" | "undoDispose"; asset: FixedAssetDto } | null>(null);
  const [confirmReverse, setConfirmReverse] = useState(false);
  const [statusState, setStatusState] = useState<{ co: string; msg: string } | null>(null);
  const [errorState, setErrorState] = useState<{ co: string; msg: string } | null>(null);
  const [busy, setBusy] = useState(false);

  const coKey = activeCompanyId ?? "";
  const assets = useMemo(() => (loaded.co === coKey ? loaded.assets : []), [loaded, coKey]);
  const groups = meta.co === coKey ? meta.groups : [];
  const accounts = meta.co === coKey ? meta.accounts : [];
  const projects = meta.co === coKey ? meta.projects : [];
  const statusMsg = statusState?.co === coKey ? statusState.msg : "";
  const error = errorState?.co === coKey ? errorState.msg : "";

  const { inspecting, openJournal, closeJournal } = useJournalQuickView(activeCompanyId, (msg) =>
    setErrorState({ co: coKey, msg })
  );

  const reloadAssets = async (syncCompanies = true) => {
    if (!activeCompanyId) return;
    const list = await apiFetch<FixedAssetDto[]>("/fixed-assets", { companyId: activeCompanyId });
    setLoaded({ co: activeCompanyId, assets: list });
    if (syncCompanies) await refreshCompanies();
  };

  useEffect(() => {
    if (!activeCompanyId || isBlocked) return;
    let active = true;
    apiFetch<FixedAssetDto[]>("/fixed-assets", { companyId: activeCompanyId })
      .then((list) => active && (setLoaded({ co: activeCompanyId, assets: list }), setErrorState(null)))
      .catch((err) => active && setErrorState({ co: activeCompanyId, msg: err instanceof Error ? err.message : "Error" }));

    if (isInternal) {
      Promise.all([
        apiFetch<FiscalDepreciationGroupDto[]>("/masters/depreciation-groups"),
        apiFetch<AccountDto[]>("/accounts", { companyId: activeCompanyId }),
        apiFetch<CompanyProjectDto[]>("/projects", { companyId: activeCompanyId }),
      ])
        .then(([grps, accs, projs]) => active && setMeta({ co: activeCompanyId, groups: grps, accounts: accs, projects: projs }))
        .catch((err) => active && setErrorState({ co: activeCompanyId, msg: err instanceof Error ? err.message : "Error" }));
    }
    return () => { active = false; };
  }, [activeCompanyId, isInternal, isBlocked]);

  const totals = useMemo(() => {
    const activeAssets = assets.filter((a) => a.status === "Active");
    return {
      cost: activeAssets.reduce((s, a) => s + a.acquisitionCost, 0),
      accum: activeAssets.reduce((s, a) => s + a.accumulatedDepreciation, 0),
      nbv: activeAssets.reduce((s, a) => s + a.currentBookValue, 0),
    };
  }, [assets]);
  const visibleAssets = useMemo(() => {
    const q = assetSearch.trim().toLowerCase();
    return assets.filter((a) => {
      if (statusFilter !== "ALL" && a.status !== statusFilter) return false;
      return !q || a.assetCode.toLowerCase().includes(q) || a.nameId.toLowerCase().includes(q) || a.nameZh.toLowerCase().includes(q);
    });
  }, [assets, assetSearch, statusFilter]);

  const hasPeriodDep = useMemo(
    () => assets.some((a) => a.status === "Active" && a.entries.some((e) => e.year === fiscalYear && e.month === runMonth)),
    [assets, fiscalYear, runMonth]
  );

  const executeReverseDepreciation = async () => {
    if (!activeCompanyId) return;
    setBusy(true); setErrorState(null); setStatusState(null);
    try {
      await apiFetch(`/fixed-assets/depreciation?year=${fiscalYear}&month=${runMonth}`, { method: "DELETE", companyId: activeCompanyId });
      setConfirmReverse(false);
      setStatusState({ co: activeCompanyId, msg: t.masterUx.reverseDepDone });
      showToast(t.masterUx.reverseDepDone, "success");
      await reloadAssets();
    } catch (err) {
      setConfirmReverse(false);
      setErrorState({ co: activeCompanyId, msg: err instanceof Error ? err.message : "Error" });
    } finally { setBusy(false); }
  };

  const executeAssetAction = async () => {
    if (!activeCompanyId || !assetAction) return;
    setBusy(true); setErrorState(null);
    try {
      const isUndo = assetAction.kind === "undoDispose";
      await apiFetch(
        isUndo ? `/fixed-assets/${assetAction.asset.id}/undo-dispose` : `/fixed-assets/${assetAction.asset.id}`,
        { method: isUndo ? "POST" : "DELETE", companyId: activeCompanyId }
      );
      setAssetAction(null);
      showToast(isUndo ? t.fixedAssets.undoDisposeToast : t.auditUx.assetDeletedToast, "success");
      await reloadAssets();
    } catch (err) {
      setAssetAction(null);
      setErrorState({ co: activeCompanyId, msg: err instanceof Error ? err.message : "Error" });
    } finally { setBusy(false); }
  };

  const handleRunDepreciation = async () => {
    if (!activeCompanyId) return;
    setBusy(true); setErrorState(null); setStatusState(null);
    try {
      const res = await apiFetch<RunDepreciationResultDto>("/fixed-assets/run-depreciation", {
        method: "POST",
        companyId: activeCompanyId,
        body: JSON.stringify({ year: fiscalYear, month: runMonth }),
      });
      const msg = res.processedAssetsCount > 0
        ? `${res.processedAssetsCount} ${t.polish.depRunResultUnit} (${res.journalNumber}) - Rp ${formatIdr(res.totalDepreciationAmount)}`
        : t.polish.depRunZeroMsg;
      setStatusState({ co: activeCompanyId, msg });
      showToast(msg, "success");
      await reloadAssets();
    } catch (err) {
      setErrorState({ co: activeCompanyId, msg: err instanceof Error ? err.message : "Error" });
    } finally { setBusy(false); }
  };

  if (isBlocked) return <ForbiddenView language={language} />;

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-lg font-semibold text-[#0f172a]">{t.fixedAssets.title}</h1>
            <p className="text-xs text-[#475569] mt-0.5">{t.fixedAssets.desc}</p>
          </div>
          <div data-tour="fa-actions" className="flex flex-wrap items-center gap-2">
            {activeCompanyId && <ReportExportToolbar companyId={activeCompanyId} companyCode={activeCompany?.code} reportType="fixed-assets" year={fiscalYear} language={language} />}
            {isInternal && activeCompanyId && (
              <>
                <Link href="/tax-masters?tab=depreciation" className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-[#0f172a] text-xs font-medium">
                  <Landmark className="w-3.5 h-3.5 text-[#1e3a8a]" aria-hidden="true" />
                  <span>{t.masterUx.shortcutDepGroups}</span>
                </Link>
                <button type="button" onClick={() => { setEditing(null); setFormOpen(true); }} className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-[#1e3a8a] text-white text-xs font-semibold">
                  <Plus className="w-4 h-4" aria-hidden="true" />
                  <span>{t.fixedAssets.addAsset}</span>
                </button>
              </>
            )}
          </div>
        </div>

        <div data-tour="fa-summary" className="grid grid-cols-1 sm:grid-cols-3 gap-3 text-xs">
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
          <div data-tour="fa-run-dep" className="bg-white border border-[#e2e8f0] rounded-md p-3 flex flex-wrap items-center justify-between gap-3 text-xs">
            <div className="flex items-center gap-2">
              <span className="font-semibold text-[#0f172a]">{t.fixedAssets.runDepTitle}:</span>
              <select aria-label={t.periods.month} value={runMonth} onChange={(e) => setRunMonth(Number(e.target.value))} className="h-8 px-2 border border-[#cbd5e1] rounded-md bg-white">
                {t.periods.months.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}
              </select>
              <span className="font-mono-num font-semibold text-[#1e3a8a]">{fiscalYear}</span>
            </div>
            <div className="flex flex-wrap items-center gap-2">
              {hasPeriodDep && (
                <button type="button" disabled={busy} onClick={() => setConfirmReverse(true)} className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md border border-red-300 bg-white hover:bg-red-50 text-[#b91c1c] font-medium disabled:opacity-50">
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

        <search className="bg-white border border-[#e2e8f0] rounded-md p-3 flex flex-wrap items-center gap-3 text-xs">
          <div className="flex-1 min-w-[200px]">
            <label htmlFor="fa-search" className="sr-only">{t.crud.searchAssetsPlaceholder}</label>
            <input id="fa-search" type="search" value={assetSearch} onChange={(e) => setAssetSearch(e.target.value)} placeholder={t.crud.searchAssetsPlaceholder} className="w-full h-9 px-3 border border-[#cbd5e1] rounded-md" />
          </div>
          <select aria-label={t.coa.status} value={statusFilter} onChange={(e) => setStatusFilter(e.target.value as "ALL" | "Active" | "Disposed")} className="h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
            <option value="ALL">{t.crud.allStatuses}</option>
            <option value="Active">{t.coa.active}</option>
            <option value="Disposed">{t.crud.disposedStatus}</option>
          </select>
        </search>

        <div data-tour="fa-list">
          <FixedAssetCardList
            assets={visibleAssets}
            language={language}
            isInternal={isInternal}
            onEdit={(a) => { setEditing(a); setFormOpen(true); }}
            onDelete={(a) => setAssetAction({ kind: "delete", asset: a })}
            onDispose={(a) => setDisposing(a)}
            onUndoDispose={(a) => setAssetAction({ kind: "undoDispose", asset: a })}
            onInspectJournal={(id) => void openJournal(id)}
          />
        </div>

        {activeCompanyId && isInternal && groups.length > 0 && (
          <FixedAssetFormDialog key={`${formOpen}-${activeCompanyId}-${editing?.id ?? "new"}`} open={formOpen} editing={editing} companyId={activeCompanyId} fiscalYear={fiscalYear} language={language} groups={groups} accounts={accounts} projects={projects} onClose={() => { setFormOpen(false); setEditing(null); }} onSaved={() => void reloadAssets()} />
        )}

        {activeCompanyId && isInternal && (
          <AssetDisposeDialog key={`dispose-${disposing?.id ?? "none"}`} asset={disposing} companyId={activeCompanyId} fiscalYear={fiscalYear} language={language} accounts={accounts} onClose={() => setDisposing(null)} onDisposed={() => void reloadAssets()} />
        )}

        <ConfirmDialog open={confirmReverse} title={t.auditUx.confirmReverseDepTitle} message={t.auditUx.confirmReverseDepMsg} confirmLabel={t.ux.confirmProceed} cancelLabel={t.companies.cancel} busy={busy} onCancel={() => setConfirmReverse(false)} onConfirm={() => void executeReverseDepreciation()} />

        <ConfirmDialog
          open={assetAction !== null}
          title={assetAction?.kind === "undoDispose" ? t.fixedAssets.confirmUndoDisposeTitle : t.auditUx.confirmDeleteAssetTitle}
          message={assetAction ? `${assetAction.asset.assetCode} - ${assetAction.asset.nameId}. ${assetAction.kind === "undoDispose" ? t.fixedAssets.confirmUndoDisposeMsg : t.auditUx.confirmDeleteAssetMsg}` : t.auditUx.confirmDeleteAssetMsg}
          confirmLabel={t.ux.confirmProceed}
          cancelLabel={t.companies.cancel}
          busy={busy}
          onCancel={() => setAssetAction(null)}
          onConfirm={() => void executeAssetAction()}
        />

        {activeCompanyId && (
          <JournalDetailDialog key={`jv-${inspecting?.id ?? "none"}`} journal={inspecting} companyId={activeCompanyId} language={language} isInternal={Boolean(isInternal)} onClose={closeJournal} onUpdated={() => void reloadAssets(false)} />
        )}
      </div>
    </WorkspaceShell>
  );
}
