"use client";

import React, { useEffect, useId, useMemo, useRef, useState } from "react";
import { Building2, Check, Search, X } from "lucide-react";
import { useFloatingDropdown } from "@/components/ui/useFloatingDropdown";
import { isImeComposingKey } from "@/lib/format";
import { getDictionary } from "@/i18n";
import type { CompanyDto, CompanyRole, Language, UserOriginType } from "@/types/accounting";

export interface CompanyAccessItem {
  companyId: string;
  companyRole: CompanyRole;
}

interface Props {
  companies: CompanyDto[];
  originType: UserOriginType;
  value: CompanyAccessItem[];
  onChange: (next: CompanyAccessItem[]) => void;
  language: Language;
  idPrefix?: string;
}

/** Select2-style multi-company picker with per-company role selector and accessible remove buttons. */
export function CompanyAccessMultiSelect({
  companies,
  originType,
  value,
  onChange,
  language,
  idPrefix = "u-comp",
}: Props) {
  const t = getDictionary(language);
  const listboxId = useId();
  const searchWrapRef = useRef<HTMLDivElement>(null);
  const inputRef = useRef<HTMLInputElement>(null);

  const [open, setOpen] = useState(false);
  const [query, setQuery] = useState("");
  const [activeIdx, setActiveIdx] = useState(0);
  const floatingStyle = useFloatingDropdown(open, searchWrapRef, 300);

  const defaultRole: CompanyRole = originType === "ExternalClient" ? "ClientInput" : "FirmAccountant";
  const selectedIds = useMemo(() => new Set(value.map((v) => v.companyId)), [value]);
  const companyMap = useMemo(() => new Map(companies.map((c) => [c.id, c])), [companies]);

  const unassigned = useMemo(
    () => companies.filter((c) => !selectedIds.has(c.id)),
    [companies, selectedIds]
  );

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase();
    if (!q) return unassigned;
    return unassigned.filter((c) =>
      `${c.code} ${c.name} ${c.nameZh ?? ""} ${c.npwp} ${c.city}`.toLowerCase().includes(q)
    );
  }, [unassigned, query]);

  useEffect(() => {
    if (!open) return;
    const onDocClick = (e: MouseEvent) => {
      if (searchWrapRef.current && !searchWrapRef.current.contains(e.target as Node)) {
        setOpen(false);
      }
    };
    document.addEventListener("mousedown", onDocClick);
    return () => document.removeEventListener("mousedown", onDocClick);
  }, [open]);

  const addCompany = (companyId: string) => {
    if (selectedIds.has(companyId)) return;
    onChange([...value, { companyId, companyRole: defaultRole }]);
    setQuery("");
    setActiveIdx(0);
    inputRef.current?.focus();
  };

  const removeCompany = (companyId: string) => {
    onChange(value.filter((v) => v.companyId !== companyId));
  };

  const changeRole = (companyId: string, companyRole: CompanyRole) => {
    onChange(value.map((v) => (v.companyId === companyId ? { ...v, companyRole } : v)));
  };

  const selectAll = () => {
    if (unassigned.length === 0) return;
    const added = unassigned.map((c) => ({ companyId: c.id, companyRole: defaultRole }));
    onChange([...value, ...added]);
    setOpen(false);
    setQuery("");
  };

  const clearAll = () => {
    onChange([]);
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
      if (chosen) addCompany(chosen.id);
    } else if (e.key === "Escape" && open) {
      e.preventDefault();
      e.stopPropagation();
      setOpen(false);
      setQuery("");
    }
  };

  return (
    <fieldset className="border border-[#e2e8f0] rounded-md p-3 space-y-2.5">
      <legend className="px-1 font-semibold text-[#334155]">
        {t.users.accessList} ({value.length})
      </legend>

      <div className="flex flex-wrap items-center gap-2">
        <div ref={searchWrapRef} className="relative flex-1 min-w-[220px]">
          <div className="relative flex items-center">
            <Search className="w-3.5 h-3.5 text-[#64748b] absolute left-2.5 pointer-events-none" aria-hidden="true" />
            <input
              id={`${idPrefix}-search`}
              ref={inputRef}
              type="text"
              role="combobox"
              aria-controls={listboxId}
              aria-expanded={open}
              aria-autocomplete="list"
              aria-label={t.picker.searchCompanyAccess}
              disabled={companies.length === 0}
              autoCorrect="off"
              autoCapitalize="none"
              spellCheck={false}
              value={query}
              placeholder={t.picker.searchCompanyAccess}
              onFocus={() => {
                setOpen(true);
                setActiveIdx(0);
              }}
              onChange={(e) => {
                setOpen(true);
                setQuery(e.target.value);
                setActiveIdx(0);
              }}
              onKeyDown={handleKeyDown}
              className="w-full h-8 pl-8 pr-2.5 text-xs border border-[#cbd5e1] rounded-md bg-white text-[#0f172a] disabled:bg-[#f8fafc]"
            />
          </div>

          {open && (
            <ul
              id={listboxId}
              role="listbox"
              style={floatingStyle}
              className="max-h-52 overflow-y-auto rounded-md border border-[#cbd5e1] bg-white py-1 shadow-md text-xs"
            >
              {filtered.length === 0 ? (
                <li className="px-2.5 py-2 text-[#64748b]">{t.picker.noMatch}</li>
              ) : (
                filtered.map((c, idx) => (
                  <li
                    key={c.id}
                    role="option"
                    aria-selected={false}
                    onMouseEnter={() => setActiveIdx(idx)}
                    onMouseDown={(e) => {
                      e.preventDefault();
                      addCompany(c.id);
                    }}
                    className={`cursor-pointer px-2.5 py-1.5 flex items-center justify-between gap-2 ${
                      idx === activeIdx ? "bg-[#eff6ff] text-[#1e3a8a] font-medium" : "text-[#0f172a] hover:bg-[#f8fafc]"
                    }`}
                  >
                    <div className="min-w-0 flex items-center gap-2">
                      <span className="font-mono-num font-semibold text-[#1e3a8a] shrink-0">{c.code}</span>
                      <span className="truncate">{language === "zh" && c.nameZh ? c.nameZh : c.name}</span>
                    </div>
                    <span className="text-[11px] font-mono-num text-[#64748b] shrink-0">{c.npwp}</span>
                  </li>
                ))
              )}
            </ul>
          )}
        </div>

        <button
          type="button"
          disabled={unassigned.length === 0}
          onClick={selectAll}
          className="inline-flex items-center gap-1 h-8 px-2.5 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] disabled:opacity-50 text-[11px] font-medium text-[#0f172a]"
        >
          <Check className="w-3 h-3 text-[#1e3a8a]" aria-hidden="true" />
          <span>{t.picker.selectAllCompanies}</span>
        </button>

        {value.length > 0 && (
          <button
            type="button"
            onClick={clearAll}
            className="h-8 px-2.5 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-[11px] font-medium text-[#475569]"
          >
            {t.picker.clearAllCompanies}
          </button>
        )}
      </div>

      {companies.length === 0 ? (
        <p className="text-[11px] text-[#64748b] py-1">{t.picker.noCompaniesAvailable}</p>
      ) : value.length === 0 ? (
        <p className="text-[11px] text-[#64748b] py-1">{t.picker.noCompanySelectedHint}</p>
      ) : (
        <div className="max-h-44 overflow-y-auto space-y-1.5 pr-0.5">
          {value.map((item) => {
            const c = companyMap.get(item.companyId);
            const labelText = c ? (language === "zh" && c.nameZh ? c.nameZh : c.name) : item.companyId;
            const roleId = `${idPrefix}-role-${item.companyId}`;
            return (
              <div
                key={item.companyId}
                className="flex items-center justify-between gap-2 px-2.5 py-1.5 rounded-md bg-[#f8fafc] border border-[#e2e8f0]"
              >
                <label htmlFor={roleId} className="min-w-0 flex items-center gap-1.5 text-[#0f172a] truncate">
                  <Building2 className="w-3.5 h-3.5 text-[#1e3a8a] shrink-0" aria-hidden="true" />
                  {c && <span className="font-mono-num font-semibold text-[#1e3a8a] shrink-0">{c.code}</span>}
                  <span className="truncate">{labelText}</span>
                </label>
                <div className="flex items-center gap-1.5 shrink-0">
                  <select
                    id={roleId}
                    value={item.companyRole}
                    onChange={(e) => changeRole(item.companyId, e.target.value as CompanyRole)}
                    className="h-7 px-2 border border-[#cbd5e1] rounded bg-white text-[11px]"
                  >
                    {originType === "ExternalClient" ? (
                      <>
                        <option value="ClientInput">{t.roles.ClientInput}</option>
                        <option value="ClientViewer">{t.roles.ClientViewer}</option>
                      </>
                    ) : (
                      <option value="FirmAccountant">{t.roles.FirmAccountant}</option>
                    )}
                  </select>
                  <button
                    type="button"
                    aria-label={`${t.picker.removeCompanyAria} ${c?.code ?? labelText}`}
                    onClick={() => removeCompany(item.companyId)}
                    className="p-1 rounded border border-transparent hover:border-red-200 hover:bg-red-50 text-[#64748b] hover:text-[#b91c1c]"
                  >
                    <X className="w-3.5 h-3.5" aria-hidden="true" />
                  </button>
                </div>
              </div>
            );
          })}
        </div>
      )}
    </fieldset>
  );
}
