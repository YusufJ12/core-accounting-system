"use client";

import React, { useEffect, useId, useRef } from "react";
import { X } from "lucide-react";

export type ModalSize = "sm" | "md" | "lg" | "xl" | "2xl" | "3xl";

const SIZE_CLASS: Record<ModalSize, string> = {
  sm: "max-w-md",
  md: "max-w-lg",
  lg: "max-w-2xl",
  xl: "max-w-3xl",
  "2xl": "max-w-4xl",
  "3xl": "max-w-5xl",
};

interface Props {
  open: boolean;
  onClose: () => void;
  title: React.ReactNode;
  subtitle?: string;
  headerActions?: React.ReactNode;
  footer?: React.ReactNode;
  size?: ModalSize;
  closeLabel?: string;
  bodyClassName?: string;
  children: React.ReactNode;
}

export function ModalShell({
  open,
  onClose,
  title,
  subtitle,
  headerActions,
  footer,
  size = "lg",
  closeLabel = "Tutup",
  bodyClassName = "",
  children,
}: Props) {
  const dialogRef = useRef<HTMLDialogElement>(null);
  const titleId = useId();

  useEffect(() => {
    const dlg = dialogRef.current;
    if (!dlg) return;
    if (open && !dlg.open) dlg.showModal();
    else if (!open && dlg.open) dlg.close();
  }, [open]);

  if (!open) return null;

  return (
    <dialog
      ref={dialogRef}
      onClose={onClose}
      onClick={(e) => {
        if (e.target === dialogRef.current) onClose();
      }}
      aria-labelledby={titleId}
      className={`m-auto w-[calc(100vw-1.5rem)] ${SIZE_CLASS[size]} max-h-[90vh] rounded-md border border-[#cbd5e1] bg-white p-0 shadow-lg flex flex-col text-left`}
    >
      <div className="shrink-0 flex items-center justify-between gap-3 px-5 py-3.5 border-b border-[#e2e8f0] bg-[#f8fafc]">
        <div className="min-w-0">
          <h2 id={titleId} className="text-sm font-semibold text-[#0f172a] truncate">
            {title}
          </h2>
          {subtitle && <p className="text-[11px] text-[#475569] mt-0.5 truncate">{subtitle}</p>}
        </div>
        <div className="flex items-center gap-2 shrink-0">
          {headerActions}
          <button
            type="button"
            onClick={onClose}
            aria-label={closeLabel}
            className="p-1.5 rounded-md border border-transparent text-[#475569] hover:text-[#0f172a] hover:bg-[#e2e8f0]/60"
          >
            <X className="w-4 h-4" aria-hidden="true" />
          </button>
        </div>
      </div>

      <div className={`flex-1 min-h-0 overflow-y-auto px-5 py-4 text-xs ${bodyClassName}`}>
        {children}
      </div>

      {footer && (
        <div className="shrink-0 flex flex-wrap items-center justify-end gap-2 px-5 py-3 border-t border-[#e2e8f0] bg-[#f8fafc]">
          {footer}
        </div>
      )}
    </dialog>
  );
}
