"use client";

import React, { useMemo } from "react";
import { Trash2 } from "lucide-react";
import { AmountInput } from "@/components/ui/AmountInput";
import { SearchableSelect } from "@/components/ui/SearchableSelect";
import { formatIdr } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type { CompanyProjectDto, Language, WorksheetTemplateDto } from "@/types/accounting";

export interface WorksheetGridRow {
  key: string;
  entryDate: string;
  referenceNo: string;
  description: string;
  projectId: string;
  cells: Record<string, string>;
}

interface Props {
  template: WorksheetTemplateDto;
  rows: WorksheetGridRow[];
  colTotals: Record<string, number>;
  projects: CompanyProjectDto[];
  language: Language;
  onChangeRows: React.Dispatch<React.SetStateAction<WorksheetGridRow[]>>;
}

export function WorksheetGridTable({
  template,
  rows,
  colTotals,
  projects,
  language,
  onChangeRows,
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
    <div className="table-wrapper">
      <table className="fin-table">
        <thead>
          <tr>
            <th scope="col">{t.journals.date}</th>
            <th scope="col">{t.journals.refNo}</th>
            <th scope="col">{t.journals.description}</th>
            <th scope="col">{t.journals.lineProject}</th>
            {template.columns.map((c) => (
              <th key={c.id} scope="col" className="text-right min-w-[130px]">
                <div>{language === "zh" ? c.headerZh : c.headerId}</div>
                <div className="text-[10px] font-normal text-[#475569]">
                  {c.contraAccountCode} ({c.direction === "Inflow" ? t.worksheets.inflowTag : t.worksheets.outflowTag})
                </div>
              </th>
            ))}
            <th scope="col" className="w-9"></th>
          </tr>
        </thead>
        <tbody>
          {rows.map((r, idx) => (
            <tr key={r.key}>
              <td>
                <input
                  type="date"
                  aria-label={`${t.journals.date} ${idx + 1}`}
                  value={r.entryDate}
                  onChange={(e) =>
                    onChangeRows((p) => p.map((x, i) => (i === idx ? { ...x, entryDate: e.target.value } : x)))
                  }
                  className="h-8 px-1.5 border border-[#cbd5e1] rounded font-mono-num"
                />
              </td>
              <td>
                <input
                  type="text"
                  aria-label={`${t.journals.refNo} ${idx + 1}`}
                  value={r.referenceNo}
                  onChange={(e) =>
                    onChangeRows((p) => p.map((x, i) => (i === idx ? { ...x, referenceNo: e.target.value } : x)))
                  }
                  className="w-24 h-8 px-1.5 border border-[#cbd5e1] rounded"
                />
              </td>
              <td>
                <input
                  type="text"
                  aria-label={`${t.journals.description} ${idx + 1}`}
                  value={r.description}
                  onChange={(e) =>
                    onChangeRows((p) => p.map((x, i) => (i === idx ? { ...x, description: e.target.value } : x)))
                  }
                  className="w-44 h-8 px-1.5 border border-[#cbd5e1] rounded"
                />
              </td>
              <td>
                <SearchableSelect
                  size="sm"
                  allowEmpty
                  emptyLabel="-"
                  placeholder="-"
                  options={projectOptions}
                  value={r.projectId}
                  onChange={(val) =>
                    onChangeRows((p) => p.map((x, i) => (i === idx ? { ...x, projectId: val } : x)))
                  }
                  language={language}
                  ariaLabel={`${t.journals.lineProject} ${idx + 1}`}
                  className="w-32"
                  dropdownMinWidth={220}
                />
              </td>
              {template.columns.map((c) => (
                <td key={c.id} className="text-right">
                  <AmountInput
                    ariaLabel={`${c.headerId} ${idx + 1}`}
                    value={r.cells[c.id] ?? ""}
                    onChange={(val) =>
                      onChangeRows((p) =>
                        p.map((x, i) => (i === idx ? { ...x, cells: { ...x.cells, [c.id]: val } } : x))
                      )
                    }
                    className="w-28 h-8 px-1.5 text-right font-mono-num border border-[#cbd5e1] rounded bg-white"
                  />
                </td>
              ))}
              <td>
                {rows.length > 1 && (
                  <button
                    type="button"
                    aria-label={`${t.crud.deleteBtn} ${idx + 1}`}
                    onClick={() => onChangeRows((p) => p.filter((_, i) => i !== idx))}
                    className="p-1 text-[#b91c1c] hover:bg-red-50 rounded"
                  >
                    <Trash2 className="w-3.5 h-3.5" aria-hidden="true" />
                  </button>
                )}
              </td>
            </tr>
          ))}
          <tr className="bg-[#f1f5f9] font-semibold">
            <td colSpan={4}>{t.openingBalances.totalDebit}</td>
            {template.columns.map((c) => (
              <td key={c.id} className="text-right font-mono-num">
                {formatIdr(colTotals[c.id] ?? 0)}
              </td>
            ))}
            <td />
          </tr>
        </tbody>
      </table>
    </div>
  );
}
