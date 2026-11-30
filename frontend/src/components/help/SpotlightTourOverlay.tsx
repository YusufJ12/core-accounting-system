"use client";

import React, { useCallback, useEffect, useId, useLayoutEffect, useRef, useState } from "react";
import { ChevronLeft, ChevronRight, X } from "lucide-react";
import { getHelpUiLabels } from "@/guides/uiLabels";
import type { TourStep } from "@/guides/types";
import type { Language } from "@/types/accounting";

export interface ResolvedTourStep {
  step: TourStep;
  selector: string;
}

export function findVisibleTourElement(targetSpec: string): HTMLElement | null {
  if (typeof document === "undefined") return null;
  const candidates = targetSpec.split("|").map((s) => s.trim()).filter(Boolean);
  for (const key of candidates) {
    const nodes = document.querySelectorAll<HTMLElement>(`[data-tour="${key}"]`);
    for (const el of Array.from(nodes)) {
      const rect = el.getBoundingClientRect();
      if (rect.width > 0 && rect.height > 0) return el;
    }
  }
  return null;
}

export function resolveActiveTourSteps(steps: TourStep[]): ResolvedTourStep[] {
  const result: ResolvedTourStep[] = [];
  for (const step of steps) {
    if (findVisibleTourElement(step.target)) {
      result.push({ step, selector: step.target });
    }
  }
  return result;
}

interface Props {
  open: boolean;
  steps: ResolvedTourStep[];
  language: Language;
  onSkip: () => void;
  onComplete: () => void;
}

interface BoxRect {
  top: number;
  left: number;
  width: number;
  height: number;
}

const PAD = 6;
const CARD_WIDTH = 340;
const EST_CARD_HEIGHT = 185;

export function SpotlightTourOverlay({ open, steps, language, onSkip, onComplete }: Props) {
  const ui = getHelpUiLabels(language);
  const titleId = useId();
  const nextBtnRef = useRef<HTMLButtonElement>(null);
  const [index, setIndex] = useState(0);
  const [rect, setRect] = useState<BoxRect | null>(null);

  const safeIndex = Math.min(index, Math.max(0, steps.length - 1));
  const current = steps[safeIndex] ?? null;

  const measureCurrent = useCallback(() => {
    if (!open || !current) return;
    const el = findVisibleTourElement(current.selector);
    if (!el) {
      setRect(null);
      return;
    }
    const r = el.getBoundingClientRect();
    setRect({
      top: Math.max(4, r.top - PAD),
      left: Math.max(4, r.left - PAD),
      width: Math.min(window.innerWidth - 8, r.width + PAD * 2),
      height: Math.min(window.innerHeight - 8, r.height + PAD * 2),
    });
  }, [open, current]);

  useLayoutEffect(() => {
    if (!open || !current) return;
    const el = findVisibleTourElement(current.selector);
    if (el) {
      el.scrollIntoView({ behavior: "smooth", block: "center", inline: "nearest" });
    }
    const raf1 = window.requestAnimationFrame(measureCurrent);
    const timer = window.setTimeout(measureCurrent, 260);
    window.addEventListener("resize", measureCurrent);
    window.addEventListener("scroll", measureCurrent, true);
    return () => {
      window.cancelAnimationFrame(raf1);
      window.clearTimeout(timer);
      window.removeEventListener("resize", measureCurrent);
      window.removeEventListener("scroll", measureCurrent, true);
    };
  }, [open, current, measureCurrent]);

  const handleNext = useCallback(() => {
    if (safeIndex >= steps.length - 1) onComplete();
    else setIndex(safeIndex + 1);
  }, [safeIndex, steps.length, onComplete]);

  const handlePrev = useCallback(() => {
    if (safeIndex > 0) setIndex(safeIndex - 1);
  }, [safeIndex]);

  useEffect(() => {
    if (!open) return;
    nextBtnRef.current?.focus();
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === "Escape") {
        e.preventDefault();
        onSkip();
      } else if (e.key === "ArrowRight") {
        e.preventDefault();
        handleNext();
      } else if (e.key === "ArrowLeft") {
        e.preventDefault();
        handlePrev();
      }
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [open, onSkip, handleNext, handlePrev]);

  if (!open || !current) return null;

  const vw = typeof window !== "undefined" ? window.innerWidth : 1280;
  const vh = typeof window !== "undefined" ? window.innerHeight : 800;
  const cardW = Math.min(CARD_WIDTH, vw - 24);

  let cardTop = Math.max(16, (vh - EST_CARD_HEIGHT) / 2);
  let cardLeft = Math.max(12, (vw - cardW) / 2);
  if (rect) {
    const spaceBelow = vh - (rect.top + rect.height);
    const spaceAbove = rect.top;
    if (spaceBelow >= EST_CARD_HEIGHT + 16) {
      cardTop = rect.top + rect.height + 12;
    } else if (spaceAbove >= EST_CARD_HEIGHT + 16) {
      cardTop = Math.max(12, rect.top - EST_CARD_HEIGHT - 12);
    } else {
      cardTop = Math.max(12, Math.min(vh - EST_CARD_HEIGHT - 12, rect.top + 16));
    }
    cardLeft = Math.max(12, Math.min(vw - cardW - 12, rect.left));
  }

  const isLast = safeIndex === steps.length - 1;
  const stepCounter =
    language === "zh"
      ? `${ui.tourStepPrefix} ${safeIndex + 1} ${ui.tourStepOf} ${steps.length} 步`
      : `${ui.tourStepPrefix} ${safeIndex + 1} ${ui.tourStepOf} ${steps.length}`;

  return (
    <div className="no-print fixed inset-0 z-[65]">
      <div
        className="fixed inset-0 bg-slate-900/45"
        style={rect ? { background: "transparent" } : undefined}
        aria-hidden="true"
      />

      {rect && (
        <div
          aria-hidden="true"
          className="fixed z-[70] pointer-events-none rounded-md border-2 border-[#1e3a8a] transition-[top,left,width,height] duration-150"
          style={{
            top: rect.top,
            left: rect.left,
            width: rect.width,
            height: rect.height,
            boxShadow: "0 0 0 9999px rgba(15, 23, 42, 0.48)",
          }}
        />
      )}

      <div
        role="dialog"
        aria-modal="true"
        aria-labelledby={titleId}
        style={{ top: cardTop, left: cardLeft, width: cardW }}
        className="fixed z-[75] rounded-md border border-[#cbd5e1] bg-white shadow-xl p-4 text-xs space-y-3"
      >
        <div className="flex items-start justify-between gap-2">
          <div>
            <div className="font-mono-num text-[11px] font-semibold text-[#1e3a8a]">{stepCounter}</div>
            <h2 id={titleId} className="text-sm font-semibold text-[#0f172a] mt-0.5">
              {current.step.title}
            </h2>
          </div>
          <button
            type="button"
            onClick={onSkip}
            aria-label={ui.tourSkipBtn}
            className="p-1 rounded text-[#475569] hover:text-[#0f172a] hover:bg-[#f1f5f9]"
          >
            <X className="w-4 h-4" aria-hidden="true" />
          </button>
        </div>

        <p className="text-[#334155] leading-relaxed">{current.step.body}</p>

        <div className="flex items-center justify-between gap-2 pt-1 border-t border-[#e2e8f0]">
          <button
            type="button"
            onClick={onSkip}
            className="text-[11px] font-medium text-[#64748b] hover:text-[#0f172a] px-1.5 py-1"
          >
            {ui.tourSkipBtn}
          </button>
          <div className="flex items-center gap-1.5">
            {safeIndex > 0 && (
              <button
                type="button"
                onClick={handlePrev}
                className="inline-flex items-center gap-1 h-8 px-2.5 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-[#0f172a] font-medium"
              >
                <ChevronLeft className="w-3.5 h-3.5" aria-hidden="true" />
                <span>{ui.tourPrevBtn}</span>
              </button>
            )}
            <button
              ref={nextBtnRef}
              type="button"
              onClick={handleNext}
              className="inline-flex items-center gap-1 h-8 px-3 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white font-semibold"
            >
              <span>{isLast ? ui.tourFinishBtn : ui.tourNextBtn}</span>
              {!isLast && <ChevronRight className="w-3.5 h-3.5" aria-hidden="true" />}
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}
