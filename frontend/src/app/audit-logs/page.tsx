"use client";

import React, { useEffect, useState } from "react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { apiFetch } from "@/lib/api";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { AuditLogDto } from "@/types/accounting";

export default function AuditLogsPage() {
  const { user, activeCompanyId, language } = useWorkspace();
  const t = getDictionary(language);

  const [logs, setLogs] = useState<AuditLogDto[]>([]);
  const [loadedCompanyId, setLoadedCompanyId] = useState<string | null>(null);
  const [error, setError] = useState("");

  const isExternalClient = user?.originType === "ExternalClient";
  const loading = Boolean(activeCompanyId && !isExternalClient && loadedCompanyId !== activeCompanyId && !error);

  useEffect(() => {
    if (!activeCompanyId || isExternalClient) return;
    let active = true;
    apiFetch<AuditLogDto[]>("/audit-logs?limit=50", { companyId: activeCompanyId })
      .then((data) => {
        if (!active) return;
        setLogs(data);
        setError("");
        setLoadedCompanyId(activeCompanyId);
      })
      .catch((err) => {
        if (!active) return;
        setError(err instanceof Error ? err.message : "Error");
      });
    return () => {
      active = false;
    };
  }, [activeCompanyId, isExternalClient]);

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div>
          <h1 className="text-lg font-semibold text-[#0f172a]">{t.audit.title}</h1>
          <p className="text-xs text-[#475569] mt-0.5">{t.audit.desc}</p>
        </div>

        {isExternalClient ? (
          <AlertBanner tone="error">{t.common.forbidden}</AlertBanner>
        ) : (
          <>
            {error && <AlertBanner tone="error">{error}</AlertBanner>}
            <div tabIndex={0} role="region" aria-labelledby="audit-table-title" className="table-wrapper">
              <table className="fin-table fin-table-responsive">
                <caption id="audit-table-title" className="sr-only">
                  {t.audit.title}
                </caption>
                <thead>
                  <tr>
                    <th scope="col">{t.audit.time}</th>
                    <th scope="col">{t.audit.actor}</th>
                    <th scope="col">{t.audit.origin}</th>
                    <th scope="col">{t.audit.action}</th>
                    <th scope="col">{t.audit.summary}</th>
                  </tr>
                </thead>
                <tbody>
                  {loading ? (
                    <tr>
                      <td colSpan={5} className="text-center py-6 text-[#475569]">
                        {t.common.loading}
                      </td>
                    </tr>
                  ) : logs.length === 0 ? (
                    <tr>
                      <td colSpan={5} className="text-center py-6 text-[#475569]">
                        {t.audit.empty}
                      </td>
                    </tr>
                  ) : (
                    logs.map((row) => (
                      <tr key={row.id}>
                        <td data-label={t.audit.time} className="font-mono-num text-[#475569] whitespace-nowrap">
                          {new Date(row.createdAt).toLocaleString("id-ID")}
                        </td>
                        <td data-label={t.audit.actor} className="font-medium text-[#0f172a]">
                          {row.actorName}
                        </td>
                        <td data-label={t.audit.origin}>{t.roles[row.actorOrigin]}</td>
                        <td data-label={t.audit.action} className="font-mono-num text-[#1e3a8a]">
                          {row.action}
                        </td>
                        <td data-label={t.audit.summary}>{row.summary}</td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>
          </>
        )}
      </div>
    </WorkspaceShell>
  );
}
