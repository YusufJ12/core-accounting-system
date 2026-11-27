"use client";

import React from "react";
import { AmountInput } from "@/components/ui/AmountInput";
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
                <select
                  aria-label={`${t.journals.lineProject} ${idx + 1}`}
                  value={r.projectId}
                  onChange={(e) =>
                    onChangeRows((p) => p.map((x, i) => (i === idx ? { ...x, projectId: e.target.value } : x)))
                  }
                  className="w-28 h-8 px-1 border border-[#cbd5e1] rounded bg-white"
                >
                  <option value="">-</option>
                  {projects.map((p) => (
                    <option key={p.id} value={p.id}>
                      {p.code}
                    </option>
                  ))}
                </select>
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
            </tr>
          ))}
          <tr className="bg-[#f1f5f9] font-semibold">
            <td colSpan={4}>{t.openingBalances.totalDebit}</td>
            {template.columns.map((c) => (
              <td key={c.id} className="text-right font-mono-num">
                {formatIdr(colTotals[c.id] ?? 0)}
              </td>
            ))}
          </tr>
        </tbody>
      </table>
    </div>
  );
}
