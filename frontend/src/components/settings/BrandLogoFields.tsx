"use client";

import React, { useRef } from "react";
import { ImagePlus, Trash2 } from "lucide-react";
import { resizeImageToFaviconDataUrl, resizeImageToLogoDataUrl } from "@/lib/avatar";
import { getDictionary } from "@/i18n";
import type { Language } from "@/types/accounting";

interface Props {
  language: Language;
  brandShortCode: string;
  appLogoDataUrl: string | null;
  faviconDataUrl: string | null;
  disabled: boolean;
  onChangeLogo: (val: string | null) => void;
  onChangeFavicon: (val: string | null) => void;
  onError: (msg: string) => void;
}

export function BrandLogoFields({
  language,
  brandShortCode,
  appLogoDataUrl,
  faviconDataUrl,
  disabled,
  onChangeLogo,
  onChangeFavicon,
  onError,
}: Props) {
  const t = getDictionary(language);
  const logoInputRef = useRef<HTMLInputElement>(null);
  const favInputRef = useRef<HTMLInputElement>(null);

  const pickLogo = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    e.target.value = "";
    if (!file) return;
    try {
      onChangeLogo(await resizeImageToLogoDataUrl(file));
    } catch {
      onError(t.avatar.photoInvalidErr);
    }
  };

  const pickFavicon = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    e.target.value = "";
    if (!file) return;
    try {
      onChangeFavicon(await resizeImageToFaviconDataUrl(file));
    } catch {
      onError(t.avatar.photoInvalidErr);
    }
  };

  return (
    <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
      <div className="flex items-center gap-3 p-3 rounded-md bg-[#f8fafc] border border-[#e2e8f0]">
        <div className="w-24 h-12 rounded-md border border-[#cbd5e1] bg-white flex items-center justify-center p-1 shrink-0 overflow-hidden">
          {appLogoDataUrl ? (
            /* eslint-disable-next-line @next/next/no-img-element */
            <img src={appLogoDataUrl} alt="" className="max-h-full max-w-full object-contain" />
          ) : (
            <span className="px-2 py-1 rounded bg-[#1e3a8a] text-white font-mono-num text-xs font-semibold">
              {brandShortCode || "CA"}
            </span>
          )}
        </div>
        <div className="min-w-0 flex-1 space-y-1">
          <div className="font-medium text-[#0f172a]">{t.picker.appLogoTitle}</div>
          <p className="text-[11px] text-[#475569]">{t.picker.appLogoHint}</p>
          <div className="flex flex-wrap gap-1.5 pt-0.5">
            <input ref={logoInputRef} type="file" accept="image/png,image/jpeg,image/webp" onChange={(e) => void pickLogo(e)} className="sr-only" />
            <button type="button" disabled={disabled} onClick={() => logoInputRef.current?.click()} className="inline-flex items-center gap-1 h-7 px-2 rounded border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] disabled:opacity-50 text-[#0f172a] font-medium">
              <ImagePlus className="w-3.5 h-3.5 text-[#1e3a8a]" aria-hidden="true" />
              <span>{t.picker.uploadLogoBtn}</span>
            </button>
            {appLogoDataUrl && (
              <button type="button" disabled={disabled} onClick={() => onChangeLogo(null)} className="inline-flex items-center gap-1 h-7 px-2 rounded border border-red-200 bg-white hover:bg-red-50 disabled:opacity-50 text-[#b91c1c] font-medium">
                <Trash2 className="w-3.5 h-3.5" aria-hidden="true" />
                <span>{t.picker.removeLogoBtn}</span>
              </button>
            )}
          </div>
        </div>
      </div>

      <div className="flex items-center gap-3 p-3 rounded-md bg-[#f8fafc] border border-[#e2e8f0]">
        <div className="w-12 h-12 rounded-md border border-[#cbd5e1] bg-white flex items-center justify-center p-1 shrink-0 overflow-hidden">
          {faviconDataUrl ? (
            /* eslint-disable-next-line @next/next/no-img-element */
            <img src={faviconDataUrl} alt="" className="w-8 h-8 object-contain" />
          ) : (
            <span className="w-7 h-7 rounded bg-[#1e3a8a] text-white inline-flex items-center justify-center font-mono-num text-xs font-semibold">
              {brandShortCode || "CA"}
            </span>
          )}
        </div>
        <div className="min-w-0 flex-1 space-y-1">
          <div className="font-medium text-[#0f172a]">{t.picker.faviconTitle}</div>
          <p className="text-[11px] text-[#475569]">{t.picker.faviconHint}</p>
          <div className="flex flex-wrap gap-1.5 pt-0.5">
            <input ref={favInputRef} type="file" accept="image/png,image/jpeg,image/webp,image/x-icon" onChange={(e) => void pickFavicon(e)} className="sr-only" />
            <button type="button" disabled={disabled} onClick={() => favInputRef.current?.click()} className="inline-flex items-center gap-1 h-7 px-2 rounded border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] disabled:opacity-50 text-[#0f172a] font-medium">
              <ImagePlus className="w-3.5 h-3.5 text-[#1e3a8a]" aria-hidden="true" />
              <span>{t.picker.uploadFaviconBtn}</span>
            </button>
            {faviconDataUrl && (
              <button type="button" disabled={disabled} onClick={() => onChangeFavicon(null)} className="inline-flex items-center gap-1 h-7 px-2 rounded border border-red-200 bg-white hover:bg-red-50 disabled:opacity-50 text-[#b91c1c] font-medium">
                <Trash2 className="w-3.5 h-3.5" aria-hidden="true" />
                <span>{t.picker.removeFaviconBtn}</span>
              </button>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}
