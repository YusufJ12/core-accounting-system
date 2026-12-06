"use client";

import React from "react";
import { Save, Search, Scale } from "lucide-react";
import { AmountInput } from "@/components/ui/AmountInput";
import { formatIdr, parseAmountInput } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type { Language, OpeningBalanceRowDto, OpeningBalanceSheetDto } from "@/types/accounting";

export interface OpeningBalanceTotals {
  debit: number;
  credit: number;
  diff: number;
}

interface Props {
  sheet: OpeningBalanceSheetDto;
  visibleRows: OpeningBalanceRowDto[];
  edits: Record<string, { debit: string; credit: string }>;
  totals: OpeningBalanceTotals;
  searchQuery: string;
  filledOnly: boolean;
  canEdit: boolean;
  canAutoBalance: boolean;
  saving: boolean;
  language: Language;
  onChangeSearch: (val: string) => void;
  onChangeFilledOnly: (val: boolean) => void;
  onChangeEdit: (accountId: string, side: "debit" | "credit", val: string) => void;
  onAutoBalanceEquity: () => void;
  onSaveDraft: () => void;
  onSubmitPost: (e: React.FormEvent) => void;
  onInspectJournal?: (journalId: string) => void;
}

/** Opening balance filter bar, sticky debit/credit summary controls, and account grid. */
export function OpeningBalanceGridSection({
  sheet,
  visibleRows,
  edits,
  totals,
  searchQuery,
  filledOnly,
  canEdit,
  canAutoBalance,
  saving,
  language,
  onChangeSearch,
  onChangeFilledOnly,
  onChangeEdit,
  onAutoBalanceEquity,
  onSaveDraft,
  onSubmitPost,
  onInspectJournal,
}: Props) {
  const t = getDictionary(language);

  return (
    <div className="space-y-3">
      <search className="bg-white border border-[#e2e8f0] rounded-md p-2.5 flex flex-wrap items-center justify-between gap-3 text-xs">
        <div className="relative flex-1 min-w-[220px]">
          <Search className="w-3.5 h-3.5 text-[#64748b] absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none" aria-hidden="true" />
          <label htmlFor="ob-search" className="sr-only">{t.onboarding.searchAccountPlaceholder}</label>
          <input
            id="ob-search"
            name="search"
            type="search"
            autoCorrect="off"
            autoCapitalize="none"
            spellCheck={false}
            value={searchQuery}
            onChange={(e) => onChangeSearch(e.target.value)}
            placeholder={t.onboarding.searchAccountPlaceholder}
            className="w-full h-8 pl-8 pr-2.5 border border-[#cbd5e1] rounded-md"
          />
        </div>
        <label htmlFor="ob-filled-only" className="inline-flex items-center gap-2 text-[#334155] font-medium">
          <input
            id="ob-filled-only"
            name="filledOnly"
            type="checkbox"
            checked={filledOnly}
            onChange={(e) => onChangeFilledOnly(e.target.checked)}
          />
          <span>{t.onboarding.filterFilledOnly}</span>
        </label>
      </search>

      <form method="post" onSubmit={onSubmitPost} className="space-y-3">
        <div className="sticky top-12 z-20 bg-white border border-[#cbd5e1] rounded-md p-3 shadow-xs flex flex-wrap items-center justify-between gap-3 text-xs">
          <div className="flex flex-wrap items-center gap-3 md:gap-4">
            <div className="flex items-center gap-1.5">
              <span className="text-[#475569]">{t.openingBalances.effectiveDate}:</span>
              <span className="font-mono-num font-semibold text-[#0f172a]">{sheet.openingBalanceDate}</span>
              {sheet.status === "Draft" && (
                <span className="px-1.5 py-0.5 rounded bg-amber-50 border border-amber-300 text-amber-800 text-[10px] font-semibold">
                  {t.picker.obDraftBadge}
                </span>
              )}
              {sheet.journalNumber && (
                sheet.journalEntryId && onInspectJournal ? (
                  <button
                    type="button"
                    onClick={() => onInspectJournal(sheet.journalEntryId!)}
                    className="font-mono-num text-[11px] font-semibold text-[#1e3a8a] hover:underline"
                  >
                    ({sheet.journalNumber})
                  </button>
                ) : (
                  <span className="font-mono-num text-[11px] text-[#475569]">({sheet.journalNumber})</span>
                )
              )}
            </div>
            <div>
              <span className="text-[#475569] mr-1">{t.openingBalances.totalDebit}:</span>
              <span className="font-mono-num font-semibold text-[#0f172a]">{formatIdr(totals.debit)}</span>
            </div>
            <div>
              <span className="text-[#475569] mr-1">{t.openingBalances.totalCredit}:</span>
              <span className="font-mono-num font-semibold text-[#0f172a]">{formatIdr(totals.credit)}</span>
            </div>
            <div>
              <span className="text-[#475569] mr-1">{t.openingBalances.difference}:</span>
              <span className={`font-mono-num font-semibold ${totals.diff === 0 ? "text-[#0f766e]" : "text-[#b91c1c]"}`}>
                {formatIdr(totals.diff)}
              </span>
            </div>
          </div>

          {canEdit && (
            <div className="flex flex-wrap items-center gap-2">
              {canAutoBalance && totals.diff !== 0 && (totals.debit > 0 || totals.credit > 0) && (
                <button
                  type="button"
                  disabled={saving}
                  onClick={onAutoBalanceEquity}
                  className="inline-flex items-center gap-1.5 h-8 px-2.5 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] disabled:opacity-50 text-[#0f172a] font-medium"
                >
                  <Scale className="w-3.5 h-3.5 text-[#1e3a8a]" aria-hidden="true" />
                  <span>{t.picker.obAutoBalanceBtn}</span>
                </button>
              )}
              <button
                type="button"
                disabled={saving}
                onClick={onSaveDraft}
                className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] disabled:opacity-50 text-[#0f172a] font-medium"
              >
                <span>{t.picker.obSaveDraftBtn}</span>
              </button>
              <button
                type="submit"
                disabled={saving}
                className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md bg-[#1e3a8a] hover:bg-[#172554] disabled:opacity-50 text-white font-semibold"
              >
                <Save className="w-3.5 h-3.5" aria-hidden="true" />
                <span>{t.openingBalances.saveBtn}</span>
              </button>
            </div>
          )}
        </div>

        <div className="table-wrapper">
          <table className="fin-table">
            <thead>
              <tr>
                <th scope="col">{t.coa.code}</th>
                <th scope="col">{t.coa.nameId}</th>
                <th scope="col">{t.coa.normalBalance}</th>
                <th scope="col" className="min-w-[156px] w-44 text-right whitespace-nowrap">{t.journals.debit}</th>
                <th scope="col" className="min-w-[156px] w-44 text-right whitespace-nowrap">{t.journals.credit}</th>
              </tr>
            </thead>
            <tbody>
              {visibleRows.map((r) => {
                const rowEdit = edits[r.accountId] ?? { debit: "", credit: "" };
                const rowHasDebit = parseAmountInput(rowEdit.debit) > 0;
                const rowHasCredit = parseAmountInput(rowEdit.credit) > 0;
                return (
                  <tr key={r.accountId}>
                    <td className="font-mono-num font-semibold text-[#1e3a8a]">{r.accountCode}</td>
                    <td>
                      <div className="font-medium text-[#0f172a]">{language === "zh" ? r.nameZh : r.nameId}</div>
                      <div className="text-[11px] text-[#475569]">{language === "zh" ? r.nameId : r.nameZh}</div>
                    </td>
                    <td className={rowHasDebit || rowHasCredit ? "font-medium text-[#0f172a]" : "text-[#475569]"}>
                      {r.normalBalance === "Debit" ? t.coa.debit : t.coa.credit}
                    </td>
                    <td className="min-w-[156px] w-44 text-right whitespace-nowrap">
                      {canEdit ? (
                        <AmountInput
                          name={`debit-${r.accountCode}`}
                          ariaLabel={`${r.accountCode} Debit`}
                          value={rowEdit.debit}
                          onChange={(val) => onChangeEdit(r.accountId, "debit", val)}
                          className="w-full min-w-[140px] h-8 px-2.5 text-right font-mono-num border border-[#cbd5e1] rounded bg-white focus:border-[#1e3a8a] focus:ring-1 focus:ring-[#1e3a8a]"
                        />
                      ) : (
                        <span className="font-mono-num">{r.debit > 0 ? formatIdr(r.debit) : "-"}</span>
                      )}
                    </td>
                    <td className="min-w-[156px] w-44 text-right whitespace-nowrap">
                      {canEdit ? (
                        <AmountInput
                          name={`credit-${r.accountCode}`}
                          ariaLabel={`${r.accountCode} Credit`}
                          value={rowEdit.credit}
                          onChange={(val) => onChangeEdit(r.accountId, "credit", val)}
                          className="w-full min-w-[140px] h-8 px-2.5 text-right font-mono-num border border-[#cbd5e1] rounded bg-white focus:border-[#1e3a8a] focus:ring-1 focus:ring-[#1e3a8a]"
                        />
                      ) : (
                        <span className="font-mono-num">{r.credit > 0 ? formatIdr(r.credit) : "-"}</span>
                      )}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      </form>
    </div>
  );
}
