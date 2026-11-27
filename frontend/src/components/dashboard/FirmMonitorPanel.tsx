"use client";

import React, { useEffect, useId, useRef, useState } from "react";
import Link from "next/link";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { apiFetch } from "@/lib/api";
import { formatIdr } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type { FirmDashboardDto, Language } from "@/types/accounting";

interface Props {
  year: number;
  language: Language;
  activeCompanyId: string | null;
  onSelectCompany: (companyId: string) => void;
}

export function FirmMonitorPanel({ year, language, activeCompanyId, onSelectCompany }: Props) {
  const t = getDictionary(language);
  const tableId = useId();
  const tableRef = useRef<HTMLTableElement>(null);
  const statusRef = useRef<HTMLDivElement>(null);
  const [dashboard, setDashboard] = useState<FirmDashboardDto | null>(null);
  const [error, setError] = useState("");

  useEffect(() => {
    let active = true;
    apiFetch<FirmDashboardDto>(`/firm-dashboard?year=${year}`)
      .then((data) => {
        if (active) {
          setDashboard(data);
          setError("");
        }
      })
      .catch((err) => active && setError(err instanceof Error ? err.message : "Error"));
    return () => {
      active = false;
    };
  }, [year]);

  useEffect(() => {
    const table = tableRef.current;
    if (!table || !dashboard) return;

    const collator = new Intl.Collator(undefined, { numeric: true, sensitivity: "base" });
    const sortBy = (button: HTMLElement) => {
      const th = button.closest("th");
      const theadRow = table.tHead?.rows[0];
      const tbody = table.tBodies[0];
      if (!th || !theadRow || !tbody) return;

      const direction = th.getAttribute("aria-sort") === "ascending" ? "descending" : "ascending";
      for (const header of Array.from(theadRow.cells)) header.removeAttribute("aria-sort");
      th.setAttribute("aria-sort", direction);

      const index = th.cellIndex;
      const type = th.dataset.type ?? "text";
      const factor = direction === "ascending" ? 1 : -1;
      const rows = Array.from(tbody.rows);

      const getVal = (row: HTMLTableRowElement) => {
        const cell = row.cells[index];
        return cell?.dataset.value ?? cell?.textContent?.trim() ?? "";
      };

      rows.sort((a, b) => {
        const va = getVal(a);
        const vb = getVal(b);
        return factor * (type === "number" ? Number(va) - Number(vb) : collator.compare(va, vb));
      });

      const moveContainer = tbody as HTMLTableSectionElement & {
        moveBefore?: (node: Node, child: Node | null) => void;
      };
      for (const row of rows) {
        if (typeof moveContainer.moveBefore === "function") moveContainer.moveBefore(row, null);
        else tbody.appendChild(row);
      }

      if (statusRef.current) {
        statusRef.current.textContent = `${button.textContent?.trim() ?? ""}, ${direction}, ${rows.length}`;
      }
    };

    const onCommand = (e: Event) => {
      const ce = e as Event & { command?: string; source?: HTMLElement };
      if (ce.command === "--sort" && ce.source) sortBy(ce.source);
    };
    table.addEventListener("command", onCommand);

    const fallbackHandlers: Array<{ btn: Element; fn: () => void }> = [];
    if (!("commandForElement" in HTMLButtonElement.prototype)) {
      for (const btn of Array.from(table.tHead?.querySelectorAll('button[command="--sort"]') ?? [])) {
        const fn = () => sortBy(btn as HTMLElement);
        btn.addEventListener("click", fn);
        fallbackHandlers.push({ btn, fn });
      }
    }

    return () => {
      table.removeEventListener("command", onCommand);
      for (const h of fallbackHandlers) h.btn.removeEventListener("click", h.fn);
    };
  }, [dashboard]);

  if (error) {
    return <AlertBanner tone="error">{error}</AlertBanner>;
  }

  if (!dashboard) return null;

  const cmdAttrs = { command: "--sort", commandfor: tableId } as Record<string, string>;

  return (
    <section className="space-y-3" aria-labelledby="firm-monitor-heading">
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
          <div className="text-base font-mono-num font-semibold text-[#b91c1c] mt-0.5">
            {dashboard.totalPendingReviews}
          </div>
        </div>
        <div className="bg-white border border-[#e2e8f0] rounded-md p-3">
          <div className="text-[#475569]">{t.firmDashboard.activeOrLocked}</div>
          <div className="text-base font-mono-num font-semibold text-[#0f766e] mt-0.5">
            {dashboard.companiesReadyOrLocked}
          </div>
        </div>
        <div className="bg-white border border-[#e2e8f0] rounded-md p-3">
          <div className="text-[#475569]">{t.firmDashboard.missingCoa}</div>
          <div className="text-base font-mono-num font-semibold text-[#334155] mt-0.5">
            {dashboard.companiesMissingCoa}
          </div>
        </div>
      </div>

      <div ref={statusRef} role="status" className="visually-hidden" />

      <div tabIndex={0} role="region" aria-labelledby="firm-monitor-table-cap" className="table-wrapper">
        <table ref={tableRef} id={tableId} className="fin-table">
          <caption id="firm-monitor-table-cap" className="sr-only">
            {t.firmDashboard.title}
          </caption>
          <thead>
            <tr>
              <th scope="col" data-type="text">
                <button type="button" className="sort-btn" {...cmdAttrs}>
                  <span>{t.companies.code}</span>
                  <span className="sort-indicator" aria-hidden="true" />
                </button>
              </th>
              <th scope="col" data-type="text">
                <button type="button" className="sort-btn" {...cmdAttrs}>
                  <span>{t.companies.name}</span>
                  <span className="sort-indicator" aria-hidden="true" />
                </button>
              </th>
              <th scope="col" data-type="number">
                <button type="button" className="sort-btn" data-align="right" {...cmdAttrs}>
                  <span>{t.firmDashboard.accountsCount}</span>
                  <span className="sort-indicator" aria-hidden="true" />
                </button>
              </th>
              <th scope="col" data-type="number">
                <button type="button" className="sort-btn" data-align="right" {...cmdAttrs}>
                  <span>{t.firmDashboard.postedCount}</span>
                  <span className="sort-indicator" aria-hidden="true" />
                </button>
              </th>
              <th scope="col" data-type="number">
                <button type="button" className="sort-btn" data-align="right" {...cmdAttrs}>
                  <span>{t.journals.statuses.PendingReview}</span>
                  <span className="sort-indicator" aria-hidden="true" />
                </button>
              </th>
              <th scope="col" data-type="number">
                <button type="button" className="sort-btn" data-align="right" {...cmdAttrs}>
                  <span>{t.firmDashboard.ytdRev}</span>
                  <span className="sort-indicator" aria-hidden="true" />
                </button>
              </th>
              <th scope="col" data-type="number">
                <button type="button" className="sort-btn" data-align="right" {...cmdAttrs}>
                  <span>{t.firmDashboard.ytdProfit}</span>
                  <span className="sort-indicator" aria-hidden="true" />
                </button>
              </th>
              <th scope="col">{t.firmDashboard.health}</th>
              <th scope="col">{t.periods.action}</th>
            </tr>
          </thead>
          <tbody>
            {dashboard.companies.map((c) => {
              const statusLabel =
                t.firmDashboard.statuses[c.healthStatus as keyof typeof t.firmDashboard.statuses] ?? c.healthStatus;
              return (
                <tr key={c.companyId} className={c.companyId === activeCompanyId ? "bg-[#eff6ff]" : undefined}>
                  <td className="font-mono-num font-semibold text-[#1e3a8a]" data-value={c.code}>
                    {c.code}
                  </td>
                  <td data-value={c.name}>
                    <div className="font-medium text-[#0f172a]">{language === "zh" && c.nameZh ? c.nameZh : c.name}</div>
                    <div className="text-[11px] text-[#475569]">{t.industries[c.industryType]}</div>
                  </td>
                  <td className="text-right font-mono-num" data-value={c.accountsCount}>
                    {c.accountsCount}
                  </td>
                  <td className="text-right font-mono-num" data-value={c.postedJournalsCount}>
                    {c.postedJournalsCount}
                  </td>
                  <td className="text-right font-mono-num font-semibold" data-value={c.pendingReviewCount}>
                    <span className={c.pendingReviewCount > 0 ? "text-[#b91c1c]" : "text-[#475569]"}>
                      {c.pendingReviewCount}
                    </span>
                  </td>
                  <td className="text-right font-mono-num" data-value={c.ytdRevenue}>
                    {formatIdr(c.ytdRevenue)}
                  </td>
                  <td
                    className={`text-right font-mono-num font-medium ${c.ytdNetProfit < 0 ? "text-[#b91c1c]" : "text-[#0f766e]"}`}
                    data-value={c.ytdNetProfit}
                  >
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
                          href="/journals"
                          onClick={() => onSelectCompany(c.companyId)}
                          className="px-2 py-1 rounded text-[11px] font-semibold bg-[#1e3a8a] text-white"
                        >
                          Review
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
