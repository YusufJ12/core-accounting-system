"use client";

import React from "react";
import { formatIdr } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type { CorporateTaxComputationDto, Language } from "@/types/accounting";

export interface LiveTaxPreview {
  totalPos: number;
  totalNeg: number;
  fiscalNetIncome: number;
  totalLossCompensated: number;
  pkpRounded: number;
  corporateTaxPayable: number;
  umkmFinalTaxEstimate: number;
  totalTaxCredits: number;
  underOrOverPaymentAmount: number;
  settlementStatus: string;
  estimatedNextYearMonthlyPph25: number;
}

export function TaxTopSummaryCards({
  data,
  live,
  hasUnsaved,
  language,
}: {
  data: CorporateTaxComputationDto;
  live: LiveTaxPreview;
  hasUnsaved: boolean;
  language: Language;
}) {
  const t = getDictionary(language);
  const taxDue = data.appliedRegime === "UmkmFinalPp55" ? live.umkmFinalTaxEstimate : live.corporateTaxPayable;
  const statusLabel =
    t.taxWorksheets.statuses[live.settlementStatus as keyof typeof t.taxWorksheets.statuses] ?? live.settlementStatus;

  return (
    <div className="space-y-2">
      {hasUnsaved && (
        <div className="inline-flex items-center px-2.5 py-1 rounded border border-amber-300 bg-amber-50 text-amber-800 text-[11px] font-medium">
          {t.masterUx.taxUnsavedBadge}
        </div>
      )}
      <div className="grid grid-cols-2 lg:grid-cols-4 gap-3 text-xs">
        <div className="bg-white border border-[#e2e8f0] rounded-md p-3">
          <div className="text-[#475569]">{t.taxWorksheets.commercialTurnover}</div>
          <div className="text-base font-mono-num font-semibold text-[#0f172a] mt-0.5">{formatIdr(data.commercialTurnover)}</div>
          <div className="text-[11px] text-[#475569]">{t.regimes[data.appliedRegime]}</div>
        </div>
        <div className="bg-white border border-[#e2e8f0] rounded-md p-3">
          <div className="text-[#475569]">{t.taxWorksheets.fiscalIncome}</div>
          <div className={`text-base font-mono-num font-semibold mt-0.5 ${live.fiscalNetIncome < 0 ? "text-[#b91c1c]" : "text-[#0f172a]"}`}>
            {formatIdr(live.fiscalNetIncome)}
          </div>
          <div className="text-[11px] text-[#475569]">{t.taxWorksheets.pkpRounded}: {formatIdr(live.pkpRounded)}</div>
        </div>
        <div className="bg-white border border-[#e2e8f0] rounded-md p-3">
          <div className="text-[#475569]">{t.taxWorksheets.taxPayable}</div>
          <div className="text-base font-mono-num font-semibold text-[#1e3a8a] mt-0.5">{formatIdr(taxDue)}</div>
          <div className="text-[11px] text-[#475569]">{data.appliedRegulationRef}</div>
        </div>
        <div className="bg-white border border-[#e2e8f0] rounded-md p-3">
          <div className="text-[#475569]">{t.taxWorksheets.settlement}</div>
          <div className={`text-base font-mono-num font-semibold mt-0.5 ${live.underOrOverPaymentAmount > 0 ? "text-[#b91c1c]" : "text-[#0f766e]"}`}>
            {formatIdr(live.underOrOverPaymentAmount)}
          </div>
          <div className="text-[11px] text-[#475569]">{statusLabel}</div>
        </div>
      </div>
    </div>
  );
}

export function TaxIndukWaterfallTable({
  data,
  live,
  language,
}: {
  data: CorporateTaxComputationDto;
  live: LiveTaxPreview;
  language: Language;
}) {
  const t = getDictionary(language);
  const taxDue = data.appliedRegime === "UmkmFinalPp55" ? live.umkmFinalTaxEstimate : live.corporateTaxPayable;
  const statusLabel =
    t.taxWorksheets.statuses[live.settlementStatus as keyof typeof t.taxWorksheets.statuses] ?? live.settlementStatus;

  return (
    <div className="border border-[#e2e8f0] rounded-md overflow-hidden bg-[#f8fafc] text-xs">
      <div className="px-3 py-2 bg-[#f1f5f9] border-b border-[#e2e8f0] font-semibold text-[#0f172a]">
        {t.masterUx.sptSummaryTitle}
      </div>
      <div className="divide-y divide-[#e2e8f0]">
        <div className="flex justify-between px-3 py-1.5">
          <span className="text-[#334155]">{t.masterUx.comProfitLabel}</span>
          <span className="font-mono-num font-medium">{formatIdr(data.commercialProfitBeforeTax)}</span>
        </div>
        <div className="flex justify-between px-3 py-1.5">
          <span className="text-[#334155]">{t.masterUx.totalPosLabel}</span>
          <span className="font-mono-num text-[#b91c1c]">{formatIdr(live.totalPos)}</span>
        </div>
        <div className="flex justify-between px-3 py-1.5">
          <span className="text-[#334155]">{t.masterUx.totalNegLabel}</span>
          <span className="font-mono-num text-[#0f766e]">{formatIdr(live.totalNeg)}</span>
        </div>
        <div className="flex justify-between px-3 py-1.5 bg-white font-semibold">
          <span className="text-[#0f172a]">{t.taxWorksheets.fiscalIncome}</span>
          <span className="font-mono-num">{formatIdr(live.fiscalNetIncome)}</span>
        </div>
        {live.totalLossCompensated > 0 && (
          <div className="flex justify-between px-3 py-1.5">
            <span className="text-[#334155]">{t.masterUx.lossCompLabel}</span>
            <span className="font-mono-num text-[#0f766e]">{formatIdr(live.totalLossCompensated)}</span>
          </div>
        )}
        <div className="flex justify-between px-3 py-1.5">
          <span className="text-[#334155]">{t.taxWorksheets.pkpRounded}</span>
          <span className="font-mono-num font-medium">{formatIdr(live.pkpRounded)}</span>
        </div>
        <div className="flex justify-between px-3 py-1.5">
          <span className="text-[#334155]">
            {t.taxWorksheets.taxPayable} ({data.appliedRegime === "UmkmFinalPp55" ? "0,5%" : `${data.facilityRatePercent.toFixed(0)}% / ${data.standardRatePercent.toFixed(0)}%`})
          </span>
          <span className="font-mono-num font-semibold text-[#1e3a8a]">{formatIdr(taxDue)}</span>
        </div>
        <div className="flex justify-between px-3 py-1.5">
          <span className="text-[#334155]">{t.masterUx.totalCreditsLabel}</span>
          <span className="font-mono-num text-[#0f766e]">{formatIdr(live.totalTaxCredits)}</span>
        </div>
        <div className="flex justify-between px-3 py-2 bg-[#eff6ff] font-semibold">
          <span className="text-[#0f172a]">{t.taxWorksheets.settlement} ({statusLabel})</span>
          <span className={`font-mono-num ${live.underOrOverPaymentAmount > 0 ? "text-[#b91c1c]" : "text-[#0f766e]"}`}>
            {formatIdr(live.underOrOverPaymentAmount)}
          </span>
        </div>
      </div>
    </div>
  );
}
