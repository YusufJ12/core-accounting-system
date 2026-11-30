"use client";

import React, { useEffect, useId, useMemo, useState } from "react";
import Link from "next/link";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { apiFetch } from "@/lib/api";
import { formatIdr } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type { FirmCompanyMonitorRowDto, FirmDashboardDto, Language } from "@/types/accounting";

interface Props {
  year: number;
  language: Language;
  activeCompanyId: string | null;
  onSelectCompany: (companyId: string) => void;
}

type SortCol = "code" | "name" | "accountsCount" | "postedJournalsCount" | "pendingReviewCount" | "ytdRevenue" | "ytdNetProfit";
type SortDir = "ascending" | "descending";

const TEXT_COLLATOR = new Intl.Collator(undefined, { numeric: true, sensitivity: "base" });

export function FirmMonitorPanel({ year, language, activeCompanyId, onSelectCompany }: Props) {
  const t = getDictionary(language);
  const sortHintId = useId();
  const [loaded, setLoaded] = useState<{ year: number; data: FirmDashboardDto } | null>(null);
  const [errorState, setErrorState] = useState<{ year: number; msg: string } | null>(null);
  const [sortCol, setSortCol] = useState<SortCol | null>(null);
  const [sortDir, setSortDir] = useState<SortDir>("ascending");
  const [sortAnnouncement, setSortAnnouncement] = useState("");

  const dashboard = loaded?.year === year ? loaded.data : null;
  const error = errorState?.year === year ? errorState.msg : "";

  useEffect(() => {
    let active = true;
    apiFetch<FirmDashboardDto>(`/firm-dashboard?year=${year}`)
      .then((data) => {
        if (active) {
          setLoaded({ year, data });
          setErrorState(null);
        }
      })
      .catch((err) => active && setErrorState({ year, msg: err instanceof Error ? err.message : "Error" }));
    return () => { active = false; };
  }, [year]);

  const sortedCompanies = useMemo(() => {
    const list = dashboard?.companies ?? [];
    if (!sortCol) return list;
    const factor = sortDir === "ascending" ? 1 : -1;
    const displayName = (c: FirmCompanyMonitorRowDto) => (language === "zh" && c.nameZh ? c.nameZh : c.name);
    return [...list].sort((a, b) => {
      if (sortCol === "code") return factor * TEXT_COLLATOR.compare(a.code, b.code);
      if (sortCol === "name") return factor * TEXT_COLLATOR.compare(displayName(a), displayName(b));
      return factor * (a[sortCol] - b[sortCol]);
    });
  }, [dashboard, sortCol, sortDir, language]);

  const handleSort = (col: SortCol, label: string) => {
    const nextDir: SortDir = sortCol === col && sortDir === "ascending" ? "descending" : "ascending";
    setSortCol(col);
    setSortDir(nextDir);
    setSortAnnouncement(`${label}, ${nextDir}, ${sortedCompanies.length}`);
  };

  if (error) return <AlertBanner tone="error">{error}</AlertBanner>;
  if (!dashboard) {
    return (
      <div className="bg-white border border-[#e2e8f0] rounded-md p-6 text-center text-xs text-[#475569]">
        {t.common.loading}
      </div>
    );
  }

  const sortHeader = (col: SortCol, label: string, rightAlign = false) => (
    <th scope="col" aria-sort={sortCol === col ? sortDir : undefined}>
      <button
        type="button"
        className="sort-btn"
        data-align={rightAlign ? "right" : undefined}
        aria-describedby={sortHintId}
        onClick={() => handleSort(col, label)}
      >
        <span>{label}</span>
        <span className="sort-indicator" aria-hidden="true" />
      </button>
    </th>
  );

  return (
    <section className="space-y-3" aria-labelledby="firm-monitor-heading">
      <span id={sortHintId} className="visually-hidden">{t.polish.sortableDesc}</span>
      <div className="flex items-center justify-between">
        <h2 id="firm-monitor-heading" className="text-sm font-semibold text-[#0f172a]">
          {t.firmDashboard.title} ({dashboard.year})
        </h2>
      </div>

      <div className="grid grid-cols-2 lg:grid-cols-4 gap-3 text-xs">
        <div className="bg-white border border-[#e2e8f0] rounded-md p-3">
          <div className="text-[#475569]">{t.firmDashboard.totalClients}</div>
          <div className="text-base font-mono-num font-semibold text-[#0f172a] mt-0.5">{dashboard.totalCompanies}</div>
        </div>
        <div className="bg-white border border-[#e2e8f0] rounded-md p-3">
          <div className="text-[#475569]">{t.firmDashboard.pendingReviews}</div>
          <div className="text-base font-mono-num font-semibold text-[#b91c1c] mt-0.5">{dashboard.totalPendingReviews}</div>
        </div>
        <div className="bg-white border border-[#e2e8f0] rounded-md p-3">
          <div className="text-[#475569]">{t.firmDashboard.activeOrLocked}</div>
          <div className="text-base font-mono-num font-semibold text-[#0f766e] mt-0.5">{dashboard.companiesReadyOrLocked}</div>
        </div>
        <div className="bg-white border border-[#e2e8f0] rounded-md p-3">
          <div className="text-[#475569]">{t.firmDashboard.missingCoa}</div>
          <div className="text-base font-mono-num font-semibold text-[#334155] mt-0.5">{dashboard.companiesMissingCoa}</div>
        </div>
      </div>

      <div role="status" className="visually-hidden">{sortAnnouncement}</div>

      <div tabIndex={0} role="region" aria-labelledby="firm-monitor-table-cap" className="table-wrapper">
        <table className="fin-table [&_th]:px-1.5 [&_td]:px-1.5 [&_.sort-btn]:px-1.5 [&_.sort-btn]:text-[11px] [&_thead_th]:whitespace-normal text-[11px]">
          <caption id="firm-monitor-table-cap" className="sr-only">{t.firmDashboard.title}</caption>
          <thead>
            <tr>
              {sortHeader("code", t.companies.code)}
              {sortHeader("name", t.companies.name)}
              {sortHeader("accountsCount", t.firmDashboard.accountsCount, true)}
              {sortHeader("postedJournalsCount", t.firmDashboard.postedCount, true)}
              {sortHeader("pendingReviewCount", t.journals.statuses.PendingReview, true)}
              {sortHeader("ytdRevenue", t.firmDashboard.ytdRev, true)}
              {sortHeader("ytdNetProfit", t.firmDashboard.ytdProfit, true)}
              <th scope="col">{t.firmDashboard.health}</th>
              <th scope="col">{t.periods.action}</th>
            </tr>
          </thead>
          <tbody>
            {sortedCompanies.map((c) => {
              const statusLabel =
                t.firmDashboard.statuses[c.healthStatus as keyof typeof t.firmDashboard.statuses] ?? c.healthStatus;
              return (
                <tr key={c.companyId} className={c.companyId === activeCompanyId ? "bg-[#eff6ff]" : undefined}>
                  <td className="font-mono-num font-semibold text-[#1e3a8a]">{c.code}</td>
                  <td>
                    <div className="font-medium text-[#0f172a]">{language === "zh" && c.nameZh ? c.nameZh : c.name}</div>
                    <div className="text-[11px] text-[#475569]">{t.industries[c.industryType]}</div>
                  </td>
                  <td className="text-right font-mono-num">{c.accountsCount}</td>
                  <td className="text-right font-mono-num">{c.postedJournalsCount}</td>
                  <td className="text-right font-mono-num font-semibold">
                    <span className={c.pendingReviewCount > 0 ? "text-[#b91c1c]" : "text-[#475569]"}>
                      {c.pendingReviewCount}
                    </span>
                  </td>
                  <td className="text-right font-mono-num">{formatIdr(c.ytdRevenue)}</td>
                  <td className={`text-right font-mono-num font-medium ${c.ytdNetProfit < 0 ? "text-[#b91c1c]" : "text-[#0f766e]"}`}>
                    {formatIdr(c.ytdNetProfit)}
                  </td>
                  <td>
                    <span
                      className={`px-2 py-0.5 rounded text-[11px] font-medium border ${
                        c.healthStatus === "NeedsReview"
                          ? "bg-amber-50 text-amber-900 border-amber-200"
                          : c.healthStatus === "EmptyCoa"
                          ? "bg-red-50 text-[#b91c1c] border-red-200"
                          : "bg-teal-50 text-[#0f766e] border-teal-200"
                      }`}
                    >
                      {statusLabel}
                    </span>
                  </td>
                  <td>
                    <div className="flex items-center gap-1.5">
                      <button
                        type="button"
                        onClick={() => onSelectCompany(c.companyId)}
                        className="px-2 py-1 rounded text-[11px] font-semibold border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9]"
                      >
                        {c.companyId === activeCompanyId ? t.companies.activeMode : t.companies.selectAction}
                      </button>
                      {c.pendingReviewCount > 0 && (
                        <Link
                          href="/journals?status=PendingReview"
                          onClick={() => onSelectCompany(c.companyId)}
                          className="px-2 py-1 rounded text-[11px] font-semibold bg-[#1e3a8a] text-white"
                        >
                          {t.polish.reviewBtn}
                        </Link>
                      )}
                    </div>
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>
    </section>
  );
}
