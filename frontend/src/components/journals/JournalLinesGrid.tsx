"use client";

import React, { useMemo } from "react";
import { Trash2 } from "lucide-react";
import { AccountCombobox } from "@/components/ui/AccountCombobox";
import { AmountInput } from "@/components/ui/AmountInput";
import { SearchableSelect } from "@/components/ui/SearchableSelect";
import { parseAmountInput } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type { AccountDto, CompanyProjectDto, FiscalCategory, Language } from "@/types/accounting";

export interface JournalLineDraft {
  key: string;
  accountId: string;
  projectId: string;
  description: string;
  debit: string;
  credit: string;
  fiscalOverrideCategory?: FiscalCategory | "";
}

interface Props {
  lines: JournalLineDraft[];
  accounts: AccountDto[];
  projects: CompanyProjectDto[];
  language: Language;
  isInternal?: boolean;
  onLineEnter: (e: React.KeyboardEvent<HTMLInputElement>, idx: number) => void;
  onChangeLines: React.Dispatch<React.SetStateAction<JournalLineDraft[]>>;
}

export function JournalLinesGrid({
  lines,
  accounts,
  projects,
  language,
  isInternal = false,
  onLineEnter,
  onChangeLines,
}: Props) {
  const t = getDictionary(language);
  const projectOptions = useMemo(
    () =>
      projects.map((p) => ({
        value: p.id,
        code: p.code,
        label: language === "zh" && p.nameZh ? p.nameZh : p.nameId,
        searchText: `${p.nameId} ${p.nameZh ?? ""}`,
      })),
    [projects, language]
  );

  return (
    <div className="table-wrapper max-h-80 overflow-y-auto overflow-x-auto">
      <table className="fin-table [&_th]:px-2 [&_td]:px-2">
        <thead>
          <tr>
            <th scope="col" className="min-w-[200px]">{t.journals.lineAccount}</th>
            <th scope="col" className="min-w-[116px]">{t.journals.lineProject}</th>
            {isInternal && <th scope="col" className="min-w-[160px]">{t.journals.lineDesc}</th>}
            {isInternal && <th scope="col" className="min-w-[116px]">{t.crud.fiscalOverrideCol}</th>}
            <th scope="col" className="min-w-[152px] w-40 text-right whitespace-nowrap">{t.journals.debit}</th>
            <th scope="col" className="min-w-[152px] w-40 text-right whitespace-nowrap">{t.journals.credit}</th>
            <th scope="col" className="w-8"></th>
          </tr>
        </thead>
        <tbody>
          {lines.map((line, idx) => (
            <tr key={line.key}>
              <td>
                <AccountCombobox
                  accounts={accounts}
                  value={line.accountId}
                  language={language}
                  ariaLabel={`${t.journals.lineAccount} ${idx + 1}`}
                  onChange={(accId) =>
                    onChangeLines((prev) => prev.map((x, i) => (i === idx ? { ...x, accountId: accId } : x)))
                  }
                  className="w-full min-w-[200px]"
                />
              </td>
              <td>
                <SearchableSelect
                  size="sm"
                  allowEmpty
                  emptyLabel="-"
                  placeholder="-"
                  options={projectOptions}
                  value={line.projectId}
                  onChange={(val) =>
                    onChangeLines((prev) => prev.map((x, i) => (i === idx ? { ...x, projectId: val } : x)))
                  }
                  language={language}
                  ariaLabel={`${t.journals.lineProject} ${idx + 1}`}
                  className="w-28"
                  dropdownMinWidth={220}
                />
              </td>
              {isInternal && (
                <td>
                  <input
                    type="text"
                    aria-label={`${t.journals.lineDesc} ${idx + 1}`}
                    value={line.description}
                    onKeyDown={(e) => onLineEnter(e, idx)}
                    onChange={(e) =>
                      onChangeLines((prev) =>
                        prev.map((x, i) => (i === idx ? { ...x, description: e.target.value } : x))
                      )
                    }
                    className="w-40 h-8 px-2 border border-[#cbd5e1] rounded"
                  />
                </td>
              )}
              {isInternal && (
                <td>
                  <select
                    aria-label={`${t.crud.fiscalOverrideCol} ${idx + 1}`}
                    value={line.fiscalOverrideCategory ?? ""}
                    onChange={(e) =>
                      onChangeLines((prev) =>
                        prev.map((x, i) =>
                          i === idx ? { ...x, fiscalOverrideCategory: (e.target.value as FiscalCategory | "") } : x
                        )
                      )
                    }
                    className="w-28 h-8 px-1.5 border border-[#cbd5e1] rounded bg-white text-[11px]"
                  >
                    <option value="">{t.crud.fiscalDefaultOption}</option>
                    <option value="DeductibleNormal">{t.coa.fiscalLabels.DeductibleNormal}</option>
                    <option value="NonDeductible100">{t.coa.fiscalLabels.NonDeductible100}</option>
                    <option value="NonDeductible50">{t.coa.fiscalLabels.NonDeductible50}</option>
                    <option value="FinalTax">{t.coa.fiscalLabels.FinalTax}</option>
                    <option value="NonTaxable">{t.coa.fiscalLabels.NonTaxable}</option>
                  </select>
                </td>
              )}
              <td className="min-w-[152px] w-40 text-right">
                <AmountInput
                  ariaLabel={`${t.journals.debit} ${idx + 1}`}
                  value={line.debit}
                  onKeyDown={(e) => onLineEnter(e, idx)}
                  className="w-full min-w-[136px] h-8 px-2.5 text-right font-mono-num border border-[#cbd5e1] rounded bg-white focus:border-[#1e3a8a] focus:ring-1 focus:ring-[#1e3a8a]"
                  onChange={(val) =>
                    onChangeLines((prev) =>
                      prev.map((x, i) => {
                        if (i !== idx) return x;
                        const num = parseAmountInput(val);
                        const nextDebit = val === "0" && parseAmountInput(x.credit) > 0 ? "" : val;
                        return { ...x, debit: nextDebit, credit: num > 0 ? "" : x.credit };
                      })
                    )
                  }
                />
              </td>
              <td className="min-w-[152px] w-40 text-right">
                <AmountInput
                  ariaLabel={`${t.journals.credit} ${idx + 1}`}
                  value={line.credit}
                  onKeyDown={(e) => onLineEnter(e, idx)}
                  className="w-full min-w-[136px] h-8 px-2.5 text-right font-mono-num border border-[#cbd5e1] rounded bg-white focus:border-[#1e3a8a] focus:ring-1 focus:ring-[#1e3a8a]"
                  onChange={(val) =>
                    onChangeLines((prev) =>
                      prev.map((x, i) => {
                        if (i !== idx) return x;
                        const num = parseAmountInput(val);
                        const nextCredit = val === "0" && parseAmountInput(x.debit) > 0 ? "" : val;
                        return { ...x, debit: num > 0 ? "" : x.debit, credit: nextCredit };
                      })
                    )
                  }
                />
              </td>
              <td>
                {lines.length > 2 && (
                  <button
                    type="button"
                    aria-label={t.journals.deleteBtn}
                    onClick={() => onChangeLines((prev) => prev.filter((_, i) => i !== idx))}
                    className="p-1 text-[#b91c1c] hover:bg-red-50 rounded"
                  >
                    <Trash2 className="w-3.5 h-3.5" aria-hidden="true" />
                  </button>
                )}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
