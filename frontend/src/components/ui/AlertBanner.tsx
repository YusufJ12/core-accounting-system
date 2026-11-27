"use client";

import React from "react";
import { AlertCircle, AlertTriangle, CheckCircle2, Info, X } from "lucide-react";

export type AlertTone = "error" | "warning" | "success" | "info";

interface Props {
  tone?: AlertTone;
  title?: React.ReactNode;
  children: React.ReactNode;
  action?: React.ReactNode;
  onDismiss?: () => void;
  dismissLabel?: string;
  className?: string;
}

const TONE_STYLES: Record<AlertTone, string> = {
  error: "bg-[#fef2f2] border-[#fecaca] border-l-[#b91c1c] text-[#991b1b]",
  warning: "bg-[#fffbeb] border-[#fde68a] border-l-[#b45309] text-[#92400e]",
  success: "bg-[#f0fdfa] border-[#99f6e4] border-l-[#0f766e] text-[#115e59]",
  info: "bg-[#eff6ff] border-[#bfdbfe] border-l-[#1e3a8a] text-[#1e3a8a]",
};

const ICON_COLOR: Record<AlertTone, string> = {
  error: "text-[#b91c1c]",
  warning: "text-[#b45309]",
  success: "text-[#0f766e]",
  info: "text-[#1e3a8a]",
};

export function AlertBanner({
  tone = "info",
  title,
  children,
  action,
  onDismiss,
  dismissLabel = "Tutup",
  className = "",
}: Props) {
  const Icon =
    tone === "error"
      ? AlertCircle
      : tone === "warning"
      ? AlertTriangle
      : tone === "success"
      ? CheckCircle2
      : Info;

  return (
    <div
      role={tone === "error" ? "alert" : "status"}
      className={`flex items-start gap-2.5 px-3 py-2.5 rounded-md border border-l-[3px] text-xs ${TONE_STYLES[tone]} ${className}`}
    >
      <Icon className={`w-4 h-4 shrink-0 mt-0.5 ${ICON_COLOR[tone]}`} aria-hidden="true" />
      <div className="flex-1 min-w-0 leading-relaxed">
        {title && <div className="font-semibold mb-0.5">{title}</div>}
        <div>{children}</div>
      </div>
      {action && <div className="shrink-0 flex items-center">{action}</div>}
      {onDismiss && (
        <button
          type="button"
          onClick={onDismiss}
          aria-label={dismissLabel}
          className="shrink-0 min-w-6 min-h-6 inline-flex items-center justify-center rounded text-current opacity-70 hover:opacity-100"
        >
          <X className="w-3.5 h-3.5" aria-hidden="true" />
        </button>
      )}
    </div>
  );
}
