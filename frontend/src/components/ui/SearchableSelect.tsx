"use client";

import React, { useEffect, useId, useMemo, useRef, useState } from "react";
import { ChevronDown, X } from "lucide-react";
import { useFloatingDropdown } from "@/components/ui/useFloatingDropdown";
import { isImeComposingKey } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type { Language } from "@/types/accounting";

export interface SearchSelectOption {
  value: string;
  label: string;
  code?: string;
  searchText?: string;
}

interface Props {
  id?: string;
  options: SearchSelectOption[];
  value: string;
  onChange: (value: string) => void;
  language: Language;
  placeholder?: string;
  ariaLabel?: string;
  allowEmpty?: boolean;
  emptyLabel?: string;
  disabled?: boolean;
  required?: boolean;
  size?: "sm" | "md";
  className?: string;
  dropdownMinWidth?: number;
}

/** Single-option searchable combobox with viewport-aware floating listbox and IME-safe Enter selection. */
export function SearchableSelect({
  id,
  options,
  value,
  onChange,
  language,
  placeholder,
  ariaLabel,
  allowEmpty = false,
  emptyLabel,
  disabled = false,
  required = false,
  size = "sm",
  className = "w-full",
  dropdownMinWidth = 220,
}: Props) {
  const t = getDictionary(language);
  const listboxId = useId();
  const wrapRef = useRef<HTMLDivElement>(null);
  const inputRef = useRef<HTMLInputElement>(null);

  const selected = useMemo(
    () => options.find((o) => o.value === value) ?? null,
    [options, value]
  );

  const [open, setOpen] = useState(false);
  const [query, setQuery] = useState("");
  const [activeIdx, setActiveIdx] = useState(0);
  const floatingStyle = useFloatingDropdown(open, wrapRef, dropdownMinWidth);

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase();
    if (!q) return options;
    return options.filter((o) => {
      const hay = `${o.code ?? ""} ${o.label} ${o.searchText ?? ""}`.toLowerCase();
      return hay.includes(q);
    });
  }, [options, query]);

  useEffect(() => {
    if (!open) return;
    const onDocClick = (e: MouseEvent) => {
      if (wrapRef.current && !wrapRef.current.contains(e.target as Node)) {
        setOpen(false);
        setQuery("");
      }
    };
    document.addEventListener("mousedown", onDocClick);
    return () => document.removeEventListener("mousedown", onDocClick);
  }, [open]);

  const pick = (nextVal: string) => {
    onChange(nextVal);
    setOpen(false);
    setQuery("");
  };

  const handleKeyDown = (e: React.KeyboardEvent<HTMLInputElement>) => {
    if (isImeComposingKey(e)) return;
    if (e.key === "ArrowDown") {
      e.preventDefault();
      if (!open) setOpen(true);
      setActiveIdx((i) => Math.min(Math.max(filtered.length - 1, 0), i + 1));
    } else if (e.key === "ArrowUp") {
      e.preventDefault();
      setActiveIdx((i) => Math.max(0, i - 1));
    } else if (e.key === "Enter" && open) {
      e.preventDefault();
      e.stopPropagation();
      const chosen = filtered[activeIdx];
      if (chosen) pick(chosen.value);
    } else if (e.key === "Escape" && open) {
      e.preventDefault();
      e.stopPropagation();
      setOpen(false);
      setQuery("");
    }
  };

  const formatOption = (o: SearchSelectOption) => (o.code ? `${o.code} - ${o.label}` : o.label);
  const displayValue = open
    ? query
    : selected
    ? formatOption(selected)
    : allowEmpty && !value && emptyLabel
    ? emptyLabel
    : "";

  const heightCls = size === "md" ? "h-9 rounded-md" : "h-8 rounded";

  return (
    <div ref={wrapRef} className={`relative ${className}`}>
      <div className="relative flex items-center">
        <input
          id={id}
          ref={inputRef}
          type="text"
          role="combobox"
          aria-controls={listboxId}
          aria-expanded={open}
          aria-autocomplete="list"
          aria-label={ariaLabel}
          disabled={disabled}
          required={required && !value && !open}
          autoCorrect="off"
          autoCapitalize="none"
          spellCheck={false}
          value={displayValue}
          placeholder={placeholder ?? t.picker.searchPlaceholder}
          onFocus={() => {
            if (disabled) return;
            setOpen(true);
            setQuery("");
            setActiveIdx(0);
          }}
          onChange={(e) => {
            setOpen(true);
            setQuery(e.target.value);
            setActiveIdx(0);
          }}
          onKeyDown={handleKeyDown}
          className={`w-full ${heightCls} pl-2.5 pr-11 text-xs border border-[#cbd5e1] bg-white text-[#0f172a] truncate disabled:bg-[#f8fafc] disabled:text-[#64748b]`}
        />
        <div className="absolute right-1 flex items-center gap-0.5">
          {allowEmpty && value && !disabled && (
            <button
              type="button"
              tabIndex={-1}
              aria-label={t.ux.clearSelection}
              onClick={() => pick("")}
              className="p-0.5 text-[#64748b] hover:text-[#0f172a]"
            >
              <X className="w-3 h-3" aria-hidden="true" />
            </button>
          )}
          <button
            type="button"
            tabIndex={-1}
            aria-hidden="true"
            disabled={disabled}
            onClick={() => {
              if (disabled) return;
              setOpen((v) => !v);
              inputRef.current?.focus();
            }}
            className="p-0.5 text-[#64748b]"
          >
            <ChevronDown className="w-3.5 h-3.5" />
          </button>
        </div>
      </div>

      {open && (
        <ul
          id={listboxId}
          role="listbox"
          style={floatingStyle}
          className="max-h-56 overflow-y-auto rounded-md border border-[#cbd5e1] bg-white py-1 shadow-md text-xs"
        >
          {allowEmpty && emptyLabel && (
            <li
              role="option"
              aria-selected={value === ""}
              onMouseDown={(e) => {
                e.preventDefault();
                pick("");
              }}
              className="cursor-pointer px-2.5 py-1.5 text-[#475569] hover:bg-[#f1f5f9]"
            >
              {emptyLabel}
            </li>
          )}
          {filtered.length === 0 ? (
            <li className="px-2.5 py-2 text-[#64748b]">{t.picker.noMatch}</li>
          ) : (
            filtered.map((opt, idx) => (
              <li
                key={opt.value}
                role="option"
                aria-selected={opt.value === value}
                onMouseEnter={() => setActiveIdx(idx)}
                onMouseDown={(e) => {
                  e.preventDefault();
                  pick(opt.value);
                }}
                className={`cursor-pointer px-2.5 py-1.5 flex items-center gap-2 ${
                  idx === activeIdx
                    ? "bg-[#eff6ff] text-[#1e3a8a] font-medium"
                    : opt.value === value
                    ? "bg-[#f8fafc] font-medium text-[#0f172a]"
                    : "text-[#0f172a] hover:bg-[#f8fafc]"
                }`}
              >
                {opt.code && <span className="font-mono-num font-semibold text-[#1e3a8a] shrink-0">{opt.code}</span>}
                <span className="truncate">{opt.label}</span>
              </li>
            ))
          )}
        </ul>
      )}
    </div>
  );
}
