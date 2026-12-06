"use client";

import React, { useEffect, useMemo, useState } from "react";
import Link from "next/link";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { ReportExportToolbar } from "@/components/reports/ReportExportToolbar";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { ForbiddenView } from "@/components/ui/ForbiddenView";
import { apiFetch } from "@/lib/api";
import { formatIdr } from "@/lib/format";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { Worksheet10ReportDto } from "@/types/accounting";

export default function Worksheet10Page() {
  const { user, activeCompany, activeCompanyId, fiscalYear, language } = useWorkspace();
  const t = getDictionary(language);
  const isClientInput = user?.originType === "ExternalClient" && activeCompany?.effectiveRole === "ClientInput";

  const [fromMonth, setFromMonth] = useState(1);
  const [toMonth, setToMonth] = useState(12);
  const [hideZero, setHideZero] = useState(true);
  const [loaded, setLoaded] = useState<{ key: string; data: Worksheet10ReportDto } | null>(null);
  const [errorState, setErrorState] = useState<{ key: string; msg: string } | null>(null);

  const tm = Math.max(fromMonth, toMonth);
  const queryKey = activeCompanyId ? `${activeCompanyId}:${fiscalYear}:${fromMonth}:${tm}` : "";
  const data = loaded?.key === queryKey ? loaded.data : null;
  const error = errorState?.key === queryKey ? errorState.msg : "";

  useEffect(() => {
    if (!activeCompanyId) return;
    let active = true;
    apiFetch<Worksheet10ReportDto>(
      `/reports/worksheet-10col?year=${fiscalYear}&fromMonth=${fromMonth}&toMonth=${tm}`,
      { companyId: activeCompanyId }
    )
      .then((res) => {
        if (active) {
          setLoaded({ key: queryKey, data: res });
          setErrorState(null);
        }
      })
      .catch((err) => active && setErrorState({ key: queryKey, msg: err instanceof Error ? err.message : "Error" }));
    return () => {
      active = false;
    };
  }, [activeCompanyId, fiscalYear, fromMonth, tm, queryKey]);

  const rows = useMemo(() => {
    if (!data) return [];
    if (!hideZero) return data.rows;
    return data.rows.filter(
      (r) =>
        r.openingDebit !== 0 ||
        r.openingCredit !== 0 ||
        r.mutationDebit !== 0 ||
        r.mutationCredit !== 0 ||
        r.endingDebit !== 0 ||
        r.endingCredit !== 0
    );
  }, [data, hideZero]);

  const fmtCell = (val: number) => (val === 0 ? "-" : formatIdr(val));

  if (isClientInput) return <ForbiddenView language={language} />;

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-lg font-semibold text-[#0f172a]">{t.reports.ws10Title}</h1>
            <p className="text-xs text-[#475569] mt-0.5">{t.reports.ws10Desc}</p>
          </div>
          {activeCompanyId && (
            <div data-tour="ws10-export">
              <ReportExportToolbar
                companyId={activeCompanyId}
                companyCode={activeCompany?.code}
                reportType="worksheet-10col"
                year={fiscalYear}
                fromMonth={fromMonth}
                toMonth={Math.max(fromMonth, toMonth)}
                hideZero={hideZero}
                language={language}
              />
            </div>
          )}
        </div>

        <div data-tour="ws10-filters" className="bg-white border border-[#e2e8f0] rounded-md p-3 flex flex-wrap items-center gap-4 text-xs">
          <label className="flex items-center gap-1.5">
            <span>{t.reports.fromMonth}:</span>
            <select value={fromMonth} onChange={(e) => setFromMonth(Number(e.target.value))} className="h-8 px-2 border border-[#cbd5e1] rounded-md bg-white">
              {t.periods.months.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}
            </select>
          </label>
          <label className="flex items-center gap-1.5">
            <span>{t.reports.toMonth}:</span>
            <select value={toMonth} onChange={(e) => setToMonth(Number(e.target.value))} className="h-8 px-2 border border-[#cbd5e1] rounded-md bg-white">
              {t.periods.months.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}
            </select>
          </label>
          <label className="inline-flex items-center gap-2 cursor-pointer">
            <input type="checkbox" checked={hideZero} onChange={(e) => setHideZero(e.target.checked)} className="accent-[#1e3a8a]" />
            <span>{t.reports.hideZeroRows}</span>
          </label>
        </div>

        {error && <AlertBanner tone="error">{error}</AlertBanner>}
        {data?.isFrozenSnapshot && <AlertBanner tone="info">{t.auditUx.frozenSnapshotNotice}</AlertBanner>}
        {!data && !error && (
          <div className="bg-white border border-[#e2e8f0] rounded-md p-6 text-center text-xs text-[#475569]">{t.common.loading}</div>
        )}

        {data && (
          <div data-tour="ws10-table" tabIndex={0} role="region" aria-label={t.reports.ws10Title} className="table-wrapper">
            <table className="fin-table min-w-[1180px]">
              <thead>
                <tr>
                  <th rowSpan={2} scope="col" className="sticky-col bg-[#f1f5f9]">{t.coa.code}</th>
                  <th rowSpan={2} scope="col">{language === "zh" ? t.coa.nameZh : t.coa.nameId}</th>
                  <th colSpan={2} className="text-center border-l border-[#cbd5e1]">{t.reports.openingBal}</th>
                  <th colSpan={2} className="text-center border-l border-[#cbd5e1]">{t.reports.mutCol}</th>
                  <th colSpan={2} className="text-center border-l border-[#cbd5e1]">{t.reports.endCol}</th>
                  <th colSpan={2} className="text-center border-l border-[#cbd5e1]">{t.reports.isCol}</th>
                  <th colSpan={2} className="text-center border-l border-[#cbd5e1]">{t.reports.bsCol}</th>
                </tr>
                <tr>
                  <th scope="col" className="text-right border-l border-[#cbd5e1]">{t.polish.debitShort}</th>
                  <th scope="col" className="text-right">{t.polish.creditShort}</th>
                  <th scope="col" className="text-right border-l border-[#cbd5e1]">{t.polish.debitShort}</th>
                  <th scope="col" className="text-right">{t.polish.creditShort}</th>
                  <th scope="col" className="text-right border-l border-[#cbd5e1]">{t.polish.debitShort}</th>
                  <th scope="col" className="text-right">{t.polish.creditShort}</th>
                  <th scope="col" className="text-right border-l border-[#cbd5e1]">{t.polish.debitShort}</th>
                  <th scope="col" className="text-right">{t.polish.creditShort}</th>
                  <th scope="col" className="text-right border-l border-[#cbd5e1]">{t.polish.debitShort}</th>
                  <th scope="col" className="text-right">{t.polish.creditShort}</th>
                </tr>
              </thead>
              <tbody>
                {rows.length === 0 && (
                  <tr><td colSpan={12} className="text-center py-6 text-[#475569]">{t.polish.noReportData}</td></tr>
                )}
                {rows.map((r) => (
                  <tr key={r.accountId}>
                    <td className="sticky-col bg-white font-mono-num font-semibold text-[#1e3a8a]">
                      {r.accountId === "00000000-0000-0000-0000-000000000000" ? (
                        r.accountCode
                      ) : (
                        <Link
                          href={`/general-ledger?accountId=${encodeURIComponent(r.accountId)}&fromMonth=${fromMonth}&toMonth=${tm}`}
                          title={t.auditUx.viewLedgerLink}
                          className="hover:underline"
                        >
                          {r.accountCode}
                        </Link>
                      )}
                    </td>
                    <td className="whitespace-nowrap">{language === "zh" ? r.nameZh : r.nameId}</td>
                    <td className="text-right font-mono-num border-l border-[#e2e8f0]">{fmtCell(r.openingDebit)}</td>
                    <td className="text-right font-mono-num">{fmtCell(r.openingCredit)}</td>
                    <td className="text-right font-mono-num border-l border-[#e2e8f0]">{fmtCell(r.mutationDebit)}</td>
                    <td className="text-right font-mono-num">{fmtCell(r.mutationCredit)}</td>
                    <td className="text-right font-mono-num border-l border-[#e2e8f0]">{fmtCell(r.endingDebit)}</td>
                    <td className="text-right font-mono-num">{fmtCell(r.endingCredit)}</td>
                    <td className="text-right font-mono-num border-l border-[#e2e8f0]">{fmtCell(r.incomeDebit)}</td>
                    <td className="text-right font-mono-num">{fmtCell(r.incomeCredit)}</td>
                    <td className="text-right font-mono-num border-l border-[#e2e8f0]">{fmtCell(r.balanceDebit)}</td>
                    <td className="text-right font-mono-num">{fmtCell(r.balanceCredit)}</td>
                  </tr>
                ))}
                <tr className="bg-[#f8fafc] font-semibold">
                  <td colSpan={2}>{t.reports.subtotal}</td>
                  <td className="text-right font-mono-num border-l border-[#cbd5e1]">{formatIdr(data.totalOpeningDebit)}</td>
                  <td className="text-right font-mono-num">{formatIdr(data.totalOpeningCredit)}</td>
                  <td className="text-right font-mono-num border-l border-[#cbd5e1]">{formatIdr(data.totalMutationDebit)}</td>
                  <td className="text-right font-mono-num">{formatIdr(data.totalMutationCredit)}</td>
                  <td className="text-right font-mono-num border-l border-[#cbd5e1]">{formatIdr(data.totalEndingDebit)}</td>
                  <td className="text-right font-mono-num">{formatIdr(data.totalEndingCredit)}</td>
                  <td className="text-right font-mono-num border-l border-[#cbd5e1]">{formatIdr(data.subtotalIncomeDebit)}</td>
                  <td className="text-right font-mono-num">{formatIdr(data.subtotalIncomeCredit)}</td>
                  <td className="text-right font-mono-num border-l border-[#cbd5e1]">{formatIdr(data.subtotalBalanceDebit)}</td>
                  <td className="text-right font-mono-num">{formatIdr(data.subtotalBalanceCredit)}</td>
                </tr>
                <tr className="bg-[#eff6ff] font-semibold">
                  <td colSpan={8}>{t.reports.netResultLabel}</td>
                  <td className="text-right font-mono-num border-l border-[#cbd5e1] text-[#0f766e]">
                    {data.netProfitOrLoss >= 0 ? formatIdr(data.netProfitOrLoss) : "-"}
                  </td>
                  <td className="text-right font-mono-num text-[#b91c1c]">
                    {data.netProfitOrLoss < 0 ? formatIdr(Math.abs(data.netProfitOrLoss)) : "-"}
                  </td>
                  <td className="text-right font-mono-num border-l border-[#cbd5e1] text-[#b91c1c]">
                    {data.netProfitOrLoss < 0 ? formatIdr(Math.abs(data.netProfitOrLoss)) : "-"}
                  </td>
                  <td className="text-right font-mono-num text-[#0f766e]">
                    {data.netProfitOrLoss >= 0 ? formatIdr(data.netProfitOrLoss) : "-"}
                  </td>
                </tr>
                <tr className="bg-[#f1f5f9] font-semibold">
                  <td colSpan={8}>{t.reports.finalBalancedTotal}</td>
                  <td className="text-right font-mono-num border-l border-[#cbd5e1]">{formatIdr(data.finalIncomeDebit)}</td>
                  <td className="text-right font-mono-num">{formatIdr(data.finalIncomeCredit)}</td>
                  <td className="text-right font-mono-num border-l border-[#cbd5e1]">{formatIdr(data.finalBalanceDebit)}</td>
                  <td className="text-right font-mono-num">{formatIdr(data.finalBalanceCredit)}</td>
                </tr>
              </tbody>
            </table>
          </div>
        )}
      </div>
    </WorkspaceShell>
  );
}
