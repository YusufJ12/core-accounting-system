"use client";

import React, { useEffect, useState } from "react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { ReportExportToolbar } from "@/components/reports/ReportExportToolbar";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { SearchableSelect } from "@/components/ui/SearchableSelect";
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
  const { activeCompany, activeCompanyId, fiscalYear, language } = useWorkspace();
  const t = getDictionary(language);

  const [tab, setTab] = useState<"std" | "matrix">("std");
  const [fromMonth, setFromMonth] = useState(1);
  const [toMonth, setToMonth] = useState(12);
  const [projectId, setProjectId] = useState("");
  const [projects, setProjects] = useState<CompanyProjectDto[]>([]);
  const [stdData, setStdData] = useState<IncomeStatementReportDto | null>(null);
  const [matrixData, setMatrixData] = useState<IncomeStatement12MonthDto | null>(null);
  const [error, setError] = useState("");

  useEffect(() => {
    if (!activeCompanyId) return;
    let active = true;
    apiFetch<CompanyProjectDto[]>("/projects", { companyId: activeCompanyId })
      .then((list) => active && setProjects(list))
      .catch(() => {});
    return () => {
      active = false;
    };
  }, [activeCompanyId]);

  useEffect(() => {
    if (!activeCompanyId) return;
    let active = true;
    if (tab === "std") {
      const params = new URLSearchParams({
        year: String(fiscalYear),
        fromMonth: String(fromMonth),
        toMonth: String(Math.max(fromMonth, toMonth)),
      });
      if (projectId) params.set("projectId", projectId);
      apiFetch<IncomeStatementReportDto>(`/reports/income-statement?${params.toString()}`, { companyId: activeCompanyId })
        .then((res) => active && (setStdData(res), setError("")))
        .catch((err) => active && setError(err instanceof Error ? err.message : "Error"));
    } else {
      apiFetch<IncomeStatement12MonthDto>(`/reports/income-statement-12m?year=${fiscalYear}`, { companyId: activeCompanyId })
        .then((res) => active && (setMatrixData(res), setError("")))
        .catch((err) => active && setError(err instanceof Error ? err.message : "Error"));
    }
    return () => {
      active = false;
    };
  }, [activeCompanyId, fiscalYear, tab, fromMonth, toMonth, projectId]);

  const renderLines = (lines: ReportAccountLineDto[], negateOther = false) =>
    lines
      .filter((l) => l.amount !== 0)
      .map((l) => {
        const display = negateOther && l.section === "OtherExpense" ? -l.amount : l.amount;
        return (
          <tr key={l.accountId}>
            <td className="font-mono-num text-[#1e3a8a] w-28">{l.accountCode}</td>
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

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-lg font-semibold text-[#0f172a]">{t.reports.plTitle}</h1>
            <p className="text-xs text-[#475569] mt-0.5">{t.reports.plDesc}</p>
          </div>
          {activeCompanyId && (
            <ReportExportToolbar
              companyId={activeCompanyId}
              companyCode={activeCompany?.code}
              reportType={tab === "matrix" ? "income-statement-12m" : "income-statement"}
              year={fiscalYear}
              fromMonth={fromMonth}
              toMonth={Math.max(fromMonth, toMonth)}
              projectId={tab === "std" && projectId ? projectId : undefined}
              language={language}
            />
          )}
        </div>

        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-[#e2e8f0] pb-2" role="tablist">
          <div className="flex gap-2">
            <button
              type="button"
              role="tab"
              aria-selected={tab === "std"}
              onClick={() => setTab("std")}
              className={`px-3 py-1.5 rounded-md text-xs font-semibold ${
                tab === "std" ? "bg-[#1e3a8a] text-white" : "bg-white border border-[#cbd5e1] text-[#334155]"
              }`}
            >
              {t.reports.tabStandardPl}
            </button>
            <button
              type="button"
              role="tab"
              aria-selected={tab === "matrix"}
              onClick={() => setTab("matrix")}
              className={`px-3 py-1.5 rounded-md text-xs font-semibold ${
                tab === "matrix" ? "bg-[#1e3a8a] text-white" : "bg-white border border-[#cbd5e1] text-[#334155]"
              }`}
            >
              {t.reports.tabMatrix12m}
            </button>
          </div>

          {tab === "std" && (
            <div className="flex flex-wrap items-center gap-2 text-xs">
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
                onChange={setProjectId}
                language={language}
                ariaLabel={t.journals.lineProject}
                className="w-44"
                dropdownMinWidth={220}
              />
            </div>
          )}
        </div>

        {error && <AlertBanner tone="error">{error}</AlertBanner>}

        {tab === "std" && stdData && (
          <div className="table-wrapper">
            <table className="fin-table">
              <tbody>
                <tr className="bg-[#f1f5f9] font-semibold"><td colSpan={3}>{t.reports.secRevenue}</td></tr>
                {renderLines(stdData.revenueLines)}
                <tr className="bg-[#f8fafc] font-semibold">
                  <td colSpan={2}>{t.reports.secRevenue}</td>
                  <td className="text-right font-mono-num">{formatIdr(stdData.totalOperatingRevenue)}</td>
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
          <div tabIndex={0} role="region" aria-label={t.reports.tabMatrix12m} className="table-wrapper">
            <table className="fin-table min-w-[1280px]">
              <thead>
                <tr>
                  <th scope="col" className="sticky-col bg-[#f1f5f9]">{t.coa.code}</th>
                  <th scope="col">{t.coa.nameId}</th>
                  {t.periods.months.map((m) => (
                    <th key={m} scope="col" className="text-right">{m.slice(0, 3)}</th>
                  ))}
                  <th scope="col" className="text-right">{t.reports.annualTotal}</th>
                </tr>
              </thead>
              <tbody>
                {matrixData.rows
                  .filter((r) => r.annualTotal !== 0)
                  .map((r) => (
                    <tr key={r.accountId}>
                      <td className="sticky-col bg-white font-mono-num font-semibold text-[#1e3a8a]">{r.accountCode}</td>
                      <td className="whitespace-nowrap">{language === "zh" ? r.nameZh : r.nameId}</td>
                      {r.months.map((val, idx) => (
                        <td key={idx} className={`text-right font-mono-num ${val < 0 ? "text-[#b91c1c]" : ""}`}>
                          {val === 0 ? "-" : formatIdr(val)}
                        </td>
                      ))}
                      <td className="text-right font-mono-num font-semibold">{formatIdr(r.annualTotal)}</td>
                    </tr>
                  ))}
                <tr className="bg-[#eff6ff] font-semibold">
                  <td colSpan={2}>{t.reports.netProfit}</td>
                  {matrixData.monthlyNetProfitTotals.map((val, idx) => (
                    <td key={idx} className={`text-right font-mono-num ${val < 0 ? "text-[#b91c1c]" : "text-[#0f766e]"}`}>
                      {val === 0 ? "-" : formatIdr(val)}
                    </td>
                  ))}
                  <td className={`text-right font-mono-num ${matrixData.annualNetProfit < 0 ? "text-[#b91c1c]" : "text-[#0f766e]"}`}>
                    {formatIdr(matrixData.annualNetProfit)}
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
        )}
      </div>
    </WorkspaceShell>
  );
}
