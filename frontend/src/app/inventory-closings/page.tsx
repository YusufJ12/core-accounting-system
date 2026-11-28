"use client";

import React, { useEffect, useMemo, useState } from "react";
import { Save, Trash2 } from "lucide-react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { AccountCombobox } from "@/components/ui/AccountCombobox";
import { AmountInput } from "@/components/ui/AmountInput";
import { ConfirmDialog } from "@/components/ui/ConfirmDialog";
import { SearchableSelect } from "@/components/ui/SearchableSelect";
import { useToast } from "@/context/ToastContext";
import { apiFetch } from "@/lib/api";
import { formatIdr, parseAmountInput } from "@/lib/format";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { AccountDto, InventoryClosingOverviewDto } from "@/types/accounting";

export default function InventoryClosingsPage() {
  const { user, activeCompanyId, fiscalYear, language } = useWorkspace();
  const { showToast } = useToast();
  const t = getDictionary(language);
  const isInternal = user?.originType === "InternalFirm";

  const [month, setMonth] = useState(1);
  const [overview, setOverview] = useState<InventoryClosingOverviewDto | null>(null);
  const [cogsAccounts, setCogsAccounts] = useState<AccountDto[]>([]);
  const [inventoryAccountId, setInventoryAccountId] = useState("");
  const [cogsAccountId, setCogsAccountId] = useState("");
  const [endingStock, setEndingStock] = useState("");
  const [notes, setNotes] = useState("");
  const [pendingDeleteId, setPendingDeleteId] = useState<string | null>(null);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  const loadData = async () => {
    if (!activeCompanyId) return;
    const [ov, accs] = await Promise.all([
      apiFetch<InventoryClosingOverviewDto>(`/inventory-closings?year=${fiscalYear}&asOfMonth=${month}`, { companyId: activeCompanyId }),
      apiFetch<AccountDto[]>("/accounts", { companyId: activeCompanyId }),
    ]);
    setOverview(ov);
    const cogs = accs.filter((a) => !a.isHeader && a.isActive && (a.reportSection.startsWith("Cogs") || a.reportSection === "GeneralAdminExpense"));
    setCogsAccounts(cogs);
    setInventoryAccountId((prev) => (ov.inventoryAccounts.some((x) => x.accountId === prev) ? prev : ov.inventoryAccounts[0]?.accountId ?? ""));
    setCogsAccountId((prev) => (cogs.some((x) => x.id === prev) ? prev : cogs[0]?.id ?? ""));
  };

  useEffect(() => {
    if (!activeCompanyId || !isInternal) return;
    let active = true;
    Promise.all([
      apiFetch<InventoryClosingOverviewDto>(`/inventory-closings?year=${fiscalYear}&asOfMonth=${month}`, { companyId: activeCompanyId }),
      apiFetch<AccountDto[]>("/accounts", { companyId: activeCompanyId }),
    ])
      .then(([ov, accs]) => {
        if (!active) return;
        setOverview(ov);
        const cogs = accs.filter((a) => !a.isHeader && a.isActive && (a.reportSection.startsWith("Cogs") || a.reportSection === "GeneralAdminExpense"));
        setCogsAccounts(cogs);
        setInventoryAccountId(ov.inventoryAccounts[0]?.accountId ?? "");
        setCogsAccountId(cogs[0]?.id ?? "");
        setError("");
      })
      .catch((err) => active && setError(err instanceof Error ? err.message : "Error"));
    return () => { active = false; };
  }, [activeCompanyId, isInternal, fiscalYear, month]);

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
    setError("");
    try {
      await apiFetch("/inventory-closings", {
        method: "POST",
        companyId: activeCompanyId,
        body: JSON.stringify({ year: fiscalYear, month, inventoryAccountId, cogsAccountId, endingStockValue: parseAmountInput(endingStock), notes }),
      });
      setEndingStock("");
      setNotes("");
      showToast(t.auditUx.invSavedToast, "success");
      await loadData();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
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
      await loadData();
    } catch (err) {
      setPendingDeleteId(null);
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setBusy(false);
    }
  };

  if (!isInternal) {
    return (
      <WorkspaceShell>
        <AlertBanner tone="error">{t.common.forbidden}</AlertBanner>
      </WorkspaceShell>
    );
  }

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div>
          <h1 className="text-lg font-semibold text-[#0f172a]">{t.inventoryClosing.title}</h1>
          <p className="text-xs text-[#475569] mt-0.5">{t.inventoryClosing.desc}</p>
        </div>

        {error && <AlertBanner tone="error">{error}</AlertBanner>}

        <form onSubmit={handleSubmit} className="bg-white border border-[#e2e8f0] rounded-md p-4 space-y-3 text-xs">
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
            <div>
              <label htmlFor="ic-month" className="block font-medium mb-1">{t.inventoryClosing.month}</label>
              <select id="ic-month" value={month} onChange={(e) => setMonth(Number(e.target.value))} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
                {t.periods.months.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}
              </select>
            </div>
            <div>
              <label htmlFor="ic-inv" className="block font-medium mb-1">{t.inventoryClosing.invAccount}</label>
              <SearchableSelect id="ic-inv" required size="md" options={invOptions} value={inventoryAccountId} onChange={setInventoryAccountId} language={language} dropdownMinWidth={260} />
            </div>
            <div>
              <label htmlFor="ic-cogs" className="block font-medium mb-1">{t.inventoryClosing.cogsAccount}</label>
              <AccountCombobox id="ic-cogs" size="md" accounts={cogsAccounts} value={cogsAccountId} onChange={setCogsAccountId} language={language} className="w-full" />
            </div>
            <div>
              <label htmlFor="ic-end" className="block font-medium mb-1">{t.inventoryClosing.endingVal}</label>
              <AmountInput id="ic-end" required value={endingStock} onChange={setEndingStock} placeholder="880.000.000" className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md text-right font-mono-num bg-white" />
            </div>
          </div>

          <div className="flex flex-wrap items-center justify-between gap-3 pt-1">
            <div className="flex flex-wrap items-center gap-4 text-[#334155]">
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

        <div className="table-wrapper">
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
                    <td className="font-mono-num">{h.closingDate}</td>
                    <td>{h.inventoryAccountCode} - {language === "zh" ? h.inventoryAccountNameZh : h.inventoryAccountNameId}</td>
                    <td>{h.cogsAccountCode} - {h.cogsAccountNameId}</td>
                    <td className="text-right font-mono-num">{formatIdr(h.openingBookValue)}</td>
                    <td className="text-right font-mono-num">{formatIdr(h.endingStockValue)}</td>
                    <td className={`text-right font-mono-num font-medium ${h.adjustmentAmount < 0 ? "text-[#b91c1c]" : "text-[#0f766e]"}`}>{formatIdr(h.adjustmentAmount)}</td>
                    <td className="font-mono-num text-[#1e3a8a]">{h.journalNumber ?? "-"}</td>
                    <td>
                      <button type="button" aria-label={t.journals.deleteBtn} onClick={() => setPendingDeleteId(h.id)} className="p-1 text-[#b91c1c] hover:bg-red-50 rounded">
                        <Trash2 className="w-3.5 h-3.5" aria-hidden="true" />
                      </button>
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
      </div>
    </WorkspaceShell>
  );
}
