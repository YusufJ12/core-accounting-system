"use client";

import React from "react";

interface Props {
  label: string;
  optionalTag: string;
  aiTag: string;
  autoFillLabel: string;
  translatingLabel: string;
  placeholder: string;
  nameId: string;
  value: string;
  translating: boolean;
  showAiBadge: boolean;
  errorText?: string;
  onChange: (nextVal: string) => void;
  onAutoFill: () => void;
}

export function AccountNameZhField({
  label,
  optionalTag,
  aiTag,
  autoFillLabel,
  translatingLabel,
  placeholder,
  nameId,
  value,
  translating,
  showAiBadge,
  errorText,
  onChange,
  onAutoFill,
}: Props) {
  return (
    <div>
      <div className="flex items-center justify-between mb-1 gap-2">
        <label htmlFor="acc-name-zh" className="font-medium text-[#334155] flex items-center gap-1.5">
          <span>{label}</span>
          <span className="text-[11px] font-normal text-[#64748b]">{optionalTag}</span>
          {showAiBadge && (
            <span className="px-1.5 py-0.2 rounded bg-[#eff6ff] border border-[#bfdbfe] text-[10px] font-semibold text-[#1e3a8a]">
              {aiTag}
            </span>
          )}
        </label>
        <button
          type="button"
          onClick={onAutoFill}
          disabled={!nameId.trim() || translating}
          className="text-[11px] text-[#1e3a8a] hover:underline disabled:opacity-40"
        >
          {translating ? translatingLabel : autoFillLabel}
        </button>
      </div>
      <input
        id="acc-name-zh"
        value={value}
        onChange={(e) => onChange(e.target.value)}
        placeholder={placeholder}
        className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md"
      />
      {errorText && (
        <p className="mt-1 text-[11px] text-[#b91c1c] leading-snug">{errorText}</p>
      )}
    </div>
  );
}
