"use client";

import React, { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { CircleHelp } from "lucide-react";
import { HelpDrawer } from "@/components/help/HelpDrawer";
import {
  resolveActiveTourSteps,
  SpotlightTourOverlay,
  type ResolvedTourStep,
} from "@/components/help/SpotlightTourOverlay";
import { useToast } from "@/context/ToastContext";
import { getPageGuide } from "@/guides/registry";
import { getHelpUiLabels } from "@/guides/uiLabels";
import { matchesAudience, type GuideRoleContext, type TourStep } from "@/guides/types";
import type { Language } from "@/types/accounting";

interface Props {
  pathname: string;
  userId: string;
  language: Language;
  isSupervisor: boolean;
  isExternalClient: boolean;
  effectiveCompanyRole?: string;
}

const welcomeStorageKey = (userId: string) => `coreacc_welcome_tour_v1_${userId}`;

export function WorkspaceHelpController({
  pathname,
  userId,
  language,
  isSupervisor,
  isExternalClient,
  effectiveCompanyRole,
}: Props) {
  const { showToast } = useToast();
  const ui = getHelpUiLabels(language);
  const triggerRef = useRef<HTMLButtonElement>(null);
  const autoTriggeredUserRef = useRef<string | null>(null);

  const roleCtx: GuideRoleContext = useMemo(
    () => ({ isExternalClient, isSupervisor, effectiveCompanyRole }),
    [isExternalClient, isSupervisor, effectiveCompanyRole]
  );

  const guide = useMemo(() => getPageGuide(pathname, language), [pathname, language]);

  const [drawerOpen, setDrawerOpen] = useState(false);
  const [activeTour, setActiveTour] = useState<{
    key: number;
    kind: "welcome" | "page";
    steps: ResolvedTourStep[];
  } | null>(null);

  const launchSteps = useCallback(
    (kind: "welcome" | "page", rawSteps: TourStep[], notifyIfEmpty: boolean) => {
      const roleFiltered = rawSteps.filter((s) => matchesAudience(s.audience, roleCtx));
      const resolved = resolveActiveTourSteps(roleFiltered);
      if (resolved.length === 0) {
        if (notifyIfEmpty) showToast(ui.noTourStepsToast, "info");
        return;
      }
      setActiveTour({ key: Date.now(), kind, steps: resolved });
    },
    [roleCtx, showToast, ui.noTourStepsToast]
  );

  // Auto-run global welcome tour once per user on first workspace visit
  useEffect(() => {
    if (!userId || typeof window === "undefined") return;
    if (autoTriggeredUserRef.current === userId) return;
    if (localStorage.getItem(welcomeStorageKey(userId)) === "1") {
      autoTriggeredUserRef.current = userId;
      return;
    }
    const timer = window.setTimeout(() => {
      if (document.querySelector("dialog[open]")) return;
      autoTriggeredUserRef.current = userId;
      launchSteps("welcome", ui.welcomeTourSteps, false);
    }, 650);
    return () => window.clearTimeout(timer);
  }, [userId, launchSteps, ui.welcomeTourSteps]);

  const finishTour = useCallback(() => {
    if (activeTour?.kind === "welcome" && typeof window !== "undefined") {
      localStorage.setItem(welcomeStorageKey(userId), "1");
    }
    setActiveTour(null);
    triggerRef.current?.focus();
  }, [activeTour, userId]);

  const handleCloseDrawer = useCallback(() => {
    setDrawerOpen(false);
    triggerRef.current?.focus();
  }, []);

  const handleStartPageTour = useCallback(() => {
    setDrawerOpen(false);
    window.setTimeout(() => launchSteps("page", guide.tour, true), 60);
  }, [guide.tour, launchSteps]);

  const handleStartWelcomeTour = useCallback(() => {
    setDrawerOpen(false);
    window.setTimeout(() => launchSteps("welcome", ui.welcomeTourSteps, true), 60);
  }, [launchSteps, ui.welcomeTourSteps]);

  return (
    <>
      <button
        ref={triggerRef}
        type="button"
        data-tour="shell-help-btn"
        onClick={() => setDrawerOpen(true)}
        aria-label={ui.helpBtnLabel}
        title={ui.helpBtnLabel}
        className="inline-flex items-center justify-center w-8 h-8 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#eff6ff] text-[#475569] hover:text-[#1e3a8a] shrink-0"
      >
        <CircleHelp className="w-4 h-4" aria-hidden="true" />
      </button>

      <HelpDrawer
        open={drawerOpen}
        guide={guide}
        language={language}
        roleCtx={roleCtx}
        onClose={handleCloseDrawer}
        onStartPageTour={handleStartPageTour}
        onStartWelcomeTour={handleStartWelcomeTour}
      />

      <SpotlightTourOverlay
        key={activeTour?.key ?? 0}
        open={activeTour !== null}
        steps={activeTour?.steps ?? []}
        language={language}
        onSkip={finishTour}
        onComplete={finishTour}
      />
    </>
  );
}
