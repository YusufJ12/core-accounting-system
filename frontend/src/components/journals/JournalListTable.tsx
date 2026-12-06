"use client";

import React from "react";
import { ChevronLeft, ChevronRight, Eye, Pencil } from "lucide-react";
import { formatIdr } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type { JournalEntryDto, JournalSourceType, Language } from "@/types/accounting";

const SYSTEM_SOURCES: JournalSourceType[] = [
  "DepreciationAuto",
  "InventoryClosing",
  "OpeningBalance",
  "YearEndRollover",
];

interface Props {
  items: JournalEntryDto[];
  hasLoaded: boolean;
  totalFiltered: number;
  page: number;
  pageSize: number;
  language: Language;
  canMutate: boolean;
  isInternal: boolean;
  onInspect: (j: JournalEntryDto) => void;
  onEdit: (j: JournalEntryDto) => void;
  onPageChange: (nextPage: number) => void;
  onPageSizeChange: (nextSize: number) => void;
}

export function JournalListTable({
  items,
  hasLoaded,
  totalFiltered,
  page,
  pageSize,
  language,
  canMutate,
  isInternal,
  onInspect,
  onEdit,
  onPageChange,
  onPageSizeChange,
}: Props) {
  const t = getDictionary(language);
  const totalPages = Math.max(1, Math.ceil(totalFiltered / pageSize));

  return (
    <>
      <div tabIndex={0} role="region" aria-label={t.journals.title} className="table-wrapper">
        <table className="fin-table fin-table-responsive">
          <thead>
            <tr>
              <th scope="col">{t.journals.journalNo}</th>
              <th scope="col">{t.journals.date}</th>
              <th scope="col">{t.journals.refNo}</th>
              <th scope="col">{t.journals.description}</th>
              <th scope="col">{t.journals.status}</th>
              <th scope="col" className="w-36 text-right whitespace-nowrap">{t.journals.debit}</th>
              <th scope="col" className="w-36 text-right whitespace-nowrap">{t.journals.credit}</th>
              <th scope="col">{t.periods.action}</th>
            </tr>
          </thead>
          <tbody>
            {hasLoaded && items.length === 0 ? (
              <tr>
                <td colSpan={8} className="py-6 text-center text-xs text-[#64748b]">
                  {t.ux.emptyJournals}
                </td>
              </tr>
            ) : (
              items.map((j) => {
                const canEditRow =
                  canMutate && !SYSTEM_SOURCES.includes(j.sourceType) && (isInternal || j.status !== "Posted");
                return (
                  <tr key={j.id}>
                    <td data-label={t.journals.journalNo} className="font-mono-num font-semibold text-[#1e3a8a]">
                      {j.journalNumber}
                    </td>
                    <td data-label={t.journals.date} className="font-mono-num">{j.entryDate}</td>
                    <td data-label={t.journals.refNo}>{j.referenceNo}</td>
                    <td data-label={t.journals.description} className="max-w-xs">
                      <div className="font-medium text-[#0f172a]">{j.description}</div>
                      <div className="text-[11px] text-[#475569]">
                        {t.journals.sources[j.sourceType]} | {j.createdByName}
                      </div>
                    </td>
                    <td data-label={t.journals.status}>
                      <span
                        className={`px-2 py-0.5 rounded text-[11px] font-medium border ${
                          j.status === "Posted"
                            ? "bg-teal-50 text-[#0f766e] border-teal-200"
                            : j.status === "PendingReview"
                            ? "bg-amber-50 text-amber-900 border-amber-200"
                            : j.status === "Rejected"
                            ? "bg-red-50 text-[#b91c1c] border-red-200"
                            : "bg-slate-50 text-[#334155] border-[#e2e8f0]"
                        }`}
                      >
                        {t.journals.statuses[j.status]}
                      </span>
                    </td>
                    <td data-label={t.journals.debit} className="text-right font-mono-num">{formatIdr(j.totalDebit)}</td>
                    <td data-label={t.journals.credit} className="text-right font-mono-num">{formatIdr(j.totalCredit)}</td>
                    <td data-label={t.periods.action}>
                      <div className="flex items-center gap-1.5">
                        <button
                          type="button"
                          onClick={() => onInspect(j)}
                          className="inline-flex items-center gap-1 px-2 py-1 rounded text-[11px] border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9]"
                        >
                          <Eye className="w-3 h-3" aria-hidden="true" />
                          <span>{t.ux.detailBtn}</span>
                        </button>
                        {canEditRow && (
                          <button
                            type="button"
                            onClick={() => onEdit(j)}
                            className="inline-flex items-center gap-1 px-2 py-1 rounded text-[11px] border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9]"
                          >
                            <Pencil className="w-3 h-3" aria-hidden="true" />
                            <span>{t.ux.editBtn}</span>
                          </button>
                        )}
                      </div>
                    </td>
                  </tr>
                );
              })
            )}
          </tbody>
        </table>
      </div>

      {hasLoaded && (
        <div className="bg-white border border-[#e2e8f0] rounded-md px-3 py-2 flex flex-wrap items-center justify-between gap-3 text-xs">
          <div className="flex items-center gap-3 text-[#475569]">
            <span>
              {t.ux.totalFiltered}: <strong className="font-mono-num text-[#0f172a]">{totalFiltered}</strong>
            </span>
            <label className="inline-flex items-center gap-1.5">
              <span>{t.ux.rowsPerPage}:</span>
              <select
                value={pageSize}
                onChange={(e) => onPageSizeChange(Number(e.target.value))}
                className="h-7 px-1.5 border border-[#cbd5e1] rounded bg-white font-mono-num text-[#0f172a]"
              >
                <option value={50}>50</option>
                <option value={100}>100</option>
                <option value={200}>200</option>
              </select>
            </label>
          </div>
          <div className="flex items-center gap-2">
            <button
              type="button"
              disabled={page <= 1}
              onClick={() => onPageChange(Math.max(1, page - 1))}
              className="inline-flex items-center gap-1 h-7 px-2 rounded border border-[#cbd5e1] bg-white disabled:opacity-40 hover:bg-[#f1f5f9]"
            >
              <ChevronLeft className="w-3.5 h-3.5" aria-hidden="true" />
              <span>{t.ux.prevPage}</span>
            </button>
            <span className="font-mono-num text-[#334155]">
              {t.ux.pageLabel} {page} {t.ux.ofLabel} {totalPages}
            </span>
            <button
              type="button"
              disabled={page >= totalPages}
              onClick={() => onPageChange(Math.min(totalPages, page + 1))}
              className="inline-flex items-center gap-1 h-7 px-2 rounded border border-[#cbd5e1] bg-white disabled:opacity-40 hover:bg-[#f1f5f9]"
            >
              <span>{t.ux.nextPage}</span>
              <ChevronRight className="w-3.5 h-3.5" aria-hidden="true" />
            </button>
          </div>
        </div>
      )}
    </>
  );
}
