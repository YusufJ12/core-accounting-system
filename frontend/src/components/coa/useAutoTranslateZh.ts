"use client";

import { useState } from "react";
import { apiFetch } from "@/lib/api";

interface SuggestZhResponse {
  nameZh: string;
  source: "ai";
}

interface Params {
  companyId: string;
  nameId: string;
  accountTypeId: string;
  fallbackError: string;
  onApplyZh: (zh: string) => void;
}

export function useAutoTranslateZh({
  companyId,
  nameId,
  accountTypeId,
  fallbackError,
  onApplyZh,
}: Params) {
  const [translating, setTranslating] = useState(false);
  const [aiFilled, setAiFilled] = useState(false);
  const [aiError, setAiError] = useState("");

  const clearAiState = () => {
    setAiFilled(false);
    setAiError("");
  };

  const triggerAiTranslate = async () => {
    const trimmed = nameId.trim();
    if (!trimmed) return;
    setTranslating(true);
    setAiError("");
    try {
      const res = await apiFetch<SuggestZhResponse>("/accounts/suggest-zh", {
        method: "POST",
        companyId,
        body: JSON.stringify({
          nameId: trimmed,
          accountTypeId: accountTypeId || null,
        }),
      });
      if (res?.nameZh) {
        onApplyZh(res.nameZh);
        setAiFilled(true);
      } else {
        setAiError(fallbackError);
      }
    } catch (err) {
      setAiError(err instanceof Error && err.message ? err.message : fallbackError);
    } finally {
      setTranslating(false);
    }
  };

  return { translating, aiFilled, aiError, clearAiState, triggerAiTranslate };
}
