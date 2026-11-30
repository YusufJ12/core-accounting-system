"use client";

import React from "react";
import { Pencil, Trash2 } from "lucide-react";
import { getDictionary } from "@/i18n";
import type {
  AccountTypeDto,
  FiscalDepreciationGroupDto,
  Language,
  SptAccountMappingDto,
  TaxRegulationDto,
} from "@/types/accounting";

function RowActionButtons({
  editLabel,
  deleteLabel,
  onEdit,
  onDelete,
  disableDelete = false,
}: {
  editLabel: string;
  deleteLabel: string;
  onEdit: () => void;
  onDelete: () => void;
  disableDelete?: boolean;
}) {
  return (
    <div className="inline-flex items-center justify-end gap-1.5">
      <button
        type="button"
        onClick={onEdit}
        className="inline-flex items-center gap-1 h-7 px-2 rounded border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-[#1e3a8a] font-medium"
      >
        <Pencil className="w-3 h-3" aria-hidden="true" />
        <span>{editLabel}</span>
      </button>
      {!disableDelete && (
        <button
          type="button"
          aria-label={deleteLabel}
          onClick={onDelete}
          className="inline-flex items-center justify-center h-7 w-7 rounded border border-red-200 bg-white hover:bg-red-50 text-[#b91c1c]"
        >
          <Trash2 className="w-3.5 h-3.5" aria-hidden="true" />
        </button>
      )}
    </div>
  );
}

export function TaxRegulationsTable({
  rows, language, isSupervisor, onEdit, onDelete,
}: { rows: TaxRegulationDto[]; language: Language; isSupervisor: boolean; onEdit: (r: TaxRegulationDto) => void; onDelete: (r: TaxRegulationDto) => void }) {
  const t = getDictionary(language);
  return (
    <div tabIndex={0} role="region" aria-label={t.masters.tabs.regulations} className="table-wrapper">
      <table className="fin-table fin-table-responsive">
        <thead>
          <tr>
            <th scope="col">{t.masters.ruleCode}</th>
            <th scope="col">{t.masters.ruleName}</th>
            <th scope="col">{t.masters.regRef}</th>
            <th scope="col">{t.masters.effectiveFrom}</th>
            <th scope="col">{t.masters.effectiveTo}</th>
            <th scope="col" className="text-right">{t.masters.rate}</th>
            <th scope="col" className="text-right">{t.masters.dppFactor}</th>
            {isSupervisor && <th scope="col" className="text-right">{t.masterUx.actionsCol}</th>}
          </tr>
        </thead>
        <tbody>
          {rows.map((r) => (
            <tr key={r.id}>
              <td data-label={t.masters.ruleCode} className="font-mono-num font-semibold text-[#1e3a8a]">{r.ruleCode}</td>
              <td data-label={t.masters.ruleName}>
                <div className="font-medium text-[#0f172a]">{language === "zh" ? r.nameZh : r.nameId}</div>
                {r.notes && <div className="text-[11px] text-[#475569]">{r.notes}</div>}
              </td>
              <td data-label={t.masters.regRef}>{r.regulationRef}</td>
              <td data-label={t.masters.effectiveFrom} className="font-mono-num">{r.effectiveFrom}</td>
              <td data-label={t.masters.effectiveTo} className="font-mono-num">{r.effectiveTo ?? <span className="text-[#0f766e] font-medium">{t.masters.ongoing}</span>}</td>
              <td data-label={t.masters.rate} className="text-right font-mono-num font-semibold">{r.standardRatePercent.toFixed(2)}%</td>
              <td data-label={t.masters.dppFactor} className="text-right font-mono-num">{r.dppFactorNumerator}/{r.dppFactorDenominator}</td>
              {isSupervisor && (
                <td data-label={t.masterUx.actionsCol} className="text-right">
                  <RowActionButtons editLabel={t.masterUx.editBtn} deleteLabel={`${t.crud.deleteBtn} ${r.ruleCode}`} onEdit={() => onEdit(r)} onDelete={() => onDelete(r)} />
                </td>
              )}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

export function DepreciationGroupsTable({
  rows, language, isSupervisor, onEdit, onDelete,
}: { rows: FiscalDepreciationGroupDto[]; language: Language; isSupervisor: boolean; onEdit: (g: FiscalDepreciationGroupDto) => void; onDelete: (g: FiscalDepreciationGroupDto) => void }) {
  const t = getDictionary(language);
  return (
    <div tabIndex={0} role="region" aria-label={t.masters.tabs.depreciation} className="table-wrapper">
      <table className="fin-table fin-table-responsive">
        <thead>
          <tr>
            <th scope="col">{t.coa.code}</th>
            <th scope="col">{t.masters.ruleName}</th>
            <th scope="col">{t.projects.category}</th>
            <th scope="col" className="text-right">{t.masters.usefulLife}</th>
            <th scope="col" className="text-right">{t.masters.slRate}</th>
            <th scope="col" className="text-right">{t.masters.dbRate}</th>
            <th scope="col">{t.masters.regRef}</th>
            {isSupervisor && <th scope="col" className="text-right">{t.masterUx.actionsCol}</th>}
          </tr>
        </thead>
        <tbody>
          {rows.map((g) => (
            <tr key={g.id}>
              <td data-label={t.coa.code} className="font-mono-num font-semibold text-[#1e3a8a]">{g.code}</td>
              <td data-label={t.masters.ruleName} className="font-medium text-[#0f172a]">{language === "zh" ? g.nameZh : g.nameId}</td>
              <td data-label={t.projects.category}>{t.masters.assetKinds[g.assetKind]}</td>
              <td data-label={t.masters.usefulLife} className="text-right font-mono-num">{g.usefulLifeYears}</td>
              <td data-label={t.masters.slRate} className="text-right font-mono-num">{g.straightLineRatePercent.toFixed(2)}%</td>
              <td data-label={t.masters.dbRate} className="text-right font-mono-num">{g.decliningBalanceRatePercent ? `${g.decliningBalanceRatePercent.toFixed(2)}%` : "-"}</td>
              <td data-label={t.masters.regRef} className="text-[11px] text-[#475569]">{g.regulationRef}</td>
              {isSupervisor && (
                <td data-label={t.masterUx.actionsCol} className="text-right">
                  <RowActionButtons editLabel={t.masterUx.editBtn} deleteLabel={`${t.crud.deleteBtn} ${g.code}`} onEdit={() => onEdit(g)} onDelete={() => onDelete(g)} />
                </td>
              )}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

export function AccountTypesTable({
  rows, language, isSupervisor, onEdit, onDelete,
}: { rows: AccountTypeDto[]; language: Language; isSupervisor: boolean; onEdit: (a: AccountTypeDto) => void; onDelete: (a: AccountTypeDto) => void }) {
  const t = getDictionary(language);
  return (
    <div tabIndex={0} role="region" aria-label={t.masters.tabs.accountTypes} className="table-wrapper">
      <table className="fin-table fin-table-responsive">
        <thead>
          <tr>
            <th scope="col">{t.coa.code}</th>
            <th scope="col">{t.coa.nameId}</th>
            <th scope="col">{t.coa.nameZh}</th>
            <th scope="col">{t.coa.normalBalance}</th>
            <th scope="col">{t.masterUx.reportSection}</th>
            <th scope="col">{t.coa.fiscalCategory}</th>
            <th scope="col">{t.coa.status}</th>
            {isSupervisor && <th scope="col" className="text-right">{t.masterUx.actionsCol}</th>}
          </tr>
        </thead>
        <tbody>
          {rows.map((at) => (
            <tr key={at.id} className={!at.isActive ? "opacity-60" : undefined}>
              <td data-label={t.coa.code} className="font-mono-num font-semibold text-[#1e3a8a]">{at.code}</td>
              <td data-label={t.coa.nameId} className="font-medium text-[#0f172a]">{at.nameId}</td>
              <td data-label={t.coa.nameZh}>{at.nameZh}</td>
              <td data-label={t.coa.normalBalance}>{at.normalBalance === "Debit" ? t.coa.debit : t.coa.credit}</td>
              <td data-label={t.masterUx.reportSection}>
                <div className="text-[#0f172a]">{t.masterUx.sections[at.reportSection] ?? at.reportSection}</div>
                <div className="text-[11px] text-[#475569]">{at.reportPosition === "BalanceSheet" ? t.coa.balanceSheet : t.coa.incomeStatement}</div>
              </td>
              <td data-label={t.coa.fiscalCategory}>{t.coa.fiscalLabels[at.defaultFiscalCategory]}</td>
              <td data-label={t.coa.status}>
                <span className={`px-1.5 py-0.5 rounded text-[11px] font-medium ${at.isActive ? "bg-emerald-50 text-[#0f766e]" : "bg-slate-100 text-[#475569]"}`}>
                  {at.isActive ? t.coa.active : t.coa.inactive}
                </span>
              </td>
              {isSupervisor && (
                <td data-label={t.masterUx.actionsCol} className="text-right">
                  <RowActionButtons editLabel={t.masterUx.editBtn} deleteLabel={`${t.crud.deleteBtn} ${at.code}`} disableDelete={at.isSystem} onEdit={() => onEdit(at)} onDelete={() => onDelete(at)} />
                </td>
              )}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

export function SptMappingsTable({
  rows, language, isSupervisor, onEdit, onDelete,
}: { rows: SptAccountMappingDto[]; language: Language; isSupervisor: boolean; onEdit: (s: SptAccountMappingDto) => void; onDelete: (s: SptAccountMappingDto) => void }) {
  const t = getDictionary(language);
  return (
    <div tabIndex={0} role="region" aria-label={t.masters.tabs.sptMappings} className="table-wrapper">
      <table className="fin-table fin-table-responsive">
        <thead>
          <tr>
            <th scope="col">{t.coa.code}</th>
            <th scope="col">{t.coa.nameId}</th>
            <th scope="col">{t.coa.nameZh}</th>
            <th scope="col">{t.coa.position}</th>
            <th scope="col" className="text-right">{t.masterUx.sortOrder}</th>
            {isSupervisor && <th scope="col" className="text-right">{t.masterUx.actionsCol}</th>}
          </tr>
        </thead>
        <tbody>
          {rows.map((s) => (
            <tr key={s.id}>
              <td data-label={t.coa.code} className="font-mono-num font-semibold text-[#1e3a8a]">{s.code}</td>
              <td data-label={t.coa.nameId} className="font-medium text-[#0f172a]">{s.nameId}</td>
              <td data-label={t.coa.nameZh}>{s.nameZh}</td>
              <td data-label={t.coa.position}>{s.reportPosition === "BalanceSheet" ? t.coa.balanceSheet : t.coa.incomeStatement}</td>
              <td data-label={t.masterUx.sortOrder} className="text-right font-mono-num">{s.sortOrder}</td>
              {isSupervisor && (
                <td data-label={t.masterUx.actionsCol} className="text-right">
                  <RowActionButtons editLabel={t.masterUx.editBtn} deleteLabel={`${t.crud.deleteBtn} ${s.code}`} onEdit={() => onEdit(s)} onDelete={() => onDelete(s)} />
                </td>
              )}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
