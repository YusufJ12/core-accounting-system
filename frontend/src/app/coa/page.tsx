"use client";

import React, { useCallback, useEffect, useMemo, useState } from "react";
import Link from "next/link";
import { Copy, FileSpreadsheet, Landmark, Layers, Plus } from "lucide-react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { AccountFormDialog } from "@/components/coa/AccountFormDialog";
import { CoaAccountsTable } from "@/components/coa/CoaAccountsTable";
import { CoaImportToolsDialog } from "@/components/coa/CoaImportToolsDialog";
import { CoaTemplateManagerDialog } from "@/components/coa/CoaTemplateManagerDialog";
import { ReportExportToolbar } from "@/components/reports/ReportExportToolbar";
import { ExcelMasterImportDialog } from "@/components/ui/ExcelMasterImportDialog";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { ConfirmDialog } from "@/components/ui/ConfirmDialog";
import { ForbiddenView } from "@/components/ui/ForbiddenView";
import { useToast } from "@/context/ToastContext";
import { apiFetch } from "@/lib/api";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { AccountDto, AccountTypeDto, CoaTemplateSummaryDto, SptAccountMappingDto } from "@/types/accounting";

export default function CoaPage() {
  const { user, companies, activeCompany, activeCompanyId, fiscalYear, language, refreshCompanies } = useWorkspace();
  const { showToast } = useToast();
  const t = getDictionary(language);
  const isInternal = user?.originType === "InternalFirm";
  const isSupervisor = isInternal && (user?.systemRole === "FirmOwner" || user?.systemRole === "FirmSupervisor");

  const [accounts, setAccounts] = useState<AccountDto[]>([]);
  const [accountTypes, setAccountTypes] = useState<AccountTypeDto[]>([]);
  const [sptMappings, setSptMappings] = useState<SptAccountMappingDto[]>([]);
  const [templates, setTemplates] = useState<CoaTemplateSummaryDto[]>([]);
  const [loadedCompanyId, setLoadedCompanyId] = useState<string | null>(null);
  const [error, setError] = useState("");

  const [searchTerm, setSearchTerm] = useState("");
  const [posFilter, setPosFilter] = useState("ALL");
  const [fiscalFilter, setFiscalFilter] = useState("ALL");

  const [formOpen, setFormOpen] = useState(false);
  const [editing, setEditing] = useState<AccountDto | null>(null);
  const [pendingDelete, setPendingDelete] = useState<AccountDto | null>(null);
  const [deleting, setDeleting] = useState(false);
  const [toolMode, setToolMode] = useState<"template" | "copy" | null>(null);
  const [excelImportOpen, setExcelImportOpen] = useState(false);

  const loadTemplates = useCallback(async () => {
    const list = await apiFetch<CoaTemplateSummaryDto[]>("/masters/coa-templates");
    setTemplates(list);
  }, []);

  const loadAccounts = useCallback(async () => {
    if (!activeCompanyId) return;
    try {
      const list = await apiFetch<AccountDto[]>("/accounts", { companyId: activeCompanyId });
      setAccounts(list);
      setError("");
      setLoadedCompanyId(activeCompanyId);
      await refreshCompanies();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    }
  }, [activeCompanyId, refreshCompanies]);

  useEffect(() => {
    if (!activeCompanyId) return;
    let active = true;
    apiFetch<AccountDto[]>("/accounts", { companyId: activeCompanyId })
      .then((list) => { if (active) { setAccounts(list); setError(""); setLoadedCompanyId(activeCompanyId); } })
      .catch((err) => active && setError(err instanceof Error ? err.message : "Error"));
    return () => { active = false; };
  }, [activeCompanyId]);

  useEffect(() => {
    if (!user) return;
    let active = true;
    apiFetch<AccountTypeDto[]>("/masters/account-types")
      .then((list) => active && setAccountTypes(list))
      .catch((err) => active && setError(err instanceof Error ? err.message : "Error"));
    if (isInternal) {
      Promise.all([apiFetch<SptAccountMappingDto[]>("/masters/spt-mappings"), apiFetch<CoaTemplateSummaryDto[]>("/masters/coa-templates")])
        .then(([spts, tpls]) => { if (active) { setSptMappings(spts); setTemplates(tpls); } })
        .catch((err) => active && setError(err instanceof Error ? err.message : "Error"));
    }
    return () => { active = false; };
  }, [user, isInternal]);

  const filtered = useMemo(() => {
    const q = searchTerm.trim().toLowerCase();
    return accounts.filter((a) => {
      if (posFilter !== "ALL" && a.reportPosition !== posFilter) return false;
      if (fiscalFilter !== "ALL" && a.fiscalCategory !== fiscalFilter) return false;
      if (!q) return true;
      return a.code.toLowerCase().includes(q) || a.nameId.toLowerCase().includes(q) || a.nameZh.toLowerCase().includes(q);
    });
  }, [accounts, searchTerm, posFilter, fiscalFilter]);

  const loading = Boolean(activeCompanyId && loadedCompanyId !== activeCompanyId && !error);
  const isClientInput = user?.originType === "ExternalClient" && activeCompany?.effectiveRole === "ClientInput";
  if (isClientInput) return <ForbiddenView language={language} />;

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-lg font-semibold text-[#0f172a]">{t.coa.title}</h1>
            <p className="text-xs text-[#475569] mt-0.5">{t.coa.desc}</p>
          </div>
          <div data-tour="coa-actions" className="flex flex-wrap items-center gap-2">
            {activeCompanyId && (
              <ReportExportToolbar
                companyId={activeCompanyId}
                companyCode={activeCompany?.code}
                reportType="coa"
                year={fiscalYear}
                search={searchTerm.trim() || undefined}
                position={posFilter !== "ALL" ? posFilter : undefined}
                fiscalCategory={fiscalFilter !== "ALL" ? fiscalFilter : undefined}
                language={language}
              />
            )}
            {isInternal && activeCompanyId && (
              <>
                <Link href="/tax-masters?tab=accountTypes" className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-[#0f172a] text-xs font-medium">
                  <Landmark className="w-3.5 h-3.5 text-[#1e3a8a]" aria-hidden="true" />
                  <span>{t.masterUx.shortcutAccountTypes}</span>
                </Link>
                <button type="button" onClick={() => setExcelImportOpen(true)} className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-[#0f172a] text-xs font-medium">
                  <FileSpreadsheet className="w-3.5 h-3.5 text-[#0f766e]" aria-hidden="true" />
                  <span>{t.doc.importExcelBtn}</span>
                </button>
                <button type="button" onClick={() => setToolMode("template")} className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-[#0f172a] text-xs font-medium">
                  <Layers className="w-3.5 h-3.5" aria-hidden="true" />
                  <span>{t.rev29.manageTemplatesBtn}</span>
                </button>
                <button type="button" onClick={() => setToolMode("copy")} className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-[#0f172a] text-xs font-medium">
                  <Copy className="w-3.5 h-3.5" aria-hidden="true" />
                  <span>{t.coa.copyFromCompany}</span>
                </button>
                <button type="button" onClick={() => { setEditing(null); setFormOpen(true); }} className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white text-xs font-semibold">
                  <Plus className="w-4 h-4" aria-hidden="true" />
                  <span>{t.coa.openAccount}</span>
                </button>
              </>
            )}
          </div>
        </div>

        <search data-tour="coa-search-filter" className="bg-white border border-[#e2e8f0] rounded-md p-3 flex flex-wrap items-center gap-3 text-xs">
          <div className="flex-1 min-w-[220px]">
            <label htmlFor="coa-search" className="sr-only">{t.coa.searchPlaceholder}</label>
            <input id="coa-search" type="search" spellCheck={false} value={searchTerm} onChange={(e) => setSearchTerm(e.target.value)} placeholder={t.coa.searchPlaceholder} className="w-full h-9 px-3 border border-[#cbd5e1] rounded-md" />
          </div>
          <select aria-label={t.coa.position} value={posFilter} onChange={(e) => setPosFilter(e.target.value)} className="h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
            <option value="ALL">{t.coa.allPositions}</option>
            <option value="BalanceSheet">{t.coa.balanceSheet}</option>
            <option value="IncomeStatement">{t.coa.incomeStatement}</option>
          </select>
          <select aria-label={t.coa.fiscalCategory} value={fiscalFilter} onChange={(e) => setFiscalFilter(e.target.value)} className="h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
            <option value="ALL">{t.coa.allFiscal}</option>
            <option value="DeductibleNormal">{t.coa.fiscalLabels.DeductibleNormal}</option>
            <option value="NonDeductible100">{t.coa.fiscalLabels.NonDeductible100}</option>
            <option value="NonDeductible50">{t.coa.fiscalLabels.NonDeductible50}</option>
            <option value="FinalTax">{t.coa.fiscalLabels.FinalTax}</option>
            <option value="NonTaxable">{t.coa.fiscalLabels.NonTaxable}</option>
          </select>
        </search>

        {error && <AlertBanner tone="error">{error}</AlertBanner>}

        <div data-tour="coa-table">
          {!loading && accounts.length === 0 ? (
            <div className="bg-white border border-[#e2e8f0] rounded-md p-6 text-center space-y-3">
              <h2 className="text-sm font-semibold text-[#0f172a]">{t.coa.emptyTitle}</h2>
              <p className="text-xs text-[#475569]">{t.coa.emptyDesc}</p>
              {isInternal && (
                <div className="flex justify-center gap-2 pt-1">
                  <button type="button" onClick={() => setToolMode("template")} className="h-9 px-3 rounded-md bg-[#1e3a8a] text-white text-xs font-semibold">{t.coa.applyTemplate}</button>
                  <button type="button" onClick={() => setToolMode("copy")} className="h-9 px-3 rounded-md border border-[#cbd5e1] bg-white text-[#0f172a] text-xs font-semibold">{t.coa.copyFromCompany}</button>
                </div>
              )}
            </div>
          ) : (
            <CoaAccountsTable
              accounts={filtered}
              loading={loading}
              isInternal={Boolean(isInternal)}
              language={language}
              onEdit={(a) => {
                setEditing(a);
                setFormOpen(true);
              }}
              onDelete={(a) => setPendingDelete(a)}
            />
          )}
        </div>

        <ConfirmDialog
          open={pendingDelete !== null}
          title={t.crud.confirmDeleteAccountTitle}
          message={pendingDelete ? `${pendingDelete.code} - ${language === "zh" ? pendingDelete.nameZh : pendingDelete.nameId}. ${t.crud.confirmDeleteAccountMsg}` : t.crud.confirmDeleteAccountMsg}
          confirmLabel={t.ux.confirmProceed}
          cancelLabel={t.companies.cancel}
          busy={deleting}
          onCancel={() => setPendingDelete(null)}
          onConfirm={async () => {
            if (!activeCompanyId || !pendingDelete) return;
            setDeleting(true);
            try {
              await apiFetch(`/accounts/${pendingDelete.id}`, { method: "DELETE", companyId: activeCompanyId });
              setPendingDelete(null);
              showToast(t.crud.toastAccountDeleted, "success");
              await loadAccounts();
            } catch (err) {
              setPendingDelete(null);
              setError(err instanceof Error ? err.message : "Error");
            } finally {
              setDeleting(false);
            }
          }}
        />

        {activeCompanyId && isInternal && (
          <>
            <AccountFormDialog
              key={`${formOpen}-${editing?.id ?? "new"}`}
              open={formOpen}
              editing={editing}
              companyId={activeCompanyId}
              language={language}
              accounts={accounts}
              accountTypes={accountTypes}
              sptMappings={sptMappings}
              onClose={() => setFormOpen(false)}
              onSaved={loadAccounts}
            />
            <CoaTemplateManagerDialog
              open={toolMode === "template"}
              companyId={activeCompanyId}
              language={language}
              templates={templates}
              accountTypes={accountTypes}
              companyAccounts={accounts}
              isSupervisor={Boolean(isSupervisor)}
              onClose={() => setToolMode(null)}
              onApplied={loadAccounts}
              onTemplatesChanged={loadTemplates}
            />
            <CoaImportToolsDialog
              mode={toolMode === "copy" ? "copy" : null}
              companyId={activeCompanyId}
              language={language}
              templates={templates}
              companies={companies}
              onClose={() => setToolMode(null)}
              onCompleted={loadAccounts}
            />
            <ExcelMasterImportDialog
              open={excelImportOpen}
              mode="coa"
              companyId={activeCompanyId}
              companyCode={activeCompany?.code}
              language={language}
              onClose={() => setExcelImportOpen(false)}
              onImported={loadAccounts}
            />
          </>
        )}
      </div>
    </WorkspaceShell>
  );
}
