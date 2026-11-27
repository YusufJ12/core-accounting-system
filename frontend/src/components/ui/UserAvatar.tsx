"use client";

import React from "react";
import { getInitials } from "@/lib/avatar";

interface Props {
  fullName: string;
  avatarDataUrl?: string | null;
  size?: "sm" | "md" | "lg";
  className?: string;
}

const SIZE_CLASSES: Record<NonNullable<Props["size"]>, { box: string; px: number; text: string }> = {
  sm: { box: "w-7 h-7", px: 28, text: "text-[11px]" },
  md: { box: "w-8 h-8", px: 32, text: "text-xs" },
  lg: { box: "w-14 h-14", px: 56, text: "text-base" },
};

export function UserAvatar({ fullName, avatarDataUrl, size = "md", className = "" }: Props) {
  const cfg = SIZE_CLASSES[size];

  if (avatarDataUrl) {
    return (
      /* eslint-disable-next-line @next/next/no-img-element */
      <img
        src={avatarDataUrl}
        alt=""
        width={cfg.px}
        height={cfg.px}
        className={`${cfg.box} rounded-full object-cover border border-[#cbd5e1] bg-[#f8fafc] shrink-0 ${className}`}
      />
    );
  }

  return (
    <span
      aria-hidden="true"
      className={`${cfg.box} ${cfg.text} rounded-full bg-[#eff6ff] text-[#1e3a8a] border border-[#bfdbfe] font-mono-num font-semibold inline-flex items-center justify-center shrink-0 select-none ${className}`}
    >
      {getInitials(fullName)}
    </span>
  );
}
