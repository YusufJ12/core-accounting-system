"use client";

import { useCallback, useState } from "react";
import { apiFetch } from "@/lib/api";
import type { JournalEntryDto } from "@/types/accounting";

/** Reusable voucher drill-down state with automatic stale-dialog suppression across company switches. */
export function useJournalQuickView(activeCompanyId: string | null, onError?: (msg: string) => void) {
  const [state, setState] = useState<{ companyId: string | null; journal: JournalEntryDto | null }>({
    companyId: null,
    journal: null,
  });

  const inspecting = state.companyId === activeCompanyId ? state.journal : null;

  const openJournal = useCallback(
    async (journalId: string) => {
      if (!activeCompanyId || !journalId) return;
      try {
        const dto = await apiFetch<JournalEntryDto>(`/journals/${journalId}`, { companyId: activeCompanyId });
        setState({ companyId: activeCompanyId, journal: dto });
      } catch (err) {
        onError?.(err instanceof Error ? err.message : "Error");
      }
    },
    [activeCompanyId, onError]
  );

  const closeJournal = useCallback(() => {
    setState({ companyId: activeCompanyId, journal: null });
  }, [activeCompanyId]);

  return { inspecting, openJournal, closeJournal };
}
