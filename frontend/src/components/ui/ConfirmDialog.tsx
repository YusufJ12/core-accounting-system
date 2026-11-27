"use client";

import React from "react";
import { AlertTriangle } from "lucide-react";
import { ModalShell } from "@/components/ui/ModalShell";

interface Props {
  open: boolean;
  title: string;
  message: string;
  confirmLabel: string;
  cancelLabel: string;
  tone?: "danger" | "primary";
  busy?: boolean;
  onConfirm: () => void;
  onCancel: () => void;
}

export function ConfirmDialog({
  open,
  title,
  message,
  confirmLabel,
  cancelLabel,
  tone = "danger",
  busy = false,
  onConfirm,
  onCancel,
}: Props) {
  return (
    <ModalShell
      open={open}
      onClose={onCancel}
      size="sm"
      closeLabel={cancelLabel}
      title={
        <span className="inline-flex items-center gap-2">
          <AlertTriangle
            className={`w-4 h-4 shrink-0 ${tone === "danger" ? "text-[#b91c1c]" : "text-[#1e3a8a]"}`}
            aria-hidden="true"
          />
          <span>{title}</span>
        </span>
      }
      footer={
        <>
          <button
            type="button"
            disabled={busy}
            onClick={onCancel}
            className="h-8 px-3 rounded-md border border-[#cbd5e1] bg-white text-[#0f172a] font-medium hover:bg-[#f1f5f9]"
          >
            {cancelLabel}
          </button>
          <button
            type="button"
            disabled={busy}
            onClick={onConfirm}
            className={`h-8 px-3 rounded-md text-white font-semibold disabled:opacity-50 ${
              tone === "danger" ? "bg-[#b91c1c] hover:bg-red-800" : "bg-[#1e3a8a] hover:bg-[#172554]"
            }`}
          >
            {confirmLabel}
          </button>
        </>
      }
    >
      <p className="text-[#334155] leading-relaxed">{message}</p>
    </ModalShell>
  );
}
