"use client";

import React, { useState } from "react";
import { ModalShell } from "@/components/ui/ModalShell";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { AmountInput } from "@/components/ui/AmountInput";
import { apiFetch } from "@/lib/api";
import { formatIdr, numberToIdrInput, parseAmountInput } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type { InventoryClosingDto, Language } from "@/types/accounting";

interface Props {
  item: InventoryClosingDto | null;
  companyId: string;
  language: Language;
  onClose: () => void;
  onSaved: () => void;
}

export function InventoryClosingEditDialog({ item, companyId, language, onClose, onSaved }: Props) {
  const t = getDictionary(language);
  const [endingStock, setEndingStock] = useState(item ? numberToIdrInput(item.endingStockValue) : "");
  const [notes, setNotes] = useState(item?.notes ?? "");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  if (!item) return null;

  const previewDelta = parseAmountInput(endingStock) - item.openingBookValue;

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setError("");
    try {
      await apiFetch(`/inventory-closings/${item.id}`, {
        method: "PUT",
        companyId,
        body: JSON.stringify({ endingStockValue: parseAmountInput(endingStock), notes }),
      });
      onSaved();
      onClose();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setBusy(false);
    }
  };

  return (
    <ModalShell
      open
      onClose={onClose}
      size="md"
      closeLabel={t.companies.cancel}
      title={`${t.crud.editInvTitle}: ${item.inventoryAccountCode} (${item.closingDate})`}
      footer={
        <>
          <button type="button" onClick={onClose} className="h-9 px-3 rounded-md border border-[#cbd5e1] bg-white">{t.companies.cancel}</button>
          <button type="submit" form="inv-edit-form" disabled={busy} className="h-9 px-4 rounded-md bg-[#1e3a8a] text-white font-semibold disabled:opacity-50">{t.polish.saveBtn}</button>
        </>
      }
    >
      <form id="inv-edit-form" onSubmit={handleSubmit} className="space-y-3 text-xs">
        {error && <AlertBanner tone="error">{error}</AlertBanner>}
        <div className="p-2.5 rounded bg-[#f8fafc] border border-[#e2e8f0] space-y-1">
          <div>{t.inventoryClosing.invAccount}: <strong>{item.inventoryAccountCode} - {language === "zh" ? item.inventoryAccountNameZh : item.inventoryAccountNameId}</strong></div>
          <div>{t.inventoryClosing.bookVal}: <strong className="font-mono-num">{formatIdr(item.openingBookValue)}</strong></div>
          <div>{t.inventoryClosing.estAdjustment}: <strong className={`font-mono-num ${previewDelta < 0 ? "text-[#b91c1c]" : "text-[#0f766e]"}`}>{formatIdr(previewDelta)}</strong></div>
        </div>
        <div>
          <label htmlFor="ice-val" className="block font-medium mb-1">{t.inventoryClosing.endingVal}</label>
          <AmountInput id="ice-val" required value={endingStock} onChange={setEndingStock} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md text-right font-mono-num bg-white" />
        </div>
        <div>
          <label htmlFor="ice-notes" className="block font-medium mb-1">{t.crud.invNotesLabel}</label>
          <input id="ice-notes" type="text" value={notes} onChange={(e) => setNotes(e.target.value)} placeholder={t.crud.invNotesPlaceholder} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md bg-white" />
        </div>
      </form>
    </ModalShell>
  );
}
