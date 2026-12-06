"use client";

import React, { useId } from "react";

interface Props {
  checked: boolean;
  onChange: (checked: boolean) => void;
  label: string;
  title?: string;
  compact?: boolean;
}

export function ToggleSwitch({ checked, onChange, label, title, compact = false }: Props) {
  const labelId = useId();

  return (
    <div
      title={title}
      onClick={() => onChange(!checked)}
      className={`inline-flex items-center gap-2 rounded-md border border-[#cbd5e1] bg-white cursor-pointer select-none hover:border-[#94a3b8] transition-colors ${
        compact ? "h-7 px-2 text-[11px]" : "h-8 px-2.5 text-xs"
      }`}
    >
      <button
        type="button"
        role="switch"
        aria-checked={checked}
        aria-labelledby={labelId}
        onClick={(e) => {
          e.stopPropagation();
          onChange(!checked);
        }}
        className={`relative inline-flex h-4 w-8 shrink-0 items-center rounded-full transition-colors focus:outline-none focus:ring-2 focus:ring-[#1e3a8a]/30 ${
          checked ? "bg-[#1e3a8a]" : "bg-[#cbd5e1]"
        }`}
      >
        <span
          className={`inline-block h-3 w-3 transform rounded-full bg-white shadow-xs transition-transform ${
            checked ? "translate-x-4.5" : "translate-x-0.5"
          }`}
        />
      </button>
      <span id={labelId} className="font-medium text-[#334155] whitespace-nowrap">
        {label}
      </span>
    </div>
  );
}
