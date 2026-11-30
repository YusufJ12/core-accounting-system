"use client";

import React from "react";
import Link from "next/link";
import { formatIdr } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type { IncomeStatement12MonthDto, Language } from "@/types/accounting";

interface Props {
  matrixData: IncomeStatement12MonthDto;
  language: Language;
}

export function IncomeStatement12mTable({ matrixData, language }: Props) {
  const t = getDictionary(language);
  const visibleRows = matrixData.rows.filter((r) => r.months.some((v) => v !== 0));
  const otherMonths = matrixData.monthlyOtherNetTotals ?? Array<number>(12).fill(0);
  const otherAnnual = matrixData.annualOtherNet ?? 0;
  const showOtherRow = otherAnnual !== 0 || otherMonths.some((v) => v !== 0);

  const renderSummaryRow = (label: string, values: number[], annual: number, accent = false) => (
    <tr className={accent ? "bg-[#eff6ff] font-semibold" : "bg-[#f8fafc] font-semibold"}>
      <td colSpan={2}>{label}</td>
      {values.map((val, idx) => (
        <td
          key={idx}
          className={`text-right font-mono-num ${
            val < 0 ? "text-[#b91c1c]" : accent ? "text-[#0f766e]" : ""
          }`}
        >
          {val === 0 ? "-" : formatIdr(val)}
        </td>
      ))}
      <td
        className={`text-right font-mono-num ${
          annual < 0 ? "text-[#b91c1c]" : accent ? "text-[#0f766e]" : ""
        }`}
      >
        {formatIdr(annual)}
      </td>
    </tr>
  );

  return (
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
          {visibleRows.map((r) => (
            <tr key={r.accountId}>
              <td className="sticky-col bg-white font-mono-num font-semibold text-[#1e3a8a]">
                <Link
                  href={`/general-ledger?accountId=${encodeURIComponent(r.accountId)}&fromMonth=1&toMonth=12`}
                  title={t.auditUx.viewLedgerLink}
                  className="hover:underline"
                >
                  {r.accountCode}
                </Link>
              </td>
              <td className="whitespace-nowrap">{language === "zh" ? r.nameZh : r.nameId}</td>
              {r.months.map((val, idx) => (
                <td key={idx} className={`text-right font-mono-num ${val < 0 ? "text-[#b91c1c]" : ""}`}>
                  {val === 0 ? "-" : formatIdr(val)}
                </td>
              ))}
              <td className={`text-right font-mono-num font-semibold ${r.annualTotal < 0 ? "text-[#b91c1c]" : ""}`}>
                {formatIdr(r.annualTotal)}
              </td>
            </tr>
          ))}
          {renderSummaryRow(t.reports.secRevenue, matrixData.monthlyRevenueTotals, matrixData.annualRevenue)}
          {renderSummaryRow(t.reports.secCogs, matrixData.monthlyCogsTotals, matrixData.annualCogs)}
          {renderSummaryRow(t.reports.secOpEx, matrixData.monthlyExpenseTotals, matrixData.annualExpense)}
          {showOtherRow && renderSummaryRow(t.auditUx.matrixOtherNetLabel, otherMonths, otherAnnual)}
          {renderSummaryRow(t.reports.netProfit, matrixData.monthlyNetProfitTotals, matrixData.annualNetProfit, true)}
        </tbody>
      </table>
    </div>
  );
}
