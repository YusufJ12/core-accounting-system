import type React from "react";

const idrFormatter = new Intl.NumberFormat("id-ID", {
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
});

export function formatIdr(amount: number): string {
  if (!Number.isFinite(amount)) return "0,00";
  if (amount < 0) {
    return `(${idrFormatter.format(Math.abs(amount))})`;
  }
  return idrFormatter.format(amount);
}

export function parseAmountInput(raw: string): number {
  const cleaned = raw.trim().replace(/\s+/g, "").replace(/[^0-9.,-]/g, "");
  if (!cleaned) return 0;

  let normalized = cleaned;
  const lastComma = cleaned.lastIndexOf(",");
  const lastDot = cleaned.lastIndexOf(".");

  if (lastComma > -1 && lastDot > -1) {
    normalized =
      lastComma > lastDot
        ? cleaned.replace(/\./g, "").replace(",", ".")
        : cleaned.replace(/,/g, "");
  } else if (lastComma > -1) {
    const parts = cleaned.split(",");
    const intPart = parts[0].replace(/^-/, "");
    const fracPart = parts[parts.length - 1];
    if (parts.length > 2 || (fracPart.length === 3 && intPart !== "" && intPart !== "0")) {
      normalized = cleaned.replace(/,/g, "");
    } else {
      normalized = cleaned.replace(",", ".");
    }
  } else if (lastDot > -1) {
    const parts = cleaned.split(".");
    const intPart = parts[0].replace(/^-/, "");
    const fracPart = parts[parts.length - 1];
    if (parts.length > 2 || (fracPart.length === 3 && intPart !== "" && intPart !== "0")) {
      normalized = cleaned.replace(/\./g, "");
    }
  }

  const n = Number(normalized);
  return Number.isFinite(n) ? Math.round(n * 10000) / 10000 : 0;
}

export function formatIdrInputLive(raw: string): string {
  const clean = raw.replace(/[^0-9,]/g, "");
  if (!clean) return "";
  const [intRaw, ...decRest] = clean.split(",");
  const intDigits = intRaw.replace(/^0+(?=\d)/, "");
  const formattedInt = intDigits.replace(/\B(?=(\d{3})+(?!\d))/g, ".");
  if (decRest.length > 0) {
    return `${formattedInt || "0"},${decRest.join("").slice(0, 4)}`;
  }
  return formattedInt;
}

export function numberToIdrInput(amount: number): string {
  if (!Number.isFinite(amount) || amount <= 0) return "";
  const fixed = Math.round(amount * 10000) / 10000;
  const [intPart, decPart] = String(fixed).split(".");
  const formattedInt = intPart.replace(/\B(?=(\d{3})+(?!\d))/g, ".");
  return decPart ? `${formattedInt},${decPart}` : formattedInt;
}

export function defaultDateForFiscalYear(fiscalYear: number): string {
  const now = new Date();
  const y = now.getFullYear();
  if (y === fiscalYear) {
    const m = String(now.getMonth() + 1).padStart(2, "0");
    const d = String(now.getDate()).padStart(2, "0");
    return `${y}-${m}-${d}`;
  }
  return y > fiscalYear ? `${fiscalYear}-12-31` : `${fiscalYear}-01-01`;
}

export function isImeComposingKey(e: React.KeyboardEvent<HTMLElement>): boolean {
  return e.nativeEvent.isComposing || e.keyCode === 229;
}
