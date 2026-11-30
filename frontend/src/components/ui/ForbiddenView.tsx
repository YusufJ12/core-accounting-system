"use client";

import React from "react";
import Link from "next/link";
import { ArrowLeft } from "lucide-react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { getDictionary } from "@/i18n";
import type { Language } from "@/types/accounting";

export function ForbiddenView({ language }: { language: Language }) {
  const t = getDictionary(language);
  return (
    <WorkspaceShell>
      <div className="space-y-3 max-w-xl">
        <AlertBanner tone="error">{t.common.forbidden}</AlertBanner>
        <Link
          href="/"
          className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-xs font-semibold text-[#0f172a]"
        >
          <ArrowLeft className="w-3.5 h-3.5" aria-hidden="true" />
          <span>{t.auditUx.backToHome}</span>
        </Link>
      </div>
    </WorkspaceShell>
  );
}
