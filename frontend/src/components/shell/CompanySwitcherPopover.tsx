"use client";

import React, { useEffect, useId, useMemo, useRef, useState } from "react";
import { Building2, Check, ChevronsUpDown, Search, X } from "lucide-react";
import { isImeComposingKey } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type { CompanyDto, Language } from "@/types/accounting";

interface Props {
  companies: CompanyDto[];
  activeCompany: CompanyDto | null;
  activeCompanyId: string | null;
  language: Language;
  isExternalClient: boolean;
  onSelectCompany: (companyId: string) => void;
}

export function CompanySwitcherPopover({
  companies,
  activeCompany,
  activeCompanyId,
  language,
  isExternalClient,
  onSelectCompany,
}: Props) {
  const t = getDictionary(language);
  const listboxId = useId();
  const wrapRef = useRef<HTMLDivElement>(null);
  const triggerRef = useRef<HTMLButtonElement>(null);
  const searchRef = useRef<HTMLInputElement>(null);

  const [open, setOpen] = useState(false);
  const [query, setQuery] = useState("");
  const [highlightIdx, setHighlightIdx] = useState(0);

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase();
    if (!q) return companies;
    return companies.filter(
      (c) =>
        c.code.toLowerCase().includes(q) ||
        c.name.toLowerCase().includes(q) ||
        (c.nameZh ?? "").toLowerCase().includes(q) ||
        c.npwp.toLowerCase().includes(q) ||
        (c.city ?? "").toLowerCase().includes(q)
    );
  }, [companies, query]);

  useEffect(() => {
    if (!open) return;
    const onDocMouseDown = (e: MouseEvent) => {
      if (wrapRef.current && !wrapRef.current.contains(e.target as Node)) {
        setOpen(false);
        setQuery("");
      }
    };
    document.addEventListener("mousedown", onDocMouseDown);
    return () => document.removeEventListener("mousedown", onDocMouseDown);
  }, [open]);

  if (companies.length === 0) return null;

  const displayName = (c: CompanyDto) => (language === "zh" && c.nameZh ? c.nameZh : c.name);

  if (isExternalClient && companies.length === 1 && activeCompany) {
    return (
      <div data-tour="shell-company-switcher" className="inline-flex items-center gap-1.5 h-8 px-2 bg-[#f8fafc] border border-[#e2e8f0] rounded-md text-xs font-medium text-[#0f172a] max-w-[96px] sm:max-w-[240px] min-w-0">
        <Building2 className="w-3.5 h-3.5 text-[#1e3a8a] shrink-0" aria-hidden="true" />
        <span className="font-mono-num text-[#1e3a8a] font-semibold shrink-0">{activeCompany.code}</span>
        <span className="truncate hidden sm:inline">{displayName(activeCompany)}</span>
      </div>
    );
  }

  const closeAndFocusTrigger = () => {
    setOpen(false);
    setQuery("");
    triggerRef.current?.focus();
  };

  const handleSelect = (companyId: string) => {
    onSelectCompany(companyId);
    closeAndFocusTrigger();
  };

  const handleKeyDown = (e: React.KeyboardEvent<HTMLInputElement>) => {
    if (isImeComposingKey(e)) return;
    if (e.key === "ArrowDown") {
      e.preventDefault();
      setHighlightIdx((i) => Math.min(Math.max(filtered.length - 1, 0), i + 1));
    } else if (e.key === "ArrowUp") {
      e.preventDefault();
      setHighlightIdx((i) => Math.max(0, i - 1));
    } else if (e.key === "Enter") {
      e.preventDefault();
      const item = filtered[highlightIdx];
      if (item) handleSelect(item.id);
    } else if (e.key === "Escape") {
      e.preventDefault();
      e.stopPropagation();
      closeAndFocusTrigger();
    }
  };

  return (
    <div ref={wrapRef} data-tour="shell-company-switcher" className="relative min-w-0">
      <button
        ref={triggerRef}
        type="button"
        aria-haspopup="listbox"
        aria-expanded={open}
        aria-controls={listboxId}
        aria-label={t.nav.companySelector}
        onClick={() => {
          const next = !open;
          setOpen(next);
          if (next) {
            setQuery("");
            const currentIdx = Math.max(
              0,
              companies.findIndex((c) => c.id === activeCompanyId)
            );
            setHighlightIdx(currentIdx);
            window.setTimeout(() => searchRef.current?.focus(), 0);
          }
        }}
        className={`h-8 inline-flex items-center justify-between gap-1 sm:gap-2 px-1.5 sm:px-2.5 rounded-md border text-xs transition-colors max-w-[96px] sm:max-w-[230px] lg:max-w-[290px] min-w-0 ${
          open
            ? "border-[#1e3a8a] bg-[#eff6ff] text-[#0f172a]"
            : "border-[#cbd5e1] bg-white text-[#0f172a] hover:bg-[#f8fafc]"
        }`}
      >
        <span className="inline-flex items-center gap-1.5 min-w-0">
          <Building2 className="w-3.5 h-3.5 text-[#1e3a8a] shrink-0" aria-hidden="true" />
          <span className="font-mono-num font-semibold text-[#1e3a8a] shrink-0">
            {activeCompany?.code ?? "-"}
          </span>
          <span className="truncate font-medium hidden sm:inline">
            {activeCompany ? displayName(activeCompany) : t.nav.companySelector}
          </span>
        </span>
        <ChevronsUpDown className="w-3.5 h-3.5 text-[#64748b] shrink-0" aria-hidden="true" />
      </button>

      {open && (
        <div className="absolute left-0 top-full mt-1.5 w-80 sm:w-96 max-w-[calc(100vw-1.5rem)] rounded-md border border-[#cbd5e1] bg-white shadow-lg z-50 overflow-hidden">
          <div className="p-2 border-b border-[#e2e8f0] bg-[#f8fafc]">
            <div className="relative flex items-center">
              <Search className="w-3.5 h-3.5 text-[#64748b] absolute left-2.5 pointer-events-none" aria-hidden="true" />
              <input
                ref={searchRef}
                type="text"
                role="combobox"
                aria-expanded={true}
                aria-controls={listboxId}
                aria-autocomplete="list"
                aria-label={t.shell.searchCompanyPlaceholder}
                placeholder={t.shell.searchCompanyPlaceholder}
                value={query}
                onChange={(e) => {
                  setQuery(e.target.value);
                  setHighlightIdx(0);
                }}
                onKeyDown={handleKeyDown}
                className="w-full h-8 pl-8 pr-7 text-xs border border-[#cbd5e1] rounded-md bg-white text-[#0f172a]"
              />
              {query && (
                <button
                  type="button"
                  aria-label={t.ux.clearSelection}
                  onClick={() => {
                    setQuery("");
                    setHighlightIdx(0);
                    searchRef.current?.focus();
                  }}
                  className="absolute right-1.5 p-0.5 text-[#64748b] hover:text-[#0f172a]"
                >
                  <X className="w-3.5 h-3.5" aria-hidden="true" />
                </button>
              )}
            </div>
          </div>

          <ul id={listboxId} role="listbox" className="max-h-64 overflow-y-auto py-1 text-xs">
            {filtered.length === 0 ? (
              <li className="px-3 py-4 text-center text-[#64748b]">{t.shell.noCompanyFound}</li>
            ) : (
              filtered.map((c, idx) => {
                const isSelected = c.id === activeCompanyId;
                const isHighlighted = idx === highlightIdx;
                return (
                  <li key={c.id} role="option" aria-selected={isSelected}>
                    <button
                      type="button"
                      onMouseEnter={() => setHighlightIdx(idx)}
                      onClick={() => handleSelect(c.id)}
                      className={`w-full px-3 py-2 text-left flex items-start justify-between gap-2 transition-colors ${
                        isSelected
                          ? "bg-[#eff6ff] text-[#1e3a8a]"
                          : isHighlighted
                          ? "bg-[#f8fafc] text-[#0f172a]"
                          : "text-[#0f172a]"
                      }`}
                    >
                      <span className="min-w-0">
                        <span className="flex items-center gap-1.5">
                          <span className="font-mono-num font-semibold text-[#1e3a8a] shrink-0">{c.code}</span>
                          <span className="font-medium truncate">{displayName(c)}</span>
                          {c.pendingReviewCount > 0 && (
                            <span
                              title={t.onboarding.pendingBadgeTitle}
                              className="px-1.5 py-0.5 rounded bg-[#fffbeb] border border-[#fde68a] text-[#b45309] text-[10px] font-mono-num font-semibold shrink-0"
                            >
                              {c.pendingReviewCount}
                            </span>
                          )}
                        </span>
                        <span className="block text-[11px] text-[#64748b] font-mono-num truncate mt-0.5">
                          {c.npwp}
                          {c.city ? ` | ${c.city}` : ""}
                        </span>
                      </span>
                      {isSelected && <Check className="w-4 h-4 text-[#1e3a8a] shrink-0 mt-0.5" aria-hidden="true" />}
                    </button>
                  </li>
                );
              })
            )}
          </ul>

          <div className="px-3 py-1.5 border-t border-[#e2e8f0] bg-[#f8fafc] text-[11px] text-[#475569] flex items-center justify-between">
            <span>{t.shell.companiesCount}</span>
            <span className="font-mono-num font-semibold text-[#0f172a]">
              {filtered.length}/{companies.length}
            </span>
          </div>
        </div>
      )}
    </div>
  );
}
