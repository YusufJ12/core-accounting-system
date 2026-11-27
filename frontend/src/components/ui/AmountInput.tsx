"use client";

import React from "react";
import { formatIdrInputLive, numberToIdrInput, parseAmountInput } from "@/lib/format";

interface Props {
  value: string;
  onChange: (formatted: string) => void;
  ariaLabel: string;
  placeholder?: string;
  onKeyDown?: (e: React.KeyboardEvent<HTMLInputElement>) => void;
  className?: string;
}

export function AmountInput({
  value,
  onChange,
  ariaLabel,
  placeholder = "0",
  onKeyDown,
  className = "w-32 h-8 px-2 text-right font-mono-num border border-[#cbd5e1] rounded bg-white",
}: Props) {
  return (
    <input
      type="text"
      inputMode="decimal"
      aria-label={ariaLabel}
      placeholder={placeholder}
      value={value}
      onKeyDown={onKeyDown}
      onChange={(e) => onChange(formatIdrInputLive(e.target.value))}
      onPaste={(e) => {
        const pasted = e.clipboardData.getData("text");
        if (!pasted) return;
        e.preventDefault();
        const parsed = parseAmountInput(pasted);
        onChange(parsed > 0 ? numberToIdrInput(parsed) : "");
      }}
      className={className}
    />
  );
}
