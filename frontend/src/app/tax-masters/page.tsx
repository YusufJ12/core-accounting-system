"use client";

import React, { useCallback, useEffect, useState, useSyncExternalStore } from "react";
import { Plus } from "lucide-react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { TaxRuleFormDialog } from "@/components/masters/TaxRuleFormDialog";
import { DepreciationGroupDialog } from "@/components/masters/DepreciationGroupDialog";
import { AccountTypeDialog } from "@/components/masters/AccountTypeDialog";
import { SptMappingDialog } from "@/components/masters/SptMappingDialog";
import {
  AccountTypesTable,
  DepreciationGroupsTable,
  SptMappingsTable,
  TaxRegulationsTable,
} from "@/components/masters/TaxMastersTables";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { ConfirmDialog } from "@/components/ui/ConfirmDialog";
import { useToast } from "@/context/ToastContext";
import { apiFetch } from "@/lib/api";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type {
  AccountTypeDto,
  FiscalDepreciationGroupDto,
  SptAccountMappingDto,
  TaxRegulationDto,
} from "@/types/accounting";

type MasterTab = "regulations" | "depreciation" | "accountTypes" | "sptMappings";

function readMasterTabFromUrl(): MasterTab {
  if (typeof window === "undefined") return "regulations";
  const raw = new URLSearchParams(window.location.search).get("tab");
  return raw === "depreciation" || raw === "accountTypes" || raw === "sptMappings" ? raw : "regulations";
}

function subscribeMasterTab(cb: () => void) {
  window.addEventListener("popstate", cb);
  window.addEventListener("coreacc:master-tab", cb);
  return () => {
    window.removeEventListener("popstate", cb);
    window.removeEventListener("coreacc:master-tab", cb);
  };
}

export default function TaxMastersPage() {
  const { user, language } = useWorkspace();
  const { showToast } = useToast();
  const t = getDictionary(language);

  const isInternal = user?.originType === "InternalFirm";
  const isSupervisor = isInternal && (user?.systemRole === "FirmOwner" || user?.systemRole === "FirmSupervisor");

  const activeTab = useSyncExternalStore<MasterTab>(subscribeMasterTab, readMasterTabFromUrl, () => "regulations");
  const selectTab = useCallback((next: MasterTab) => {
    if (typeof window !== "undefined") {
      window.history.replaceState(null, "", next === "regulations" ? "/tax-masters" : `/tax-masters?tab=${next}`);
      window.dispatchEvent(new Event("coreacc:master-tab"));
    }
  }, []);
  const [asOfDate, setAsOfDate] = useState("");
  const [regulations, setRegulations] = useState<TaxRegulationDto[]>([]);
  const [depGroups, setDepGroups] = useState<FiscalDepreciationGroupDto[]>([]);
  const [accountTypes, setAccountTypes] = useState<AccountTypeDto[]>([]);
  const [sptMappings, setSptMappings] = useState<SptAccountMappingDto[]>([]);
  const [error, setError] = useState("");

  const [ruleModal, setRuleModal] = useState<{ item: TaxRegulationDto | null } | null>(null);
  const [depModal, setDepModal] = useState<{ item: FiscalDepreciationGroupDto | null } | null>(null);
  const [typeModal, setTypeModal] = useState<{ item: AccountTypeDto | null } | null>(null);
  const [sptModal, setSptModal] = useState<{ item: SptAccountMappingDto | null } | null>(null);
  const [pendingDelete, setPendingDelete] = useState<{ path: string; label: string; kind: "reg" | "other" } | null>(null);
  const [deleting, setDeleting] = useState(false);

  const reloadRegulations = useCallback(async (targetDate: string) => {
    if (!isInternal) return;
    const qs = targetDate ? `?asOfDate=${encodeURIComponent(targetDate)}` : "";
    setRegulations(await apiFetch<TaxRegulationDto[]>(`/masters/tax-regulations${qs}`));
    setError("");
  }, [isInternal]);

  const reloadOtherMasters = useCallback(async () => {
    if (!isInternal) return;
    const [deps, types, spts] = await Promise.all([
      apiFetch<FiscalDepreciationGroupDto[]>("/masters/depreciation-groups"),
      apiFetch<AccountTypeDto[]>("/masters/account-types?includeInactive=true"),
      apiFetch<SptAccountMappingDto[]>("/masters/spt-mappings"),
    ]);
    setDepGroups(deps);
    setAccountTypes(types);
    setSptMappings(spts);
    setError("");
  }, [isInternal]);

  useEffect(() => {
    if (!isInternal) return;
    let active = true;
    const qs = asOfDate ? `?asOfDate=${encodeURIComponent(asOfDate)}` : "";
    apiFetch<TaxRegulationDto[]>(`/masters/tax-regulations${qs}`)
      .then((list) => active && setRegulations(list))
      .catch((err) => active && setError(err instanceof Error ? err.message : "Error"));
    return () => { active = false; };
  }, [isInternal, asOfDate]);

  useEffect(() => {
    if (!isInternal) return;
    let active = true;
    Promise.all([
      apiFetch<FiscalDepreciationGroupDto[]>("/masters/depreciation-groups"),
      apiFetch<AccountTypeDto[]>("/masters/account-types?includeInactive=true"),
      apiFetch<SptAccountMappingDto[]>("/masters/spt-mappings"),
    ])
      .then(([deps, types, spts]) => {
        if (!active) return;
        setDepGroups(deps);
        setAccountTypes(types);
        setSptMappings(spts);
      })
      .catch((err) => active && setError(err instanceof Error ? err.message : "Error"));
    return () => { active = false; };
  }, [isInternal]);

  const tabOrder: MasterTab[] = ["regulations", "depreciation", "accountTypes", "sptMappings"];
  const handleTabKeyDown = (e: React.KeyboardEvent, idx: number) => {
    let next: MasterTab | null = null;
    if (e.key === "ArrowRight") next = tabOrder[(idx + 1) % tabOrder.length];
    else if (e.key === "ArrowLeft") next = tabOrder[(idx - 1 + tabOrder.length) % tabOrder.length];
    else if (e.key === "Home") next = tabOrder[0];
    else if (e.key === "End") next = tabOrder[tabOrder.length - 1];
    if (next) {
      e.preventDefault();
      selectTab(next);
      document.getElementById(`tab-${next}`)?.focus();
    }
  };

  const addButtonLabel =
    activeTab === "regulations"
      ? t.masters.addRule
      : activeTab === "depreciation"
        ? t.masterUx.addDepGroup
        : activeTab === "accountTypes"
          ? t.masterUx.addAccType
          : t.masterUx.addSptMap;

  const handleOpenAdd = () => {
    if (activeTab === "regulations") setRuleModal({ item: null });
    else if (activeTab === "depreciation") setDepModal({ item: null });
    else if (activeTab === "accountTypes") setTypeModal({ item: null });
    else setSptModal({ item: null });
  };

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-lg font-semibold text-[#0f172a]">{t.masters.title}</h1>
            <p className="text-xs text-[#475569] mt-0.5">{t.masters.desc}</p>
          </div>
          {isSupervisor && (
            <button
              type="button"
              data-tour="tm-add-btn"
              onClick={handleOpenAdd}
              className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white text-xs font-semibold"
            >
              <Plus className="w-4 h-4" aria-hidden="true" />
              <span>{addButtonLabel}</span>
            </button>
          )}
        </div>

        {!isInternal ? (
          <AlertBanner tone="error">{t.common.forbidden}</AlertBanner>
        ) : (
          <>
            {error && <AlertBanner tone="error">{error}</AlertBanner>}

            <div data-tour="tm-tabs" role="tablist" aria-label={t.masters.title} className="flex overflow-x-auto border-b border-[#e2e8f0] bg-white rounded-t-md px-2">
              {tabOrder.map((tab, idx) => {
                const selected = activeTab === tab;
                return (
                  <button
                    key={tab}
                    id={`tab-${tab}`}
                    type="button"
                    role="tab"
                    aria-selected={selected}
                    tabIndex={selected ? 0 : -1}
                    onClick={() => selectTab(tab)}
                    onKeyDown={(e) => handleTabKeyDown(e, idx)}
                    className={`relative shrink-0 px-4 py-2.5 text-xs font-medium whitespace-nowrap ${
                      selected
                        ? "text-[#1e3a8a] after:content-[''] after:absolute after:inset-x-0 after:bottom-0 after:border-b-[3px] after:border-[#1e3a8a]"
                        : "text-[#475569] hover:text-[#0f172a]"
                    }`}
                  >
                    {t.masters.tabs[tab]}
                  </button>
                );
              })}
            </div>

            <div data-tour="tm-table-region">
              <div role="tabpanel" aria-labelledby="tab-regulations" hidden={activeTab !== "regulations"} className="space-y-3">
                <div data-tour="tm-sim-date" className="bg-white border border-[#e2e8f0] rounded-md p-3 flex flex-wrap items-center gap-3 text-xs">
                  <label htmlFor="sim-date" className="font-medium text-[#334155]">{t.masters.checkDateLabel}:</label>
                  <input id="sim-date" type="date" value={asOfDate} onChange={(e) => setAsOfDate(e.target.value)} className="h-8 px-2 border border-[#cbd5e1] rounded-md font-mono-num" />
                  {asOfDate && (
                    <button type="button" onClick={() => setAsOfDate("")} className="h-8 px-2.5 rounded-md border border-[#cbd5e1] text-[#334155] hover:bg-[#f1f5f9]">
                      {t.masters.showAllDates}
                    </button>
                  )}
                </div>
                <TaxRegulationsTable rows={regulations} language={language} isSupervisor={isSupervisor} onEdit={(r) => setRuleModal({ item: r })} onDelete={(r) => setPendingDelete({ path: `/masters/tax-regulations/${r.id}`, label: `${r.ruleCode} (${r.effectiveFrom})`, kind: "reg" })} />
              </div>

              <div role="tabpanel" aria-labelledby="tab-depreciation" hidden={activeTab !== "depreciation"}>
                <DepreciationGroupsTable rows={depGroups} language={language} isSupervisor={isSupervisor} onEdit={(g) => setDepModal({ item: g })} onDelete={(g) => setPendingDelete({ path: `/masters/depreciation-groups/${g.id}`, label: `${g.code} - ${language === "zh" ? g.nameZh : g.nameId}`, kind: "other" })} />
              </div>

              <div role="tabpanel" aria-labelledby="tab-accountTypes" hidden={activeTab !== "accountTypes"}>
                <AccountTypesTable rows={accountTypes} language={language} isSupervisor={isSupervisor} onEdit={(a) => setTypeModal({ item: a })} onDelete={(a) => setPendingDelete({ path: `/masters/account-types/${a.id}`, label: `${a.code} - ${language === "zh" ? a.nameZh : a.nameId}`, kind: "other" })} />
              </div>

              <div role="tabpanel" aria-labelledby="tab-sptMappings" hidden={activeTab !== "sptMappings"}>
                <SptMappingsTable rows={sptMappings} language={language} isSupervisor={isSupervisor} onEdit={(s) => setSptModal({ item: s })} onDelete={(s) => setPendingDelete({ path: `/masters/spt-mappings/${s.id}`, label: `${s.code} - ${language === "zh" ? s.nameZh : s.nameId}`, kind: "other" })} />
              </div>
            </div>
          </>
        )}

        {ruleModal && <TaxRuleFormDialog open key={`rule-${ruleModal.item?.id ?? "new"}`} initial={ruleModal.item} language={language} onClose={() => setRuleModal(null)} onSaved={async () => { await reloadRegulations(asOfDate); showToast(t.masterUx.savedToast, "success"); }} />}
        {depModal && <DepreciationGroupDialog open key={`dep-${depModal.item?.id ?? "new"}`} initial={depModal.item} language={language} onClose={() => setDepModal(null)} onSaved={async () => { await reloadOtherMasters(); showToast(t.masterUx.savedToast, "success"); }} />}
        {typeModal && <AccountTypeDialog open key={`type-${typeModal.item?.id ?? "new"}`} initial={typeModal.item} language={language} onClose={() => setTypeModal(null)} onSaved={async () => { await reloadOtherMasters(); showToast(t.masterUx.savedToast, "success"); }} />}
        {sptModal && <SptMappingDialog open key={`spt-${sptModal.item?.id ?? "new"}`} initial={sptModal.item} language={language} onClose={() => setSptModal(null)} onSaved={async () => { await reloadOtherMasters(); showToast(t.masterUx.savedToast, "success"); }} />}

        <ConfirmDialog
          open={pendingDelete !== null}
          title={t.crud.confirmDeleteMasterTitle}
          message={pendingDelete ? `${pendingDelete.label}. ${t.crud.confirmDeleteMasterMsg}` : t.crud.confirmDeleteMasterMsg}
          confirmLabel={t.ux.confirmProceed}
          cancelLabel={t.companies.cancel}
          busy={deleting}
          onCancel={() => setPendingDelete(null)}
          onConfirm={async () => {
            if (!pendingDelete) return;
            setDeleting(true);
            try {
              await apiFetch(pendingDelete.path, { method: "DELETE" });
              const kind = pendingDelete.kind;
              setPendingDelete(null);
              showToast(t.crud.toastMasterDeleted, "success");
              if (kind === "reg") await reloadRegulations(asOfDate);
              else await reloadOtherMasters();
            } catch (err) {
              setPendingDelete(null);
              setError(err instanceof Error ? err.message : "Error");
            } finally { setDeleting(false); }
          }}
        />
      </div>
    </WorkspaceShell>
  );
}
