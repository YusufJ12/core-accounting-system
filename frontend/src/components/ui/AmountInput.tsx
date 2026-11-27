"use client";

import React from "react";
import { formatIdrInputLive, numberToIdrInput, parseAmountInput } from "@/lib/format";

interface Props {
  id?: string;
  name?: string;
  value: string;
  onChange: (formatted: string) => void;
  ariaLabel?: string;
  placeholder?: string;
  disabled?: boolean;
  required?: boolean;
  onKeyDown?: (e: React.KeyboardEvent<HTMLInputElement>) => void;
  className?: string;
}

export function AmountInput({
  id,
  name,
  value,
  onChange,
  ariaLabel,
  placeholder = "0",
  disabled = false,
  required = false,
  onKeyDown,
  className = "w-32 h-8 px-2 text-right font-mono-num border border-[#cbd5e1] rounded bg-white disabled:bg-[#f8fafc] disabled:text-[#64748b]",
}: Props) {
  return (
    <input
      id={id}
      name={name}
      type="text"
      inputMode="decimal"
      aria-label={ariaLabel}
      placeholder={placeholder}
      disabled={disabled}
      required={required}
      autoCorrect="off"
      autoCapitalize="none"
      spellCheck={false}
      value={value}
      onKeyDown={onKeyDown}
      onChange={(e) => onChange(formatIdrInputLive(e.target.value))}
      onPaste={(e) => {
        if (disabled) return;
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
