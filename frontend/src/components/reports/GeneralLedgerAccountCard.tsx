"use client";

import React from "react";
import { ChevronDown, Printer } from "lucide-react";
import { formatIdr } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type { GeneralLedgerAccountDto, Language } from "@/types/accounting";

interface Props {
  account: GeneralLedgerAccountDto;
  isOpen: boolean;
  language: Language;
  onToggle: (nextOpen: boolean) => void;
  onInspectJournal: (journalEntryId: string) => void;
  onPrintAccount: (account: GeneralLedgerAccountDto) => void;
}

export function GeneralLedgerAccountCard({
  account: acc,
  isOpen,
  language,
  onToggle,
  onInspectJournal,
  onPrintAccount,
}: Props) {
  const t = getDictionary(language);

  return (
    <details
      open={isOpen}
      onToggle={(e) => onToggle((e.currentTarget as HTMLDetailsElement).open)}
      className="fin-details text-xs"
    >
      <summary className="bg-[#f8fafc] border-b border-[#e2e8f0] font-medium">
        <span className="flex items-center gap-2">
          <ChevronDown
            className={`w-4 h-4 text-[#475569] transition-transform ${isOpen ? "" : "-rotate-90"}`}
            aria-hidden="true"
          />
          <span className="font-mono-num font-semibold text-[#1e3a8a]">{acc.accountCode}</span>
          <span className="font-semibold text-[#0f172a]">
            {language === "zh" ? acc.nameZh : acc.nameId}
          </span>
        </span>
        <span className="flex flex-wrap items-center gap-3 text-[11px] font-mono-num">
          <span>{t.reports.openingBal}: {formatIdr(acc.openingBalance)}</span>
          <span>{t.polish.debitShort}: {formatIdr(acc.totalDebit)}</span>
          <span>{t.polish.creditShort}: {formatIdr(acc.totalCredit)}</span>
          <span className={acc.endingBalance < 0 ? "text-[#b91c1c] font-semibold" : "text-[#0f766e] font-semibold"}>
            {t.reports.endingBal}: {formatIdr(acc.endingBalance)}
          </span>
          <button
            type="button"
            onClick={(e) => {
              e.preventDefault();
              e.stopPropagation();
              onPrintAccount(acc);
            }}
            className="no-print inline-flex items-center gap-1 h-7 px-2 rounded border border-[#cbd5e1] bg-white hover:bg-[#eff6ff] hover:border-[#1e3a8a] text-[#1e3a8a] font-sans text-[11px] font-medium"
          >
            <Printer className="w-3 h-3" aria-hidden="true" />
            <span>{t.rev29.printAccountBtn}</span>
          </button>
        </span>
      </summary>

      <div className="overflow-x-auto">
        <table className="fin-table">
          <thead>
            <tr>
              <th scope="col" className="whitespace-nowrap">{t.journals.date}</th>
              <th scope="col" className="whitespace-nowrap">{t.journals.journalNo}</th>
              <th scope="col" className="whitespace-nowrap">{t.journals.refNo}</th>
              <th scope="col" className="whitespace-nowrap">{t.journals.lineProject}</th>
              <th scope="col">{t.journals.description}</th>
              <th scope="col" className="w-36 text-right whitespace-nowrap">{t.journals.debit}</th>
              <th scope="col" className="w-36 text-right whitespace-nowrap">{t.journals.credit}</th>
              <th scope="col" className="w-36 text-right whitespace-nowrap">{t.reports.runningBal}</th>
            </tr>
          </thead>
          <tbody>
            {acc.mutations.map((m, i) => (
              <tr key={`${m.journalEntryId}-${i}`}>
                <td className="font-mono-num whitespace-nowrap">{m.entryDate}</td>
                <td className="whitespace-nowrap">
                  <button
                    type="button"
                    onClick={() => onInspectJournal(m.journalEntryId)}
                    className="font-mono-num font-semibold text-[#1e3a8a] hover:underline"
                  >
                    {m.journalNumber}
                  </button>
                </td>
                <td className="whitespace-nowrap">{m.referenceNo}</td>
                <td className="font-mono-num text-[#475569] whitespace-nowrap">{m.projectCode ?? "-"}</td>
                <td>{m.description}</td>
                <td className="w-36 text-right font-mono-num whitespace-nowrap">
                  {m.debit > 0 ? formatIdr(m.debit) : "-"}
                </td>
                <td className="w-36 text-right font-mono-num whitespace-nowrap">
                  {m.credit > 0 ? formatIdr(m.credit) : "-"}
                </td>
                <td
                  className={`w-36 text-right font-mono-num font-medium whitespace-nowrap ${
                    m.runningBalance < 0 ? "text-[#b91c1c]" : ""
                  }`}
                >
                  {formatIdr(m.runningBalance)}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </details>
  );
}
