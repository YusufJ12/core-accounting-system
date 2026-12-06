"use client";

import React, { useEffect, useState } from "react";
import Link from "next/link";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { ReportExportToolbar } from "@/components/reports/ReportExportToolbar";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { ForbiddenView } from "@/components/ui/ForbiddenView";
import { apiFetch } from "@/lib/api";
import { formatIdr } from "@/lib/format";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { BalanceSheetReportDto, ReportAccountLineDto } from "@/types/accounting";

export default function BalanceSheetPage() {
  const { user, activeCompany, activeCompanyId, fiscalYear, language } = useWorkspace();
  const t = getDictionary(language);
  const isClientInput = user?.originType === "ExternalClient" && activeCompany?.effectiveRole === "ClientInput";

  const [asOfMonth, setAsOfMonth] = useState(12);
  const [loaded, setLoaded] = useState<{ key: string; data: BalanceSheetReportDto } | null>(null);
  const [errorState, setErrorState] = useState<{ key: string; msg: string } | null>(null);

  const queryKey = activeCompanyId ? `${activeCompanyId}:${fiscalYear}:${asOfMonth}` : "";
  const data = loaded?.key === queryKey ? loaded.data : null;
  const error = errorState?.key === queryKey ? errorState.msg : "";

  useEffect(() => {
    if (!activeCompanyId) return;
    let active = true;
    apiFetch<BalanceSheetReportDto>(`/reports/balance-sheet?year=${fiscalYear}&asOfMonth=${asOfMonth}`, {
      companyId: activeCompanyId,
    })
      .then((res) => active && (setLoaded({ key: queryKey, data: res }), setErrorState(null)))
      .catch((err) => active && setErrorState({ key: queryKey, msg: err instanceof Error ? err.message : "Error" }));
    return () => {
      active = false;
    };
  }, [activeCompanyId, fiscalYear, asOfMonth, queryKey]);

  const renderCode = (l: ReportAccountLineDto) =>
    l.accountId === "00000000-0000-0000-0000-000000000000" ? (
      l.accountCode
    ) : (
      <Link
        href={`/general-ledger?accountId=${encodeURIComponent(l.accountId)}&fromMonth=1&toMonth=${asOfMonth}`}
        title={t.auditUx.viewLedgerLink}
        className="hover:underline"
      >
        {l.accountCode}
      </Link>
    );

  const renderSection = (title: string, lines: ReportAccountLineDto[], subtotalLabel: string, subtotalVal: number) => (
    <>
      <tr className="bg-[#f1f5f9] font-semibold">
        <td colSpan={3}>{title}</td>
      </tr>
      {lines.map((l) => (
        <tr key={l.accountId}>
          <td className="font-mono-num text-[#1e3a8a] w-24">{renderCode(l)}</td>
          <td>{language === "zh" ? l.nameZh : l.nameId}</td>
          <td className={`text-right font-mono-num ${l.amount < 0 ? "text-[#b91c1c]" : ""}`}>{formatIdr(l.amount)}</td>
        </tr>
      ))}
      <tr className="bg-[#f8fafc] font-semibold">
        <td colSpan={2}>{subtotalLabel}</td>
        <td className={`text-right font-mono-num ${subtotalVal < 0 ? "text-[#b91c1c]" : ""}`}>{formatIdr(subtotalVal)}</td>
      </tr>
    </>
  );

  if (isClientInput) return <ForbiddenView language={language} />;

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-lg font-semibold text-[#0f172a]">{t.reports.bsTitle}</h1>
            <p className="text-xs text-[#475569] mt-0.5">{t.reports.bsDesc}</p>
          </div>
          <div className="flex flex-wrap items-center gap-2">
            {activeCompanyId && (
              <div data-tour="bs-export">
                <ReportExportToolbar
                  companyId={activeCompanyId}
                  companyCode={activeCompany?.code}
                  reportType="balance-sheet"
                  year={fiscalYear}
                  asOfMonth={asOfMonth}
                  language={language}
                />
              </div>
            )}
            <label data-tour="bs-month" className="no-print flex items-center gap-2 text-xs bg-white border border-[#e2e8f0] rounded-md px-3 py-1.5">
            <span>{t.reports.asOfMonth}:</span>
            <select value={asOfMonth} onChange={(e) => setAsOfMonth(Number(e.target.value))} className="h-7 px-1.5 border border-[#cbd5e1] rounded bg-white">
              {t.periods.months.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}
            </select>
            </label>
          </div>
        </div>

        {error && <AlertBanner tone="error">{error}</AlertBanner>}
        {data?.isFrozenSnapshot && <AlertBanner tone="info">{t.auditUx.frozenSnapshotNotice}</AlertBanner>}
        {!data && !error && (
          <div className="bg-white border border-[#e2e8f0] rounded-md p-6 text-center text-xs text-[#475569]">{t.common.loading}</div>
        )}

        {data && (
          <div data-tour="bs-report" className="space-y-4">
            <AlertBanner tone={data.isBalanced ? "success" : "error"} className="font-semibold">
              {data.isBalanced ? t.reports.bsBalancedOk : `${t.reports.bsBalancedDiff}: ${formatIdr(data.difference)}`}
            </AlertBanner>

            <div className="grid grid-cols-1 lg:grid-cols-2 gap-4">
              <div className="table-wrapper">
                <table className="fin-table">
                  <thead>
                    <tr>
                      <th colSpan={3} scope="colgroup">{t.reports.assetsHeading}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {renderSection(t.reports.currentAssets, data.currentAssets, t.reports.currentAssets, data.totalCurrentAssets)}
                    {renderSection(t.reports.fixedAssets, data.fixedAndContraAssets, t.reports.fixedAssets, data.totalNetFixedAssets)}
                    <tr className="bg-[#eff6ff] font-semibold">
                      <td colSpan={2}>{t.reports.totalAssets}</td>
                      <td className={`text-right font-mono-num ${data.totalAssets < 0 ? "text-[#b91c1c]" : ""}`}>
                        {formatIdr(data.totalAssets)}
                      </td>
                    </tr>
                  </tbody>
                </table>
              </div>

              <div className="table-wrapper">
                <table className="fin-table">
                  <thead>
                    <tr>
                      <th colSpan={3} scope="colgroup">{t.reports.liabilitiesHeading}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {renderSection(t.reports.currentLiab, data.currentLiabilities, t.reports.currentLiab, data.totalCurrentLiabilities)}
                    {data.longTermLiabilities.length > 0 &&
                      renderSection(t.reports.longTermLiab, data.longTermLiabilities, t.reports.longTermLiab, data.totalLongTermLiabilities)}
                    <tr className="bg-[#f8fafc] font-semibold">
                      <td colSpan={2}>{t.reports.totalLiab}</td>
                      <td className={`text-right font-mono-num ${data.totalLiabilities < 0 ? "text-[#b91c1c]" : ""}`}>{formatIdr(data.totalLiabilities)}</td>
                    </tr>
                    <tr className="bg-[#f1f5f9] font-semibold">
                      <td colSpan={3}>{t.reports.equityHeading}</td>
                    </tr>
                    {data.equityLines.map((l) => (
                      <tr key={l.accountId}>
                        <td className="font-mono-num text-[#1e3a8a] w-24">{renderCode(l)}</td>
                        <td>{language === "zh" ? l.nameZh : l.nameId}</td>
                        <td className={`text-right font-mono-num ${l.amount < 0 ? "text-[#b91c1c]" : ""}`}>{formatIdr(l.amount)}</td>
                      </tr>
                    ))}
                    <tr>
                      <td className="font-mono-num text-[#1e3a8a]">313</td>
                      <td>{t.reports.currentProfitRow}</td>
                      <td className={`text-right font-mono-num font-medium ${data.currentPeriodNetProfit < 0 ? "text-[#b91c1c]" : "text-[#0f766e]"}`}>
                        {formatIdr(data.currentPeriodNetProfit)}
                      </td>
                    </tr>
                    <tr className="bg-[#eff6ff] font-semibold">
                      <td colSpan={2}>{t.reports.totalLAndE}</td>
                      <td className={`text-right font-mono-num ${data.totalLiabilitiesAndEquity < 0 ? "text-[#b91c1c]" : ""}`}>
                        {formatIdr(data.totalLiabilitiesAndEquity)}
                      </td>
                    </tr>
                  </tbody>
                </table>
              </div>
            </div>
          </div>
        )}
      </div>
    </WorkspaceShell>
  );
}
