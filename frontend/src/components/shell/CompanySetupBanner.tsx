"use client";

import React, { useSyncExternalStore } from "react";
import Link from "next/link";
import { ArrowRight, CheckCircle2, CircleDot, X } from "lucide-react";
import { getDictionary } from "@/i18n";
import type { CompanyDto, Language } from "@/types/accounting";

interface Props {
  company: CompanyDto | null;
  language: Language;
}

const STORAGE_EVENT = "coreacc:setup-banner";

function subscribeSetupBanner(cb: () => void) {
  window.addEventListener("storage", cb);
  window.addEventListener(STORAGE_EVENT, cb);
  return () => {
    window.removeEventListener("storage", cb);
    window.removeEventListener(STORAGE_EVENT, cb);
  };
}

export function CompanySetupBanner({ company, language }: Props) {
  const t = getDictionary(language);
  const companyId = company?.id ?? "";
  const hidden = useSyncExternalStore(
    subscribeSetupBanner,
    () => (typeof window !== "undefined" && companyId ? localStorage.getItem(`coreacc_hide_setup_${companyId}`) === "1" : false),
    () => false
  );

  if (!company || company.effectiveRole === "ClientViewer") return null;

  const hasAccounts = company.accountsCount > 0;
  const hasOpening = company.hasOpeningBalance;
  const hasJournals = company.postedJournalsCount > 0 || company.pendingReviewCount > 0;
  const isComplete = hasAccounts && (hasOpening || hasJournals);

  if (isComplete || (hidden && hasAccounts)) return null;

  const dismissBanner = () => {
    if (typeof window === "undefined") return;
    localStorage.setItem(`coreacc_hide_setup_${company.id}`, "1");
    window.dispatchEvent(new Event(STORAGE_EVENT));
  };

  const steps = [
    {
      done: hasAccounts,
      title: t.onboarding.step1Title,
      desc: t.onboarding.step1Desc,
      href: "/coa",
      btn: t.onboarding.step1Btn,
    },
    {
      done: hasOpening,
      title: t.onboarding.step2Title,
      desc: t.onboarding.step2Desc,
      href: "/opening-balances",
      btn: t.onboarding.step2Btn,
    },
    {
      done: hasJournals,
      title: t.onboarding.step3Title,
      desc: t.onboarding.step3Desc,
      href: "/journals",
      btn: t.onboarding.step3Btn,
    },
  ];

  return (
    <section
      aria-label={t.onboarding.title}
      className="bg-white border border-[#bfdbfe] border-l-[3px] border-l-[#1e3a8a] rounded-md p-3.5 space-y-3 text-xs"
    >
      <div className="flex items-start justify-between gap-2">
        <div>
          <h2 className="text-sm font-semibold text-[#0f172a]">
            {t.onboarding.title} (<span className="font-mono-num text-[#1e3a8a]">{company.code}</span>)
          </h2>
          <p className="text-[#475569] mt-0.5">{t.onboarding.subtitle}</p>
        </div>
        {hasAccounts && (
          <button
            type="button"
            onClick={dismissBanner}
            aria-label={t.onboarding.dismissBtn}
            className="inline-flex items-center gap-1 px-2 py-1 rounded border border-[#cbd5e1] text-[11px] text-[#475569] hover:text-[#0f172a] hover:bg-[#f8fafc] shrink-0"
          >
            <X className="w-3 h-3" aria-hidden="true" />
            <span>{t.onboarding.dismissBtn}</span>
          </button>
        )}
      </div>

      <div className="grid grid-cols-1 md:grid-cols-3 gap-2.5">
        {steps.map((step) => (
          <div
            key={step.href}
            className={`rounded-md border p-2.5 flex flex-col justify-between gap-2 ${
              step.done ? "bg-[#f0fdfa] border-[#99f6e4]" : "bg-[#f8fafc] border-[#e2e8f0]"
            }`}
          >
            <div className="space-y-1">
              <div className="flex items-center gap-1.5 font-semibold text-[#0f172a]">
                {step.done ? (
                  <CheckCircle2 className="w-4 h-4 text-[#0f766e] shrink-0" aria-hidden="true" />
                ) : (
                  <CircleDot className="w-4 h-4 text-[#1e3a8a] shrink-0" aria-hidden="true" />
                )}
                <span>{step.title}</span>
              </div>
              <p className="text-[11px] text-[#475569] leading-snug">{step.desc}</p>
            </div>
            <div>
              <Link
                href={step.href}
                className="inline-flex items-center gap-1 h-7 px-2.5 rounded bg-white border border-[#cbd5e1] hover:bg-[#eff6ff] hover:border-[#1e3a8a] text-[#1e3a8a] text-[11px] font-semibold"
              >
                <span>{step.btn}</span>
                <ArrowRight className="w-3 h-3" aria-hidden="true" />
              </Link>
            </div>
          </div>
        ))}
      </div>
    </section>
  );
}
