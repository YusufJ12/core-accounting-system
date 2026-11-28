"use client";

import React, { useMemo, useState } from "react";
import { AccountCombobox } from "@/components/ui/AccountCombobox";
import { AmountInput } from "@/components/ui/AmountInput";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { ModalShell } from "@/components/ui/ModalShell";
import { useToast } from "@/context/ToastContext";
import { apiFetch } from "@/lib/api";
import { defaultDateForFiscalYear, formatIdr, parseAmountInput } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type { AccountDto, FixedAssetDto, Language } from "@/types/accounting";

interface Props {
  asset: FixedAssetDto | null;
  companyId: string;
  fiscalYear: number;
  language: Language;
  accounts: AccountDto[];
  onClose: () => void;
  onDisposed: () => void;
}

export function AssetDisposeDialog({ asset, companyId, fiscalYear, language, accounts, onClose, onDisposed }: Props) {
  const t = getDictionary(language);
  const { showToast } = useToast();

  const cashBankAccs = useMemo(
    () => accounts.filter((a) => !a.isHeader && a.isActive && (a.accountTypeCode === "CASH" || a.accountTypeCode === "BANK")),
    [accounts]
  );
  const gainLossAccs = useMemo(
    () => accounts.filter((a) => !a.isHeader && a.isActive && (a.reportSection === "OtherIncome" || a.reportSection === "OtherExpense")),
    [accounts]
  );

  const [disposalDate, setDisposalDate] = useState(() => defaultDateForFiscalYear(fiscalYear));
  const [proceedsAccountId, setProceedsAccountId] = useState(cashBankAccs[0]?.id ?? "");
  const [gainLossAccountId, setGainLossAccountId] = useState(gainLossAccs[0]?.id ?? "");
  const [proceeds, setProceeds] = useState("");
  const [notes, setNotes] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  if (!asset) return null;

  const estGain = parseAmountInput(proceeds) - asset.currentBookValue;

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!proceedsAccountId || !gainLossAccountId) {
      setError(language === "zh" ? "请选择收款科目与处置损益科目。" : "Pilih akun penerimaan kas dan akun laba/rugi pelepasan.");
      return;
    }
    setBusy(true);
    setError("");
    try {
      await apiFetch(`/fixed-assets/${asset.id}/dispose`, {
        method: "POST",
        companyId,
        body: JSON.stringify({
          disposalDate,
          proceedsAccountId,
          disposalProceeds: parseAmountInput(proceeds),
          gainLossAccountId,
          notes,
        }),
      });
      showToast(t.auditUx.assetSavedToast, "success");
      onDisposed();
      onClose();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setBusy(false);
    }
  };

  return (
    <ModalShell
      open={Boolean(asset)}
      onClose={onClose}
      size="md"
      closeLabel={t.companies.cancel}
      title={<span>{t.fixedAssets.disposeTitle}: <span className="font-mono-num text-[#1e3a8a]">{asset.assetCode}</span></span>}
      bodyClassName="overflow-y-auto overflow-x-visible"
      footer={
        <>
          <button type="button" onClick={onClose} className="h-9 px-3 rounded-md border border-[#cbd5e1] bg-white">{t.companies.cancel}</button>
          <button type="submit" form="asset-dispose-form" disabled={busy} className="h-9 px-4 rounded-md bg-[#b91c1c] text-white font-semibold disabled:opacity-50">{t.fixedAssets.disposeBtn}</button>
        </>
      }
    >
      <form id="asset-dispose-form" onSubmit={handleSubmit} className="space-y-3">
        <div className="p-2.5 rounded bg-[#f8fafc] border border-[#e2e8f0] flex justify-between">
          <span>{t.fixedAssets.totalNbv}:</span>
          <strong className="font-mono-num">{formatIdr(asset.currentBookValue)}</strong>
        </div>

        {error && <AlertBanner tone="error">{error}</AlertBanner>}

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label htmlFor="disp-date" className="block font-medium mb-1">{t.fixedAssets.disposalDate}</label>
            <input id="disp-date" type="date" required autoFocus value={disposalDate} onChange={(e) => setDisposalDate(e.target.value)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md font-mono-num" />
          </div>
          <div>
            <label htmlFor="disp-proceeds" className="block font-medium mb-1">{t.fixedAssets.proceedsAmt}</label>
            <AmountInput id="disp-proceeds" value={proceeds} onChange={setProceeds} className="w-full h-9 px-2 text-right font-mono-num border border-[#cbd5e1] rounded-md bg-white" />
          </div>
          <div>
            <label htmlFor="disp-proc-acc" className="block font-medium mb-1">{t.fixedAssets.proceedsAcc}</label>
            <AccountCombobox id="disp-proc-acc" size="md" accounts={cashBankAccs} value={proceedsAccountId} onChange={setProceedsAccountId} language={language} className="w-full" />
          </div>
          <div>
            <label htmlFor="disp-gl-acc" className="block font-medium mb-1">{t.fixedAssets.gainLossAcc}</label>
            <AccountCombobox id="disp-gl-acc" size="md" accounts={gainLossAccs} value={gainLossAccountId} onChange={setGainLossAccountId} language={language} className="w-full" />
          </div>
        </div>

        <div>
          <label htmlFor="disp-notes" className="block font-medium mb-1">{t.journals.description}</label>
          <input id="disp-notes" type="text" placeholder={t.journals.description} value={notes} onChange={(e) => setNotes(e.target.value)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md" />
        </div>

        <div className="p-2.5 rounded bg-[#eff6ff] border border-[#bfdbfe] flex justify-between">
          <span>{t.fixedAssets.estGainLoss}:</span>
          <strong className={`font-mono-num ${estGain < 0 ? "text-[#b91c1c]" : "text-[#0f766e]"}`}>{formatIdr(estGain)}</strong>
        </div>
      </form>
    </ModalShell>
  );
}
