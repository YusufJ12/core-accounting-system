"use client";

import React from "react";
import type { PublicSystemSettingsDto } from "@/types/accounting";

interface Props {
  settings: Pick<PublicSystemSettingsDto, "appLogoDataUrl" | "faviconDataUrl" | "brandShortCode">;
  compact?: boolean;
  alt?: string;
}

/** Renders the configured application logo or favicon with automatic fallback to brandShortCode badge. */
export function BrandMark({ settings, compact = false, alt = "" }: Props) {
  const src = compact
    ? settings.faviconDataUrl || settings.appLogoDataUrl
    : settings.appLogoDataUrl || settings.faviconDataUrl;

  if (src) {
    const isWideMain = !compact && Boolean(settings.appLogoDataUrl);
    const sizeClass = compact
      ? "w-7 h-7 rounded-md object-contain shrink-0"
      : isWideMain
        ? "h-8 max-w-[132px] w-auto object-contain shrink-0"
        : "w-8 h-8 rounded-md object-contain shrink-0";
    return (
      /* eslint-disable-next-line @next/next/no-img-element */
      <img
        src={src}
        alt={alt}
        className={sizeClass}
      />
    );
  }

  return (
    <span className="min-w-7 h-7 px-1.5 rounded-md bg-[#1e3a8a] text-white inline-flex items-center justify-center text-xs font-mono-num font-semibold shrink-0">
      {settings.brandShortCode || "CA"}
    </span>
  );
}
