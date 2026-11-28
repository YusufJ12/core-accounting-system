"use client";

import React from "react";
import { Pencil, Trash2 } from "lucide-react";
import { formatIdr } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type { FixedAssetDto, Language } from "@/types/accounting";

interface Props {
  assets: FixedAssetDto[];
  language: Language;
  isInternal: boolean;
  onEdit: (asset: FixedAssetDto) => void;
  onDelete: (asset: FixedAssetDto) => void;
  onDispose: (asset: FixedAssetDto) => void;
}

/** Expandable fixed asset register rows with edit, delete (pre-depreciation), disposal actions, and ledger history. */
export function FixedAssetCardList({ assets, language, isInternal, onEdit, onDelete, onDispose }: Props) {
  const t = getDictionary(language);

  return (
    <div className="space-y-2.5">
      {assets.map((a) => (
        <details key={a.id} className="fin-details text-xs">
          <summary className="bg-white font-medium">
            <span className="flex flex-wrap items-center gap-2">
              <span className="font-mono-num font-semibold text-[#1e3a8a]">{a.assetCode}</span>
              <span className="font-semibold text-[#0f172a]">{language === "zh" ? a.nameZh : a.nameId}</span>
              <span className="px-1.5 py-0.5 rounded bg-slate-100 text-[11px]">{a.depreciationGroupCode} ({a.usefulLifeYears}y)</span>
              <span className="px-1.5 py-0.5 rounded bg-blue-50 text-[#1e3a8a] text-[11px]">{t.fixedAssets.allocations[a.allocation]}</span>
            </span>
            <span className="flex flex-wrap items-center gap-4 font-mono-num text-[11px]">
              <span>{t.fixedAssets.acqCost}: {formatIdr(a.acquisitionCost)}</span>
              <span>{t.fixedAssets.totalNbv}: <strong className="text-[#0f766e]">{formatIdr(a.currentBookValue)}</strong></span>
              {a.status === "Disposed" && <span className="text-[#b91c1c] font-semibold">DISPOSED ({a.disposedDate})</span>}
            </span>
          </summary>

          <div className="p-3 border-t border-[#e2e8f0] space-y-2 bg-[#f8fafc]">
            <div className="flex flex-wrap justify-between items-center gap-2 text-[11px] text-[#475569]">
              <span>
                {t.fixedAssets.acqDate}: {a.acquisitionDate} | {t.fixedAssets.methods[a.depreciationMethod]} | Akun: {a.assetAccountCode} / {a.accumDepAccountCode} / {a.depExpenseAccountCode}
              </span>
              {isInternal && a.status === "Active" && (
                <div className="flex flex-wrap items-center gap-1.5">
                  <button type="button" onClick={() => onEdit(a)} className="inline-flex items-center gap-1 px-2 py-1 rounded border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-[#0f172a] font-semibold">
                    <Pencil className="w-3 h-3" aria-hidden="true" />
                    <span>{t.masterUx.editBtn}</span>
                  </button>
                  {a.entries.length === 0 && (
                    <button type="button" onClick={() => onDelete(a)} className="inline-flex items-center gap-1 px-2 py-1 rounded border border-red-200 bg-white hover:bg-red-50 text-[#b91c1c] font-semibold">
                      <Trash2 className="w-3 h-3" aria-hidden="true" />
                      <span>{t.auditUx.deleteAssetBtn}</span>
                    </button>
                  )}
                  <button type="button" onClick={() => onDispose(a)} className="px-2 py-1 rounded border border-red-300 bg-white hover:bg-red-50 text-[#b91c1c] font-semibold">
                    {t.fixedAssets.disposeBtn}
                  </button>
                </div>
              )}
            </div>

            {a.entries.length === 0 ? (
              <div className="text-[#475569]">{t.fixedAssets.emptyHistory}</div>
            ) : (
              <div className="table-wrapper">
                <table className="fin-table">
                  <thead>
                    <tr>
                      <th scope="col">{t.journals.date}</th>
                      <th scope="col">{t.journals.journalNo}</th>
                      <th scope="col" className="text-right">Penyusutan</th>
                      <th scope="col" className="text-right">Akumulasi</th>
                      <th scope="col" className="text-right">{t.fixedAssets.totalNbv}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {a.entries.map((e) => (
                      <tr key={e.id}>
                        <td className="font-mono-num">{e.periodDate}</td>
                        <td className="font-mono-num text-[#1e3a8a]">{e.journalNumber ?? "-"}</td>
                        <td className="text-right font-mono-num">{formatIdr(e.depreciationAmount)}</td>
                        <td className="text-right font-mono-num">{formatIdr(e.accumulatedAfter)}</td>
                        <td className="text-right font-mono-num">{formatIdr(e.bookValueAfter)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </details>
      ))}
    </div>
  );
}
