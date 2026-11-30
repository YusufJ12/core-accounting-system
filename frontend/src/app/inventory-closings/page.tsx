"use client";

import React, { useEffect, useMemo, useState } from "react";
import { Pencil, Save, Trash2 } from "lucide-react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { InventoryClosingEditDialog } from "@/components/inventory/InventoryClosingEditDialog";
import { JournalDetailDialog } from "@/components/journals/JournalDetailDialog";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { AccountCombobox } from "@/components/ui/AccountCombobox";
import { AmountInput } from "@/components/ui/AmountInput";
import { ConfirmDialog } from "@/components/ui/ConfirmDialog";
import { ForbiddenView } from "@/components/ui/ForbiddenView";
import { SearchableSelect } from "@/components/ui/SearchableSelect";
import { useToast } from "@/context/ToastContext";
import { useJournalQuickView } from "@/hooks/useJournalQuickView";
import { apiFetch } from "@/lib/api";
import { formatIdr, parseAmountInput } from "@/lib/format";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { AccountDto, InventoryClosingDto, InventoryClosingOverviewDto } from "@/types/accounting";

export default function InventoryClosingsPage() {
  const { user, activeCompanyId, fiscalYear, language, refreshCompanies } = useWorkspace();
  const { showToast } = useToast();
  const t = getDictionary(language);
  const isInternal = user?.originType === "InternalFirm";

  const [month, setMonth] = useState(1);
  const [loaded, setLoaded] = useState<{ key: string; overview: InventoryClosingOverviewDto; cogs: AccountDto[] } | null>(null);
  const [formScope, setFormScope] = useState<{ co: string; invId: string; cogsId: string; endingStock: string; notes: string }>({
    co: "", invId: "", cogsId: "", endingStock: "", notes: "",
  });
  const [editingItem, setEditingItem] = useState<InventoryClosingDto | null>(null);
  const [pendingDeleteId, setPendingDeleteId] = useState<string | null>(null);
  const [errorState, setErrorState] = useState<{ key: string; msg: string } | null>(null);
  const [busy, setBusy] = useState(false);
  const [reloadTick, setReloadTick] = useState(0);

  const queryKey = activeCompanyId ? `${activeCompanyId}:${fiscalYear}:${month}:${reloadTick}` : "";
  const overview = loaded?.key === queryKey ? loaded.overview : null;
  const cogsAccounts = loaded?.key === queryKey ? loaded.cogs : [];
  const error = errorState?.key === queryKey ? errorState.msg : "";

  const sameCo = formScope.co === (activeCompanyId ?? "");
  const inventoryAccountId = sameCo && formScope.invId && overview?.inventoryAccounts.some((x) => x.accountId === formScope.invId)
    ? formScope.invId
    : overview?.inventoryAccounts[0]?.accountId ?? "";
  const cogsAccountId = sameCo && formScope.cogsId && cogsAccounts.some((x) => x.id === formScope.cogsId)
    ? formScope.cogsId
    : cogsAccounts[0]?.id ?? "";
  const endingStock = sameCo ? formScope.endingStock : "";
  const notes = sameCo ? formScope.notes : "";

  const patchForm = (p: Partial<Omit<typeof formScope, "co">>) =>
    setFormScope((prev) => ({ ...(prev.co === (activeCompanyId ?? "") ? prev : { co: activeCompanyId ?? "", invId: "", cogsId: "", endingStock: "", notes: "" }), ...p }));

  const { inspecting, openJournal, closeJournal } = useJournalQuickView(activeCompanyId, (msg) =>
    setErrorState({ key: queryKey, msg })
  );

  useEffect(() => {
    if (!activeCompanyId || !isInternal) return;
    let active = true;
    Promise.all([
      apiFetch<InventoryClosingOverviewDto>(`/inventory-closings?year=${fiscalYear}&asOfMonth=${month}`, { companyId: activeCompanyId }),
      apiFetch<AccountDto[]>("/accounts", { companyId: activeCompanyId }),
    ])
      .then(([ov, accs]) => {
        if (!active) return;
        const cogs = accs.filter((a) => !a.isHeader && a.isActive && a.reportSection.startsWith("Cogs"));
        setLoaded({ key: queryKey, overview: ov, cogs });
        setErrorState(null);
      })
      .catch((err) => active && setErrorState({ key: queryKey, msg: err instanceof Error ? err.message : "Error" }));
    return () => { active = false; };
  }, [activeCompanyId, isInternal, fiscalYear, month, queryKey]);

  const selectedBook = useMemo(
    () => overview?.inventoryAccounts.find((a) => a.accountId === inventoryAccountId)?.currentBookBalance ?? 0,
    [overview, inventoryAccountId]
  );
  const invOptions = useMemo(
    () => (overview?.inventoryAccounts ?? []).map((a) => ({ value: a.accountId, code: a.accountCode, label: language === "zh" ? a.nameZh : a.nameId, searchText: `${a.nameId} ${a.nameZh}` })),
    [overview, language]
  );

  const previewDelta = parseAmountInput(endingStock) - selectedBook;

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!activeCompanyId || !inventoryAccountId || !cogsAccountId) return;
    setBusy(true);
    setErrorState(null);
    try {
      await apiFetch("/inventory-closings", {
        method: "POST",
        companyId: activeCompanyId,
        body: JSON.stringify({ year: fiscalYear, month, inventoryAccountId, cogsAccountId, endingStockValue: parseAmountInput(endingStock), notes }),
      });
      patchForm({ endingStock: "", notes: "" });
      showToast(t.auditUx.invSavedToast, "success");
      setReloadTick((v) => v + 1);
      await refreshCompanies();
    } catch (err) {
      setErrorState({ key: queryKey, msg: err instanceof Error ? err.message : "Error" });
    } finally {
      setBusy(false);
    }
  };

  const executeDelete = async () => {
    if (!activeCompanyId || !pendingDeleteId) return;
    setBusy(true);
    try {
      await apiFetch(`/inventory-closings/${pendingDeleteId}`, { method: "DELETE", companyId: activeCompanyId });
      setPendingDeleteId(null);
      showToast(t.auditUx.invDeletedToast, "success");
      setReloadTick((v) => v + 1);
      await refreshCompanies();
    } catch (err) {
      setPendingDeleteId(null);
      setErrorState({ key: queryKey, msg: err instanceof Error ? err.message : "Error" });
    } finally {
      setBusy(false);
    }
  };

  if (!isInternal) return <ForbiddenView language={language} />;

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div>
          <h1 className="text-lg font-semibold text-[#0f172a]">{t.inventoryClosing.title}</h1>
          <p className="text-xs text-[#475569] mt-0.5">{t.inventoryClosing.desc}</p>
        </div>

        {error && <AlertBanner tone="error">{error}</AlertBanner>}

        <form data-tour="ic-form" onSubmit={handleSubmit} className="bg-white border border-[#e2e8f0] rounded-md p-4 space-y-3 text-xs">
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
            <div>
              <label htmlFor="ic-month" className="block font-medium mb-1">{t.inventoryClosing.month}</label>
              <select id="ic-month" value={month} onChange={(e) => setMonth(Number(e.target.value))} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
                {t.periods.months.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}
              </select>
            </div>
            <div>
              <label htmlFor="ic-inv" className="block font-medium mb-1">{t.inventoryClosing.invAccount}</label>
              <SearchableSelect id="ic-inv" required size="md" options={invOptions} value={inventoryAccountId} onChange={(v) => patchForm({ invId: v })} language={language} dropdownMinWidth={260} />
            </div>
            <div>
              <label htmlFor="ic-cogs" className="block font-medium mb-1">{t.inventoryClosing.cogsAccount}</label>
              <AccountCombobox id="ic-cogs" size="md" accounts={cogsAccounts} value={cogsAccountId} onChange={(v) => patchForm({ cogsId: v })} language={language} className="w-full" />
            </div>
            <div>
              <label htmlFor="ic-end" className="block font-medium mb-1">{t.inventoryClosing.endingVal}</label>
              <AmountInput id="ic-end" required value={endingStock} onChange={(v) => patchForm({ endingStock: v })} placeholder="880.000.000" className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md text-right font-mono-num bg-white" />
            </div>
          </div>

          <div className="flex flex-wrap items-end justify-between gap-3 pt-1">
            <div className="flex-1 min-w-[220px]">
              <label htmlFor="ic-notes" className="block font-medium mb-1">{t.crud.invNotesLabel}</label>
              <input id="ic-notes" type="text" value={notes} onChange={(e) => patchForm({ notes: e.target.value })} placeholder={t.crud.invNotesPlaceholder} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md bg-white" />
            </div>
            <div className="flex flex-wrap items-center gap-4 text-[#334155] pb-1.5">
              <span>{t.inventoryClosing.bookVal}: <strong className="font-mono-num text-[#0f172a]">{formatIdr(selectedBook)}</strong></span>
              {endingStock && (
                <span>{t.inventoryClosing.estAdjustment}: <strong className={`font-mono-num ${previewDelta < 0 ? "text-[#b91c1c]" : "text-[#0f766e]"}`}>{formatIdr(previewDelta)}</strong></span>
              )}
            </div>
            <button type="submit" disabled={busy || !inventoryAccountId} className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-[#1e3a8a] text-white font-semibold disabled:opacity-50">
              <Save className="w-3.5 h-3.5" aria-hidden="true" />
              <span>{t.inventoryClosing.postBtn}</span>
            </button>
          </div>
        </form>

        <div data-tour="ic-history" className="table-wrapper">
          <table className="fin-table fin-table-responsive">
            <thead>
              <tr>
                <th scope="col">{t.journals.date}</th>
                <th scope="col">{t.inventoryClosing.invAccount}</th>
                <th scope="col">{t.inventoryClosing.cogsAccount}</th>
                <th scope="col" className="text-right">{t.inventoryClosing.bookVal}</th>
                <th scope="col" className="text-right">{t.inventoryClosing.endingVal}</th>
                <th scope="col" className="text-right">{t.inventoryClosing.estAdjustment}</th>
                <th scope="col">{t.journals.journalNo}</th>
                <th scope="col">{t.periods.action}</th>
              </tr>
            </thead>
            <tbody>
              {(overview?.history ?? []).length === 0 ? (
                <tr><td colSpan={8} className="text-center py-6 text-[#475569]">{t.inventoryClosing.emptyHistory}</td></tr>
              ) : (
                (overview?.history ?? []).map((h) => (
                  <tr key={h.id}>
                    <td data-label={t.journals.date} className="font-mono-num">{h.closingDate}</td>
                    <td data-label={t.inventoryClosing.invAccount}>
                      <div>{h.inventoryAccountCode} - {language === "zh" ? h.inventoryAccountNameZh : h.inventoryAccountNameId}</div>
                      {h.notes && <div className="text-[11px] text-[#475569]">{h.notes}</div>}
                    </td>
                    <td data-label={t.inventoryClosing.cogsAccount}>{h.cogsAccountCode} - {language === "zh" && h.cogsAccountNameZh ? h.cogsAccountNameZh : h.cogsAccountNameId}</td>
                    <td data-label={t.inventoryClosing.bookVal} className="text-right font-mono-num">{formatIdr(h.openingBookValue)}</td>
                    <td data-label={t.inventoryClosing.endingVal} className="text-right font-mono-num">{formatIdr(h.endingStockValue)}</td>
                    <td data-label={t.inventoryClosing.estAdjustment} className={`text-right font-mono-num font-medium ${h.adjustmentAmount < 0 ? "text-[#b91c1c]" : "text-[#0f766e]"}`}>{formatIdr(h.adjustmentAmount)}</td>
                    <td data-label={t.journals.journalNo} className="font-mono-num text-[#1e3a8a]">
                      {h.journalEntryId && h.journalNumber ? (
                        <button type="button" onClick={() => void openJournal(h.journalEntryId!)} className="font-semibold hover:underline">
                          {h.journalNumber}
                        </button>
                      ) : "-"}
                    </td>
                    <td data-label={t.periods.action}>
                      <div className="flex items-center gap-1">
                        <button type="button" aria-label={t.ux.editBtn} onClick={() => setEditingItem(h)} className="p-1 text-[#1e3a8a] hover:bg-[#eff6ff] rounded">
                          <Pencil className="w-3.5 h-3.5" aria-hidden="true" />
                        </button>
                        <button type="button" aria-label={t.journals.deleteBtn} onClick={() => setPendingDeleteId(h.id)} className="p-1 text-[#b91c1c] hover:bg-red-50 rounded">
                          <Trash2 className="w-3.5 h-3.5" aria-hidden="true" />
                        </button>
                      </div>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>

        <ConfirmDialog
          open={pendingDeleteId !== null}
          title={t.auditUx.confirmDeleteInvTitle}
          message={t.auditUx.confirmDeleteInvMsg}
          confirmLabel={t.ux.confirmProceed}
          cancelLabel={t.companies.cancel}
          busy={busy}
          onCancel={() => setPendingDeleteId(null)}
          onConfirm={() => void executeDelete()}
        />

        {activeCompanyId && (
          <InventoryClosingEditDialog
            key={`inv-edit-${editingItem?.id ?? "none"}`}
            item={editingItem}
            companyId={activeCompanyId}
            language={language}
            onClose={() => setEditingItem(null)}
            onSaved={() => { showToast(t.crud.toastInvUpdated, "success"); setReloadTick((v) => v + 1); void refreshCompanies(); }}
          />
        )}

        {activeCompanyId && (
          <JournalDetailDialog
            key={`jv-${inspecting?.id ?? "none"}`}
            journal={inspecting}
            companyId={activeCompanyId}
            language={language}
            isInternal={Boolean(isInternal)}
            onClose={closeJournal}
            onUpdated={() => setReloadTick((v) => v + 1)}
          />
        )}
      </div>
    </WorkspaceShell>
  );
}
