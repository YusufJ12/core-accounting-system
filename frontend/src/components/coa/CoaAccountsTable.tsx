"use client";

import React from "react";
import Link from "next/link";
import { Trash2 } from "lucide-react";
import { getDictionary } from "@/i18n";
import type { AccountDto, Language } from "@/types/accounting";

interface Props {
  accounts: AccountDto[];
  loading: boolean;
  isInternal: boolean;
  language: Language;
  onEdit: (acc: AccountDto) => void;
  onDelete: (acc: AccountDto) => void;
}

export function CoaAccountsTable({ accounts, loading, isInternal, language, onEdit, onDelete }: Props) {
  const t = getDictionary(language);

  return (
    <div tabIndex={0} role="region" aria-labelledby="coa-table-title" className="table-wrapper">
      <table className="fin-table fin-table-responsive">
        <caption id="coa-table-title" className="sr-only">
          {t.coa.title}
        </caption>
        <thead>
          <tr>
            <th scope="col">{t.coa.code}</th>
            <th scope="col">{language === "zh" ? t.coa.nameZh : t.coa.nameId}</th>
            <th scope="col">{t.coa.accountType}</th>
            <th scope="col">{t.coa.normalBalance}</th>
            <th scope="col">{t.coa.position}</th>
            <th scope="col">{t.coa.fiscalCategory}</th>
            {isInternal && <th scope="col">{t.periods.action}</th>}
          </tr>
        </thead>
        <tbody>
          {loading ? (
            <tr>
              <td colSpan={isInternal ? 7 : 6} className="text-center py-6 text-[#475569]">
                {t.common.loading}
              </td>
            </tr>
          ) : (
            accounts.map((a) => (
              <tr key={a.id} className={`${a.isHeader ? "bg-[#f8fafc] font-semibold" : ""} ${!a.isActive ? "opacity-60" : ""}`.trim() || undefined}>
                <td data-label={t.coa.code} className={`font-mono-num text-[#1e3a8a] ${a.parentId ? "pl-6" : "font-semibold"}`}>
                  {a.isHeader ? (
                    a.code
                  ) : (
                    <Link
                      href={`/general-ledger?accountId=${encodeURIComponent(a.id)}`}
                      title={t.auditUx.viewLedgerLink}
                      className="hover:underline"
                    >
                      {a.code}
                    </Link>
                  )}
                </td>
                <td data-label={language === "zh" ? t.coa.nameZh : t.coa.nameId}>
                  <div className="text-[#0f172a] font-medium inline-flex flex-wrap items-center gap-1.5">
                    <span>{language === "zh" ? a.nameZh : a.nameId}</span>
                    {!a.isActive && (
                      <span className="px-1.5 py-0.5 rounded bg-slate-200 text-[#475569] text-[10px] font-semibold">
                        {t.crud.inactiveBadge}
                      </span>
                    )}
                  </div>
                  <div className="text-[11px] text-[#475569]">{language === "zh" ? a.nameId : a.nameZh}</div>
                </td>
                <td data-label={t.coa.accountType} className="text-[#334155]">
                  {language === "zh" ? a.accountTypeNameZh : a.accountTypeNameId}
                </td>
                <td data-label={t.coa.normalBalance}>{a.normalBalance === "Debit" ? t.coa.debit : t.coa.credit}</td>
                <td data-label={t.coa.position}>
                  {a.reportPosition === "BalanceSheet" ? t.coa.balanceSheet : t.coa.incomeStatement}
                </td>
                <td data-label={t.coa.fiscalCategory}>
                  <span
                    className={`px-2 py-0.5 rounded text-[11px] font-medium border ${
                      a.fiscalCategory === "NonDeductible100" || a.fiscalCategory === "NonDeductible50"
                        ? "bg-red-50 text-[#b91c1c] border-red-200"
                        : a.fiscalCategory === "FinalTax"
                        ? "bg-amber-50 text-amber-900 border-amber-200"
                        : "bg-slate-50 text-[#334155] border-[#e2e8f0]"
                    }`}
                  >
                    {t.coa.fiscalLabels[a.fiscalCategory]}
                  </span>
                </td>
                {isInternal && (
                  <td data-label={t.periods.action}>
                    <div className="flex items-center gap-1.5">
                      <button
                        type="button"
                        onClick={() => onEdit(a)}
                        className="px-2 py-1 rounded text-[11px] font-semibold border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-[#0f172a]"
                      >
                        {t.ux.editBtn}
                      </button>
                      <button
                        type="button"
                        aria-label={`${t.crud.deleteBtn} ${a.code}`}
                        onClick={() => onDelete(a)}
                        className="p-1 rounded border border-red-200 text-[#b91c1c] bg-white hover:bg-red-50"
                      >
                        <Trash2 className="w-3.5 h-3.5" aria-hidden="true" />
                      </button>
                    </div>
                  </td>
                )}
              </tr>
            ))
          )}
        </tbody>
      </table>
    </div>
  );
}
