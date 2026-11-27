"use client";

import React, { useMemo } from "react";
import { Trash2 } from "lucide-react";
import { AccountCombobox } from "@/components/ui/AccountCombobox";
import { AmountInput } from "@/components/ui/AmountInput";
import { SearchableSelect } from "@/components/ui/SearchableSelect";
import { parseAmountInput } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type { AccountDto, CompanyProjectDto, Language } from "@/types/accounting";

export interface JournalLineDraft {
  key: string;
  accountId: string;
  projectId: string;
  description: string;
  debit: string;
  credit: string;
}

interface Props {
  lines: JournalLineDraft[];
  accounts: AccountDto[];
  projects: CompanyProjectDto[];
  language: Language;
  onLineEnter: (e: React.KeyboardEvent<HTMLInputElement>, idx: number) => void;
  onChangeLines: React.Dispatch<React.SetStateAction<JournalLineDraft[]>>;
}

export function JournalLinesGrid({
  lines,
  accounts,
  projects,
  language,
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
    <div className="table-wrapper max-h-72 overflow-visible">
      <table className="fin-table">
        <thead>
          <tr>
            <th scope="col">{t.journals.lineAccount}</th>
            <th scope="col">{t.journals.lineProject}</th>
            <th scope="col">{t.journals.lineDesc}</th>
            <th scope="col" className="text-right">{t.journals.debit}</th>
            <th scope="col" className="text-right">{t.journals.credit}</th>
            <th scope="col" className="w-10"></th>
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
                  className="w-60"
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
                  className="w-32"
                  dropdownMinWidth={220}
                />
              </td>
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
              <td className="text-right">
                <AmountInput
                  ariaLabel={`${t.journals.debit} ${idx + 1}`}
                  value={line.debit}
                  onKeyDown={(e) => onLineEnter(e, idx)}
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
              <td className="text-right">
                <AmountInput
                  ariaLabel={`${t.journals.credit} ${idx + 1}`}
                  value={line.credit}
                  onKeyDown={(e) => onLineEnter(e, idx)}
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
