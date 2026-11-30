"use client";

import React from "react";
import { formatIdr } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type { Language, RolloverPreviewDto } from "@/types/accounting";

interface Props {
  targetYear: number;
  yearOptions: number[];
  rollover: RolloverPreviewDto | null;
  language: Language;
  onChangeYear: (y: number) => void;
}

export function OpeningRolloverPanel({ targetYear, yearOptions, rollover, language, onChangeYear }: Props) {
  const t = getDictionary(language);

  return (
    <div className="space-y-3">
      <div className="bg-white border border-[#e2e8f0] rounded-md p-3 flex flex-wrap items-center justify-between gap-3 text-xs">
        <div className="flex items-center gap-2">
          <label htmlFor="rollover-year" className="font-medium text-[#334155]">
            {t.openingBalances.targetYear}:
          </label>
          <select
            id="rollover-year"
            value={targetYear}
            onChange={(e) => onChangeYear(Number(e.target.value))}
            className="h-8 px-2 border border-[#cbd5e1] rounded-md font-mono-num bg-white"
          >
            {yearOptions.map((y) => (
              <option key={y} value={y}>{y}</option>
            ))}
          </select>
        </div>
        {rollover && (
          <div className="flex flex-wrap items-center gap-4">
            <div>
              <span className="text-[#475569] mr-1">{t.openingBalances.priorProfit}:</span>
              <span className={`font-mono-num font-semibold ${rollover.priorYearsNetProfit < 0 ? "text-[#b91c1c]" : "text-[#0f766e]"}`}>
                {formatIdr(rollover.priorYearsNetProfit)}
              </span>
            </div>
            <div>
              <span className="text-[#475569] mr-1">{t.openingBalances.retainedCode}:</span>
              <span className="font-mono-num font-semibold text-[#1e3a8a]">
                {rollover.retainedEarningsAccountCode ?? "-"}
              </span>
            </div>
          </div>
        )}
      </div>

      {rollover && rollover.rows.length === 0 ? (
        <div className="bg-white border border-[#e2e8f0] rounded-md p-6 text-center text-xs text-[#475569]">
          {t.openingBalances.emptyRollover}
        </div>
      ) : (
        rollover && (
          <div className="table-wrapper">
            <table className="fin-table">
              <thead>
                <tr>
                  <th scope="col">{t.coa.code}</th>
                  <th scope="col">{t.coa.nameId}</th>
                  <th scope="col" className="text-right">{t.journals.debit}</th>
                  <th scope="col" className="text-right">{t.journals.credit}</th>
                </tr>
              </thead>
              <tbody>
                {rollover.rows.map((r) => (
                  <tr key={r.accountId} className={r.isRetainedEarningsRollover ? "bg-[#eff6ff]" : undefined}>
                    <td className="font-mono-num font-semibold text-[#1e3a8a]">{r.accountCode}</td>
                    <td>
                      <span className="font-medium text-[#0f172a]">{language === "zh" ? r.nameZh : r.nameId}</span>
                      {r.isRetainedEarningsRollover && (
                        <span className="ml-2 px-1.5 py-0.5 rounded bg-white border border-[#bfdbfe] text-[10px] font-semibold text-[#1e3a8a]">
                          {t.openingBalances.autoTag}
                        </span>
                      )}
                    </td>
                    <td className="text-right font-mono-num">{r.endingDebit > 0 ? formatIdr(r.endingDebit) : "-"}</td>
                    <td className="text-right font-mono-num">{r.endingCredit > 0 ? formatIdr(r.endingCredit) : "-"}</td>
                  </tr>
                ))}
                <tr className="bg-[#f1f5f9] font-semibold">
                  <td colSpan={2}>{t.openingBalances.totalDebit} / {t.openingBalances.totalCredit}</td>
                  <td className="text-right font-mono-num">{formatIdr(rollover.totalDebit)}</td>
                  <td className="text-right font-mono-num">{formatIdr(rollover.totalCredit)}</td>
                </tr>
              </tbody>
            </table>
          </div>
        )
      )}
    </div>
  );
}
