"use client";

import React, { useEffect, useId, useRef } from "react";
import { BookOpen, ChevronDown, Compass, Play, ShieldCheck, X } from "lucide-react";
import { getHelpUiLabels } from "@/guides/uiLabels";
import {
  matchesAudience,
  resolveRoleNote,
  type GuideRoleContext,
  type PageGuideContent,
} from "@/guides/types";
import type { Language } from "@/types/accounting";

interface Props {
  open: boolean;
  guide: PageGuideContent;
  language: Language;
  roleCtx: GuideRoleContext;
  onClose: () => void;
  onStartPageTour: () => void;
  onStartWelcomeTour: () => void;
}

export function HelpDrawer({
  open,
  guide,
  language,
  roleCtx,
  onClose,
  onStartPageTour,
  onStartWelcomeTour,
}: Props) {
  const ui = getHelpUiLabels(language);
  const titleId = useId();
  const closeBtnRef = useRef<HTMLButtonElement>(null);

  useEffect(() => {
    if (!open) return;
    closeBtnRef.current?.focus();
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === "Escape") {
        e.preventDefault();
        onClose();
      }
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [open, onClose]);

  if (!open) return null;

  const steps = guide.steps.filter((s) => matchesAudience(s.audience, roleCtx));
  const controls = guide.controls.filter((c) => matchesAudience(c.audience, roleCtx));
  const tips = guide.tips.filter((tip) => matchesAudience(tip.audience, roleCtx));
  const hasPageTour = guide.tour.some((s) => matchesAudience(s.audience, roleCtx));
  const roleNote = resolveRoleNote(guide, roleCtx);
  const displayTitle = roleCtx.isExternalClient && guide.clientTitle ? guide.clientTitle : guide.title;
  const displayPurpose = roleCtx.isExternalClient && guide.clientPurpose ? guide.clientPurpose : guide.purpose;

  return (
    <div className="no-print fixed inset-0 z-50 flex justify-end">
      <div
        className="fixed inset-0 bg-slate-900/30"
        onClick={onClose}
        aria-hidden="true"
      />
      <aside
        role="dialog"
        aria-modal="true"
        aria-labelledby={titleId}
        className="relative z-10 w-full max-w-md bg-white border-l border-[#cbd5e1] shadow-xl flex flex-col h-full text-xs"
      >
        <div className="shrink-0 px-4 py-3 border-b border-[#e2e8f0] bg-[#f8fafc] flex items-start justify-between gap-2">
          <div className="min-w-0">
            <div className="inline-flex items-center gap-1.5 text-[11px] font-medium text-[#1e3a8a]">
              <BookOpen className="w-3.5 h-3.5 shrink-0" aria-hidden="true" />
              <span>{ui.drawerSubtitle}</span>
            </div>
            <h2 id={titleId} className="text-sm font-semibold text-[#0f172a] mt-0.5 leading-snug">
              {displayTitle}
            </h2>
          </div>
          <button
            ref={closeBtnRef}
            type="button"
            onClick={onClose}
            aria-label={ui.closeLabel}
            className="p-1.5 rounded-md text-[#475569] hover:text-[#0f172a] hover:bg-[#e2e8f0]/60 shrink-0"
          >
            <X className="w-4 h-4" aria-hidden="true" />
          </button>
        </div>

        <div className="shrink-0 px-4 py-2.5 border-b border-[#e2e8f0] bg-white flex flex-wrap gap-2">
          {hasPageTour && (
            <button
              type="button"
              onClick={onStartPageTour}
              className="flex-1 min-w-[160px] inline-flex items-center justify-center gap-1.5 h-8 px-3 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white font-semibold"
            >
              <Play className="w-3.5 h-3.5 shrink-0" aria-hidden="true" />
              <span>{ui.startPageTourBtn}</span>
            </button>
          )}
          <button
            type="button"
            onClick={onStartWelcomeTour}
            className="flex-1 min-w-[150px] inline-flex items-center justify-center gap-1.5 h-8 px-3 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-[#0f172a] font-medium"
          >
            <Compass className="w-3.5 h-3.5 text-[#1e3a8a] shrink-0" aria-hidden="true" />
            <span>{ui.startWelcomeTourBtn}</span>
          </button>
        </div>

        <div className="flex-1 min-h-0 overflow-y-auto px-4 py-4 space-y-5">
          <section className="space-y-1.5">
            <div className="flex items-center justify-between gap-2">
              <h3 className="font-semibold text-[#0f172a]">{ui.purposeHeading}</h3>
              <span className="px-2 py-0.5 rounded bg-[#eff6ff] border border-[#bfdbfe] text-[#1e3a8a] text-[10px] font-semibold">
                {guide.cadence}
              </span>
            </div>
            <p className="text-[#334155] leading-relaxed">{displayPurpose}</p>
          </section>

          <section className="p-3 rounded-md bg-[#f8fafc] border border-[#e2e8f0] space-y-1">
            <div className="flex items-center gap-1.5 font-semibold text-[#0f172a]">
              <ShieldCheck className="w-3.5 h-3.5 text-[#0f766e] shrink-0" aria-hidden="true" />
              <span>{ui.roleAccessHeading}</span>
            </div>
            <p className="text-[#475569] leading-relaxed">{roleNote}</p>
          </section>

          {steps.length > 0 && (
            <section className="space-y-2">
              <h3 className="font-semibold text-[#0f172a]">{ui.stepsHeading}</h3>
              <ol className="space-y-2">
                {steps.map((step, idx) => (
                  <li key={idx} className="flex gap-2.5 p-2.5 rounded-md border border-[#e2e8f0] bg-white">
                    <span className="w-5 h-5 rounded bg-[#1e3a8a] text-white font-mono-num font-semibold text-[11px] inline-flex items-center justify-center shrink-0 mt-0.5">
                      {idx + 1}
                    </span>
                    <div className="min-w-0 space-y-0.5">
                      <div className="font-semibold text-[#0f172a]">{step.title}</div>
                      <p className="text-[#475569] leading-relaxed">{step.detail}</p>
                    </div>
                  </li>
                ))}
              </ol>
            </section>
          )}

          {controls.length > 0 && (
            <section className="space-y-2">
              <h3 className="font-semibold text-[#0f172a]">{ui.controlsHeading}</h3>
              <dl className="divide-y divide-[#e2e8f0] border border-[#e2e8f0] rounded-md overflow-hidden">
                {controls.map((ctrl, idx) => (
                  <div key={idx} className="p-2.5 bg-white space-y-0.5">
                    <dt className="flex flex-wrap items-center justify-between gap-1.5 font-semibold text-[#0f172a]">
                      <span>{ctrl.name}</span>
                      {ctrl.shortcut && (
                        <kbd className="px-1.5 py-0.5 rounded bg-[#f1f5f9] border border-[#cbd5e1] font-mono-num text-[10px] font-semibold text-[#1e3a8a]">
                          {ctrl.shortcut}
                        </kbd>
                      )}
                    </dt>
                    <dd className="text-[#475569] leading-relaxed">{ctrl.detail}</dd>
                  </div>
                ))}
              </dl>
            </section>
          )}

          {tips.length > 0 && (
            <section className="space-y-2">
              <h3 className="font-semibold text-[#0f172a]">{ui.tipsHeading}</h3>
              <div className="space-y-1.5">
                {tips.map((tip, idx) => (
                  <details key={idx} className="fin-details">
                    <summary className="text-xs font-medium text-[#0f172a] py-2 px-3">
                      <span className="flex-1 pr-2">{tip.question}</span>
                      <ChevronDown className="w-3.5 h-3.5 text-[#475569] shrink-0" aria-hidden="true" />
                    </summary>
                    <div className="px-3 pb-2.5 pt-1 text-[#475569] leading-relaxed border-t border-[#e2e8f0] bg-[#f8fafc]">
                      {tip.answer}
                    </div>
                  </details>
                ))}
              </div>
            </section>
          )}
        </div>
      </aside>
    </div>
  );
}
