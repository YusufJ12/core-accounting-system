"use client";

import React, { useEffect, useState } from "react";
import Link from "next/link";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { ReportExportToolbar } from "@/components/reports/ReportExportToolbar";
import { IncomeStatement12mTable } from "@/components/reports/IncomeStatement12mTable";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { ForbiddenView } from "@/components/ui/ForbiddenView";
import { SearchableSelect } from "@/components/ui/SearchableSelect";
import { ToggleSwitch } from "@/components/ui/ToggleSwitch";
import { UnderlineTabs } from "@/components/ui/UnderlineTabs";
import { apiFetch } from "@/lib/api";
import { formatIdr } from "@/lib/format";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type {
  CompanyProjectDto,
  IncomeStatement12MonthDto,
  IncomeStatementReportDto,
  ReportAccountLineDto,
} from "@/types/accounting";

export default function IncomeStatementPage() {
  const { user, activeCompany, activeCompanyId, fiscalYear, language } = useWorkspace();
  const t = getDictionary(language);
  const isClientInput = user?.originType === "ExternalClient" && activeCompany?.effectiveRole === "ClientInput";

  const [tab, setTab] = useState<"std" | "matrix">("std");
  const [fromMonth, setFromMonth] = useState(1);
  const [toMonth, setToMonth] = useState(12);
  const [excludeOpeningBalance, setExcludeOpeningBalance] = useState(true);
  const [projectState, setProjectState] = useState<{ co: string; id: string }>({ co: "", id: "" });
  const [projectsState, setProjectsState] = useState<{ co: string; list: CompanyProjectDto[] }>({ co: "", list: [] });
  const [stdLoaded, setStdLoaded] = useState<{ key: string; data: IncomeStatementReportDto } | null>(null);
  const [matrixLoaded, setMatrixLoaded] = useState<{ key: string; data: IncomeStatement12MonthDto } | null>(null);
  const [errorState, setErrorState] = useState<{ key: string; msg: string } | null>(null);
  const tm = Math.max(fromMonth, toMonth);
  const projectId = projectState.co === (activeCompanyId ?? "") ? projectState.id : "";
  const projects = projectsState.co === (activeCompanyId ?? "") ? projectsState.list : [];
  const stdKey = activeCompanyId ? `${activeCompanyId}:${fiscalYear}:${fromMonth}:${tm}:${projectId}:${excludeOpeningBalance}` : "";
  const matrixKey = activeCompanyId ? `${activeCompanyId}:${fiscalYear}:${excludeOpeningBalance}` : "";
  const activeKey = tab === "std" ? stdKey : matrixKey;
  const stdData = stdLoaded?.key === stdKey ? stdLoaded.data : null;
  const matrixData = matrixLoaded?.key === matrixKey ? matrixLoaded.data : null;
  const error = errorState?.key === activeKey ? errorState.msg : "";

  useEffect(() => {
    if (!activeCompanyId) return;
    let active = true;
    apiFetch<CompanyProjectDto[]>("/projects", { companyId: activeCompanyId })
      .then((list) => active && setProjectsState({ co: activeCompanyId, list }))
      .catch((err) => console.error("Failed loading projects for income statement:", err));
    return () => { active = false; };
  }, [activeCompanyId]);

  useEffect(() => {
    if (!activeCompanyId) return;
    let active = true;
    if (tab === "std") {
      const params = new URLSearchParams({
        year: String(fiscalYear),
        fromMonth: String(fromMonth),
        toMonth: String(tm),
        excludeOpeningBalance: String(excludeOpeningBalance),
      });
      if (projectId) params.set("projectId", projectId);
      apiFetch<IncomeStatementReportDto>(`/reports/income-statement?${params.toString()}`, { companyId: activeCompanyId })
        .then((res) => active && (setStdLoaded({ key: stdKey, data: res }), setErrorState(null)))
        .catch((err) => active && setErrorState({ key: stdKey, msg: err instanceof Error ? err.message : "Error" }));
    } else {
      apiFetch<IncomeStatement12MonthDto>(
        `/reports/income-statement-12m?year=${fiscalYear}&excludeOpeningBalance=${excludeOpeningBalance}`,
        { companyId: activeCompanyId }
      )
        .then((res) => active && (setMatrixLoaded({ key: matrixKey, data: res }), setErrorState(null)))
        .catch((err) => active && setErrorState({ key: matrixKey, msg: err instanceof Error ? err.message : "Error" }));
    }
    return () => { active = false; };
  }, [activeCompanyId, fiscalYear, tab, fromMonth, tm, projectId, excludeOpeningBalance, stdKey, matrixKey]);

  const renderLines = (lines: ReportAccountLineDto[], negateOther = false) =>
    lines
      .filter((l) => l.amount !== 0)
      .map((l) => {
        const display = negateOther && l.section === "OtherExpense" ? -l.amount : l.amount;
        const glHref = `/general-ledger?accountId=${encodeURIComponent(l.accountId)}&fromMonth=${fromMonth}&toMonth=${tm}${projectId ? `&projectId=${encodeURIComponent(projectId)}` : ""}`;
        return (
          <tr key={l.accountId}>
            <td className="font-mono-num text-[#1e3a8a] w-28">
              <Link href={glHref} title={t.auditUx.viewLedgerLink} className="hover:underline">
                {l.accountCode}
              </Link>
            </td>
            <td>
              <span className="text-[#0f172a]">{language === "zh" ? l.nameZh : l.nameId}</span>
              <span className="ml-2 px-1.5 py-0.5 rounded bg-slate-50 border border-[#e2e8f0] text-[10px] text-[#475569]">
                {t.coa.fiscalLabels[l.fiscalCategory]}
              </span>
            </td>
            <td className={`text-right font-mono-num ${display < 0 ? "text-[#b91c1c]" : ""}`}>{formatIdr(display)}</td>
          </tr>
        );
      });

  if (isClientInput) return <ForbiddenView language={language} />;

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-lg font-semibold text-[#0f172a]">{t.reports.plTitle}</h1>
            <p className="text-xs text-[#475569] mt-0.5">{t.reports.plDesc}</p>
          </div>
          {activeCompanyId && (
            <div data-tour="pl-export">
              <ReportExportToolbar
                companyId={activeCompanyId}
                companyCode={activeCompany?.code}
                reportType={tab === "matrix" ? "income-statement-12m" : "income-statement"}
                year={fiscalYear}
                fromMonth={fromMonth}
                toMonth={Math.max(fromMonth, toMonth)}
                projectId={tab === "std" && projectId ? projectId : undefined}
                excludeOpeningBalance={excludeOpeningBalance}
                language={language}
              />
            </div>
          )}
        </div>

        <div className="flex flex-wrap items-center justify-between gap-3">
          <div data-tour="pl-tabs">
            <UnderlineTabs
              activeKey={tab}
              onChange={setTab}
              ariaLabel={t.reports.plTitle}
              items={[
                { key: "std", label: t.reports.tabStandardPl },
                { key: "matrix", label: t.reports.tabMatrix12m },
              ]}
            />
          </div>

          <div data-tour="pl-filters" className="flex flex-wrap items-center gap-2 text-xs">
            <ToggleSwitch
              checked={excludeOpeningBalance}
              onChange={setExcludeOpeningBalance}
              label={t.rev29.excludeOpeningPlLabel}
              title={t.rev29.excludeOpeningPlHint}
            />
            {tab === "std" && (
              <>
                <select aria-label={t.reports.fromMonth} value={fromMonth} onChange={(e) => setFromMonth(Number(e.target.value))} className="h-8 px-2 border border-[#cbd5e1] rounded-md bg-white">
                  {t.periods.months.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}
                </select>
                <select aria-label={t.reports.toMonth} value={toMonth} onChange={(e) => setToMonth(Number(e.target.value))} className="h-8 px-2 border border-[#cbd5e1] rounded-md bg-white">
                  {t.periods.months.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}
                </select>
                <SearchableSelect
                  size="sm"
                  allowEmpty
                  emptyLabel={t.reports.allProjects}
                  placeholder={t.reports.allProjects}
                  options={projects.map((p) => ({
                    value: p.id,
                    code: p.code,
                    label: language === "zh" && p.nameZh ? p.nameZh : p.nameId,
                    searchText: `${p.nameId} ${p.nameZh ?? ""}`,
                  }))}
                  value={projectId}
                  onChange={(id) => setProjectState({ co: activeCompanyId ?? "", id })}
                  language={language}
                  ariaLabel={t.journals.lineProject}
                  className="w-44"
                  dropdownMinWidth={220}
                />
              </>
            )}
          </div>
        </div>

        {error && <AlertBanner tone="error">{error}</AlertBanner>}
        {tab === "std" && stdData?.isFrozenSnapshot && (
          <AlertBanner tone="info">{t.auditUx.frozenSnapshotNotice}</AlertBanner>
        )}
        {((tab === "std" && !stdData) || (tab === "matrix" && !matrixData)) && !error && (
          <div className="bg-white border border-[#e2e8f0] rounded-md p-6 text-center text-xs text-[#475569]">{t.common.loading}</div>
        )}

        <div data-tour="pl-report">
          {tab === "std" && stdData && (
            <div className="table-wrapper">
              <table className="fin-table">
                <tbody>
                  <tr className="bg-[#f1f5f9] font-semibold"><td colSpan={3}>{t.reports.secRevenue}</td></tr>
                  {renderLines(stdData.revenueLines)}
                  <tr className="bg-[#f8fafc] font-semibold">
                    <td colSpan={2}>{t.reports.secRevenue}</td>
                    <td className={`text-right font-mono-num ${stdData.totalOperatingRevenue < 0 ? "text-[#b91c1c]" : ""}`}>{formatIdr(stdData.totalOperatingRevenue)}</td>
                  </tr>

                  <tr className="bg-[#f1f5f9] font-semibold"><td colSpan={3}>{t.reports.secCogs}</td></tr>
                  {renderLines(stdData.cogsLines)}
                  {(stdData.cogsBreakdown.rawMaterialUsed > 0 || stdData.cogsBreakdown.factoryOverhead > 0) && (
                    <tr className="bg-[#f8fafc] text-[11px] text-[#475569]">
                      <td>COGM</td>
                      <td colSpan={2}>
                        {t.reports.cogsRm}: {formatIdr(stdData.cogsBreakdown.rawMaterialUsed)} | {t.reports.cogsDl}:{" "}
                        {formatIdr(stdData.cogsBreakdown.directLabor)} | {t.reports.cogsOh}:{" "}
                        {formatIdr(stdData.cogsBreakdown.factoryOverhead)}
                      </td>
                    </tr>
                  )}
                  <tr className="bg-[#f8fafc] font-semibold">
                    <td colSpan={2}>{t.reports.grossProfit}</td>
                    <td className={`text-right font-mono-num ${stdData.grossProfit < 0 ? "text-[#b91c1c]" : "text-[#0f766e]"}`}>
                      {formatIdr(stdData.grossProfit)}
                    </td>
                  </tr>

                  <tr className="bg-[#f1f5f9] font-semibold"><td colSpan={3}>{t.reports.secOpEx}</td></tr>
                  {renderLines(stdData.operatingExpenseLines)}
                  <tr className="bg-[#f8fafc] font-semibold">
                    <td colSpan={2}>{t.reports.operatingProfit}</td>
                    <td className={`text-right font-mono-num ${stdData.operatingProfit < 0 ? "text-[#b91c1c]" : ""}`}>
                      {formatIdr(stdData.operatingProfit)}
                    </td>
                  </tr>

                  <tr className="bg-[#f1f5f9] font-semibold"><td colSpan={3}>{t.reports.secOther}</td></tr>
                  {renderLines(stdData.otherIncomeExpenseLines, true)}
                  <tr className="bg-[#f8fafc] font-semibold">
                    <td colSpan={2}>{t.reports.profitBeforeTax}</td>
                    <td className={`text-right font-mono-num ${stdData.profitBeforeTax < 0 ? "text-[#b91c1c]" : ""}`}>
                      {formatIdr(stdData.profitBeforeTax)}
                    </td>
                  </tr>

                  {stdData.taxExpenseLines.some((x) => x.amount !== 0) && (
                    <>
                      <tr className="bg-[#f1f5f9] font-semibold"><td colSpan={3}>{t.reports.secTax}</td></tr>
                      {renderLines(stdData.taxExpenseLines)}
                    </>
                  )}

                  <tr className="bg-[#eff6ff] font-semibold text-sm">
                    <td colSpan={2}>{t.reports.netProfit}</td>
                    <td className={`text-right font-mono-num ${stdData.netProfit < 0 ? "text-[#b91c1c]" : "text-[#0f766e]"}`}>
                      {formatIdr(stdData.netProfit)}
                    </td>
                  </tr>
                </tbody>
              </table>
            </div>
          )}

          {tab === "matrix" && matrixData && (
            <IncomeStatement12mTable matrixData={matrixData} language={language} />
          )}
        </div>
      </div>
    </WorkspaceShell>
  );
}
