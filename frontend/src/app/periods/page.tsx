"use client";

import React, { useEffect, useState } from "react";
import { Lock, ShieldAlert, Unlock } from "lucide-react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { ConfirmDialog } from "@/components/ui/ConfirmDialog";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { useToast } from "@/context/ToastContext";
import { apiFetch } from "@/lib/api";
import { formatIdr } from "@/lib/format";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { AnnualClosingStatusDto, FiscalPeriodDto } from "@/types/accounting";

export default function PeriodsPage() {
  const { user, activeCompanyId, fiscalYear, language, refreshCompanies } = useWorkspace();
  const { showToast } = useToast();
  const t = getDictionary(language);

  const [periods, setPeriods] = useState<FiscalPeriodDto[]>([]);
  const [annualStatus, setAnnualStatus] = useState<AnnualClosingStatusDto | null>(null);
  const [loadedKey, setLoadedKey] = useState<string | null>(null);
  const [error, setError] = useState("");
  const [closingBusy, setClosingBusy] = useState(false);
  const [pendingLockPeriod, setPendingLockPeriod] = useState<FiscalPeriodDto | null>(null);
  const [confirmCloseYear, setConfirmCloseYear] = useState(false);

  const isSupervisor =
    user?.originType === "InternalFirm" &&
    (user.systemRole === "FirmOwner" || user.systemRole === "FirmSupervisor");

  const currentKey = activeCompanyId ? `${activeCompanyId}:${fiscalYear}` : null;
  const loading = Boolean(currentKey && loadedKey !== currentKey && !error);

  const loadPeriods = async () => {
    if (!activeCompanyId) return;
    try {
      const [data, ann] = await Promise.all([
        apiFetch<FiscalPeriodDto[]>(`/periods?year=${fiscalYear}`, { companyId: activeCompanyId }),
        apiFetch<AnnualClosingStatusDto>(`/periods/annual-status?year=${fiscalYear}`, { companyId: activeCompanyId }),
      ]);
      setPeriods(data);
      setAnnualStatus(ann);
      setError("");
      setLoadedKey(`${activeCompanyId}:${fiscalYear}`);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    }
  };

  useEffect(() => {
    if (!activeCompanyId) return;
    let active = true;
    Promise.all([
      apiFetch<FiscalPeriodDto[]>(`/periods?year=${fiscalYear}`, { companyId: activeCompanyId }),
      apiFetch<AnnualClosingStatusDto>(`/periods/annual-status?year=${fiscalYear}`, { companyId: activeCompanyId }),
    ])
      .then(([data, ann]) => {
        if (!active) return;
        setPeriods(data);
        setAnnualStatus(ann);
        setError("");
        setLoadedKey(`${activeCompanyId}:${fiscalYear}`);
      })
      .catch((err) => {
        if (!active) return;
        setError(err instanceof Error ? err.message : "Error");
      });
    return () => {
      active = false;
    };
  }, [activeCompanyId, fiscalYear]);

  const executeToggleLock = async (period: FiscalPeriodDto) => {
    if (!activeCompanyId) return;
    setClosingBusy(true);
    const action = period.status === "Locked" ? "unlock" : "lock";
    try {
      await apiFetch(`/periods/${period.id}/${action}`, { method: "POST", companyId: activeCompanyId });
      setPendingLockPeriod(null);
      showToast(t.ux.toastPeriodUpdated);
      await loadPeriods();
      await refreshCompanies();
    } catch (err) {
      setPendingLockPeriod(null);
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setClosingBusy(false);
    }
  };

  const executeToggleYearSnapshot = async () => {
    if (!activeCompanyId || !annualStatus) return;
    setClosingBusy(true);
    setError("");
    try {
      const endpoint = annualStatus.isLocked ? "reopen-year" : "close-year";
      await apiFetch(`/periods/${endpoint}?year=${fiscalYear}`, { method: "POST", companyId: activeCompanyId });
      setConfirmCloseYear(false);
      showToast(t.ux.toastPeriodUpdated);
      await loadPeriods();
      await refreshCompanies();
    } catch (err) {
      setConfirmCloseYear(false);
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setClosingBusy(false);
    }
  };

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div>
          <h1 className="text-lg font-semibold text-[#0f172a]">{t.periods.title}</h1>
          <p className="text-xs text-[#475569] mt-0.5">{t.periods.desc}</p>
        </div>

        {annualStatus && (
          <section className="bg-white border border-[#e2e8f0] rounded-md p-4 space-y-2 text-xs">
            <div className="flex flex-wrap items-center justify-between gap-3">
              <div>
                <h2 className="text-sm font-semibold text-[#0f172a]">
                  {t.annualClosing.title} ({annualStatus.taxYear})
                </h2>
                <p className="text-[#475569] mt-0.5">{t.annualClosing.desc}</p>
              </div>
              <div className="flex items-center gap-2">
                <span className={`px-2.5 py-1 rounded text-[11px] font-semibold border ${annualStatus.isLocked ? "bg-red-50 text-[#b91c1c] border-red-200" : "bg-teal-50 text-[#0f766e] border-teal-200"}`}>
                  {annualStatus.isLocked ? t.annualClosing.statusLocked : t.annualClosing.statusOpen}
                </span>
                {isSupervisor && (
                  <button
                    type="button"
                    disabled={closingBusy || (!annualStatus.isLocked && annualStatus.pendingReviewJournalsCount > 0)}
                    onClick={() => {
                      if (annualStatus.isLocked) void executeToggleYearSnapshot();
                      else setConfirmCloseYear(true);
                    }}
                    className={`h-8 px-3 rounded-md font-semibold text-white disabled:opacity-50 ${annualStatus.isLocked ? "bg-[#475569]" : "bg-[#1e3a8a]"}`}
                  >
                    {annualStatus.isLocked ? t.annualClosing.reopenYearBtn : t.annualClosing.closeYearBtn}
                  </button>
                )}
              </div>
            </div>

            {annualStatus.pendingReviewJournalsCount > 0 && !annualStatus.isLocked && (
              <div className="flex items-center gap-1.5 text-amber-900 bg-amber-50 border border-amber-200 rounded p-2">
                <ShieldAlert className="w-4 h-4 shrink-0" aria-hidden="true" />
                <span>{t.annualClosing.pendingWarn} ({annualStatus.pendingReviewJournalsCount})</span>
              </div>
            )}

            {annualStatus.isLocked && annualStatus.frozenNetProfit !== null && (
              <div className="flex flex-wrap gap-6 pt-1 text-[#334155]">
                <span>{t.annualClosing.frozenProfit}: <strong className="font-mono-num text-[#0f172a]">{formatIdr(annualStatus.frozenNetProfit)}</strong></span>
                {annualStatus.frozenCorporateTaxPayable !== null && (
                  <span>{t.annualClosing.frozenTax}: <strong className="font-mono-num text-[#1e3a8a]">{formatIdr(annualStatus.frozenCorporateTaxPayable)}</strong></span>
                )}
              </div>
            )}
          </section>
        )}

        {error && <AlertBanner tone="error">{error}</AlertBanner>}

        <div tabIndex={0} role="region" aria-labelledby="periods-table-title" className="table-wrapper">
          <table className="fin-table fin-table-responsive">
            <caption id="periods-table-title" className="sr-only">{t.periods.title}</caption>
            <thead>
              <tr>
                <th scope="col">{t.periods.year}</th>
                <th scope="col">{t.periods.month}</th>
                <th scope="col">{t.periods.status}</th>
                <th scope="col">{t.periods.lockedAt}</th>
                {isSupervisor && <th scope="col">{t.periods.action}</th>}
              </tr>
            </thead>
            <tbody>
              {loading ? (
                <tr>
                  <td colSpan={isSupervisor ? 5 : 4} className="text-center py-6 text-[#475569]">{t.common.loading}</td>
                </tr>
              ) : (
                periods.map((p) => {
                  const isLocked = p.status === "Locked";
                  return (
                    <tr key={p.id}>
                      <td data-label={t.periods.year} className="font-mono-num">{p.year}</td>
                      <td data-label={t.periods.month} className="font-medium text-[#0f172a]">
                        <span className="font-mono-num text-[#475569] mr-2">{String(p.month).padStart(2, "0")}</span>
                        {t.periods.months[p.month - 1]}
                      </td>
                      <td data-label={t.periods.status}>
                        <span className={`inline-flex items-center gap-1 px-2 py-0.5 rounded text-[11px] font-semibold ${isLocked ? "bg-red-50 text-[#b91c1c] border border-red-200" : "bg-teal-50 text-[#0f766e] border border-teal-200"}`}>
                          {isLocked ? <Lock className="w-3 h-3" aria-hidden="true" /> : <Unlock className="w-3 h-3" aria-hidden="true" />}
                          <span>{isLocked ? t.periods.locked : t.periods.open}</span>
                        </span>
                      </td>
                      <td data-label={t.periods.lockedAt} className="font-mono-num text-[#475569]">
                        {p.lockedAt ? new Date(p.lockedAt).toLocaleString("id-ID") : "-"}
                      </td>
                      {isSupervisor && (
                        <td data-label={t.periods.action}>
                          <button
                            type="button"
                            disabled={closingBusy}
                            onClick={() => {
                              if (isLocked) void executeToggleLock(p);
                              else setPendingLockPeriod(p);
                            }}
                            className="px-2.5 py-1 rounded text-[11px] font-semibold border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-[#0f172a]"
                          >
                            {isLocked ? t.periods.unlockBtn : t.periods.lockBtn}
                          </button>
                        </td>
                      )}
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>

        <ConfirmDialog
          open={pendingLockPeriod !== null}
          title={t.ux.confirmLockPeriodTitle}
          message={t.ux.confirmLockPeriodMsg}
          confirmLabel={t.ux.confirmProceed}
          cancelLabel={t.companies.cancel}
          tone="primary"
          busy={closingBusy}
          onCancel={() => setPendingLockPeriod(null)}
          onConfirm={() => {
            if (pendingLockPeriod) void executeToggleLock(pendingLockPeriod);
          }}
        />

        <ConfirmDialog
          open={confirmCloseYear}
          title={t.ux.confirmCloseYearTitle}
          message={t.ux.confirmCloseYearMsg}
          confirmLabel={t.ux.confirmProceed}
          cancelLabel={t.companies.cancel}
          tone="primary"
          busy={closingBusy}
          onCancel={() => setConfirmCloseYear(false)}
          onConfirm={() => void executeToggleYearSnapshot()}
        />
      </div>
    </WorkspaceShell>
  );
}
