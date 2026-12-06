"use client";

import React from "react";
import Link from "next/link";
import {
  BarChart3,
  BookOpenCheck,
  BookText,
  Boxes,
  Building2,
  Calculator,
  CalendarClock,
  FileSpreadsheet,
  FolderTree,
  History,
  Landmark,
  Layers,
  ListOrdered,
  PackageCheck,
  Scale,
  Settings,
  Table2,
  UploadCloud,
  Users,
} from "lucide-react";
import { getDictionary } from "@/i18n";
import type { CompanyDto, Language } from "@/types/accounting";

interface Props {
  pathname: string;
  language: Language;
  isSupervisor: boolean;
  isExternalClient: boolean;
  activeCompany: CompanyDto | null;
  collapsed?: boolean;
  onNavigate: () => void;
}

export function WorkspaceNavList({
  pathname,
  language,
  isSupervisor,
  isExternalClient,
  activeCompany,
  collapsed = false,
  onNavigate,
}: Props) {
  const t = getDictionary(language);
  const isViewer = activeCompany?.effectiveRole === "ClientViewer";
  const isClientInput = isExternalClient && activeCompany?.effectiveRole === "ClientInput";
  const pendingCount = activeCompany?.pendingReviewCount ?? 0;

  const navSections = [
    {
      title: t.navGroups.overview,
      items: [{ href: "/", label: t.navLabels.workspace, icon: Building2, visible: !isClientInput }],
    },
    {
      title: t.navGroups.masters,
      items: [
        { href: "/tax-masters", label: t.navLabels.taxMasters, icon: Landmark, visible: !isExternalClient },
        { href: "/coa", label: t.navLabels.coa, icon: FolderTree, visible: !isClientInput },
        { href: "/projects", label: t.navLabels.projects, icon: Layers, visible: !isClientInput },
        { href: "/opening-balances", label: t.navLabels.openingBalances, icon: ListOrdered, visible: true },
      ],
    },
    {
      title: t.navGroups.input,
      items: [
        { href: "/journals", label: t.navLabels.journals, icon: BookText, visible: true },
        { href: "/worksheets", label: t.navLabels.worksheets, icon: FileSpreadsheet, visible: !isExternalClient },
        { href: "/imports", label: t.navLabels.imports, icon: UploadCloud, visible: !isExternalClient },
      ],
    },
    {
      title: t.navGroups.adjustments,
      items: [
        { href: "/fixed-assets", label: t.navLabels.fixedAssets, icon: Boxes, visible: !isExternalClient || isViewer },
        { href: "/inventory-closings", label: t.navLabels.inventoryClosings, icon: PackageCheck, visible: !isExternalClient },
      ],
    },
    {
      title: t.navGroups.reports,
      items: [
        { href: "/general-ledger", label: t.navLabels.generalLedger, icon: BookOpenCheck, visible: !isClientInput },
        { href: "/worksheet-10", label: t.navLabels.worksheet10, icon: Table2, visible: !isClientInput },
        { href: "/income-statement", label: t.navLabels.incomeStatement, icon: BarChart3, visible: !isClientInput },
        { href: "/balance-sheet", label: t.navLabels.balanceSheet, icon: Scale, visible: !isClientInput },
      ],
    },
    {
      title: t.navGroups.taxAssets,
      items: [
        { href: "/tax-worksheets", label: t.navLabels.taxWorksheets, icon: Calculator, visible: !isExternalClient || isViewer },
        { href: "/periods", label: t.navLabels.periods, icon: CalendarClock, visible: !isClientInput },
      ],
    },
    {
      title: t.navGroups.admin,
      items: [
        { href: "/users", label: t.navLabels.users, icon: Users, visible: isSupervisor },
        { href: "/audit-logs", label: t.navLabels.auditLogs, icon: History, visible: !isExternalClient },
        { href: "/settings", label: t.navLabels.settings, icon: Settings, visible: true },
      ],
    },
  ]
    .map((sec) => ({ ...sec, items: sec.items.filter((i) => i.visible) }))
    .filter((sec) => sec.items.length > 0);

  return (
    <nav aria-label={t.nav.menu} className={collapsed ? "space-y-1.5" : "space-y-3.5"}>
      {navSections.map((section, idx) => (
        <div key={section.title}>
          {collapsed ? (
            idx > 0 && <hr className="my-2 mx-1.5 border-[#e2e8f0]" />
          ) : (
            <div className="px-2.5 pb-1 text-[10px] font-semibold uppercase tracking-wider text-[#64748b]">
              {section.title}
            </div>
          )}
          <ul className="space-y-0.5">
            {section.items.map((item) => {
              const Icon = item.icon;
              const isActive = pathname === item.href;
              const badgeCount = item.href === "/journals" && pendingCount > 0 ? pendingCount : 0;
              return (
                <li key={item.href}>
                  <div className="relative flex items-center gap-1">
                    <Link
                      href={collapsed && badgeCount > 0 ? "/journals?status=PendingReview" : item.href}
                      aria-current={isActive ? "page" : undefined}
                      aria-label={collapsed ? item.label : undefined}
                      title={
                        collapsed
                          ? badgeCount > 0
                            ? `${item.label} (${badgeCount} ${t.onboarding.pendingBadgeTitle})`
                            : item.label
                          : undefined
                      }
                      onClick={() => {
                        onNavigate();
                        if (typeof window !== "undefined") window.dispatchEvent(new Event("coreacc:url-query"));
                      }}
                      className={`relative flex items-center rounded-md text-xs transition-colors ${
                        collapsed
                          ? `w-10 h-9 mx-auto justify-center border ${
                              isActive
                                ? "bg-[#eff6ff] text-[#1e3a8a] border-[#bfdbfe] font-semibold"
                                : "text-[#475569] border-transparent hover:bg-[#f8fafc] hover:text-[#0f172a]"
                            }`
                          : `flex-1 min-w-0 gap-2.5 px-2.5 py-1.5 border-l-2 ${
                              isActive
                                ? "bg-[#eff6ff] text-[#1e3a8a] font-semibold border-[#1e3a8a]"
                                : "text-[#334155] border-transparent hover:bg-[#f8fafc] hover:text-[#0f172a]"
                            }`
                      }`}
                    >
                      <Icon className="w-4 h-4 shrink-0" aria-hidden="true" />
                      {!collapsed && <span className="truncate flex-1">{item.label}</span>}
                      {badgeCount > 0 && collapsed && (
                        <span
                          aria-label={t.onboarding.pendingBadgeTitle}
                          className="absolute -top-1 -right-1 min-w-4 h-4 px-1 rounded-full bg-[#b45309] text-white text-[9px] font-mono-num font-semibold inline-flex items-center justify-center"
                        >
                          {badgeCount > 99 ? "99+" : badgeCount}
                        </span>
                      )}
                    </Link>
                    {badgeCount > 0 && !collapsed && (
                      <Link
                        href="/journals?status=PendingReview"
                        title={t.onboarding.pendingBadgeTitle}
                        onClick={() => {
                          onNavigate();
                          if (typeof window !== "undefined") window.dispatchEvent(new Event("coreacc:url-query"));
                        }}
                        className="px-1.5 py-0.5 rounded bg-[#fffbeb] border border-[#fde68a] hover:bg-[#fef3c7] text-[#b45309] text-[10px] font-mono-num font-semibold shrink-0"
                      >
                        {badgeCount}
                      </Link>
                    )}
                  </div>
                </li>
              );
            })}
          </ul>
        </div>
      ))}
    </nav>
  );
}

export function SidebarActiveCompanyCard({
  activeCompany,
  language,
  collapsed = false,
}: {
  activeCompany: CompanyDto | null;
  language: Language;
  collapsed?: boolean;
}) {
  if (!activeCompany) return null;
  const t = getDictionary(language);
  const companyTitle =
    language === "zh" && activeCompany.nameZh ? activeCompany.nameZh : activeCompany.name;

  if (collapsed) {
    return (
      <div
        title={`${activeCompany.code} - ${companyTitle}`}
        className="shrink-0 border-t border-[#e2e8f0] bg-[#f8fafc] py-2 px-1 flex justify-center"
      >
        <span className="px-1.5 py-0.5 rounded bg-white border border-[#cbd5e1] text-[10px] font-mono-num font-semibold text-[#1e3a8a]">
          {activeCompany.code}
        </span>
      </div>
    );
  }

  return (
    <div className="shrink-0 border-t border-[#e2e8f0] bg-[#f8fafc] px-3 py-2 text-[11px] text-[#475569] space-y-0.5">
      <div className="text-[10px] font-semibold text-[#64748b] uppercase tracking-wider">
        {t.companies.activeMode}
      </div>
      <div className="flex items-center justify-between gap-1.5">
        <span className="font-mono-num text-[#1e3a8a] font-semibold">{activeCompany.code}</span>
        <span className="text-[#0f766e] font-medium truncate text-[10px]">
          {t.roles[activeCompany.effectiveRole]}
        </span>
      </div>
      <div className="text-[#0f172a] font-medium leading-snug truncate" title={companyTitle}>
        {companyTitle}
      </div>
      <div className="text-[10px] text-[#64748b] truncate">
        {t.industries[activeCompany.industryType]}
      </div>
    </div>
  );
}
