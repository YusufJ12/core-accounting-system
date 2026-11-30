"use client";

import React, { createContext, useCallback, useContext, useEffect, useRef, useState } from "react";
import { AlertCircle, AlertTriangle, CheckCircle2, Info, X } from "lucide-react";
import { getDictionary } from "@/i18n";

export type ToastTone = "success" | "error" | "warning" | "info";

interface ToastItem {
  id: number;
  message: string;
  tone: ToastTone;
}

interface ToastContextValue {
  showToast: (message: string, tone?: ToastTone) => void;
}

const ToastContext = createContext<ToastContextValue | undefined>(undefined);

const TOAST_STYLE: Record<ToastTone, string> = {
  success: "border-[#99f6e4] border-l-[#0f766e] text-[#0f766e]",
  error: "border-[#fecaca] border-l-[#b91c1c] text-[#b91c1c]",
  warning: "border-[#fde68a] border-l-[#b45309] text-[#b45309]",
  info: "border-[#bfdbfe] border-l-[#1e3a8a] text-[#1e3a8a]",
};

export function ToastProvider({ children }: { children: React.ReactNode }) {
  const [items, setItems] = useState<ToastItem[]>([]);
  const [announcement, setAnnouncement] = useState("");
  const [paused, setPaused] = useState(false);
  const regionRef = useRef<HTMLDivElement>(null);

  const dismiss = useCallback((id: number) => {
    setItems((prev) => prev.filter((t) => t.id !== id));
  }, []);

  const showToast = useCallback((message: string, tone: ToastTone = "success") => {
    const id = Date.now() + Math.floor(Math.random() * 1000);
    setItems((prev) => [...prev.slice(-2), { id, message, tone }]);
    setAnnouncement(message);
  }, []);

  useEffect(() => {
    if (paused || items.length === 0) return;
    const oldest = items[0];
    const timer = window.setTimeout(() => dismiss(oldest.id), 4000);
    return () => window.clearTimeout(timer);
  }, [items, paused, dismiss]);

  const handleDismiss = (id: number) => {
    const wasFocusedInside = Boolean(
      typeof document !== "undefined" && regionRef.current?.contains(document.activeElement)
    );
    dismiss(id);
    if (wasFocusedInside) {
      window.setTimeout(() => {
        const nextBtn = regionRef.current?.querySelector<HTMLButtonElement>("button");
        nextBtn?.focus();
      }, 0);
    }
  };

  const lang = typeof document !== "undefined" && document.documentElement.lang === "zh" ? "zh" : "id";
  const t = getDictionary(lang);

  return (
    <ToastContext.Provider value={{ showToast }}>
      {children}
      <div aria-live="polite" aria-atomic="true" className="visually-hidden">
        {announcement}
      </div>
      {items.length > 0 && (
        <div
          ref={regionRef}
          role="region"
          aria-label={t.polish.notificationsRegion}
          onMouseEnter={() => setPaused(true)}
          onMouseLeave={() => setPaused(false)}
          onFocusCapture={() => setPaused(true)}
          onBlurCapture={(e) => {
            if (!e.currentTarget.contains(e.relatedTarget as Node | null)) {
              setPaused(false);
            }
          }}
          className="no-print fixed bottom-12 right-4 z-50 flex flex-col gap-2 max-w-sm w-[calc(100vw-2rem)]"
        >
          {items.map((item) => {
            const Icon =
              item.tone === "error"
                ? AlertCircle
                : item.tone === "warning"
                ? AlertTriangle
                : item.tone === "info"
                ? Info
                : CheckCircle2;
            return (
              <div
                key={item.id}
                className={`flex items-center gap-2 px-3 py-2 rounded-md border border-l-[3px] shadow-md text-xs font-medium bg-white ${TOAST_STYLE[item.tone]}`}
              >
                <Icon className="w-4 h-4 shrink-0" aria-hidden="true" />
                <span className="flex-1 text-[#0f172a]">{item.message}</span>
                <button
                  type="button"
                  onClick={() => handleDismiss(item.id)}
                  aria-label={t.polish.closeNotification}
                  className="min-w-6 min-h-6 inline-flex items-center justify-center rounded text-[#475569] hover:text-[#0f172a]"
                >
                  <X className="w-3.5 h-3.5" aria-hidden="true" />
                </button>
              </div>
            );
          })}
        </div>
      )}
    </ToastContext.Provider>
  );
}

export function useToast() {
  const ctx = useContext(ToastContext);
  if (!ctx) throw new Error("useToast must be used within ToastProvider");
  return ctx;
}
