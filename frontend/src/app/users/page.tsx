"use client";

import React, { useCallback, useEffect, useMemo, useState } from "react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { AddUserDialog } from "@/components/AddUserDialog";
import { EditUserDialog } from "@/components/EditUserDialog";
import { UserAvatar } from "@/components/ui/UserAvatar";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { apiFetch } from "@/lib/api";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { UserSummaryDto } from "@/types/accounting";

export default function UsersPage() {
  const { user, companies, language, refreshSession } = useWorkspace();
  const t = getDictionary(language);

  const [users, setUsers] = useState<UserSummaryDto[]>([]);
  const [searchTerm, setSearchTerm] = useState("");
  const [loaded, setLoaded] = useState(false);
  const [error, setError] = useState("");

  const isSupervisor =
    user?.originType === "InternalFirm" &&
    (user.systemRole === "FirmOwner" || user.systemRole === "FirmSupervisor");

  const loadUsers = useCallback(async () => {
    if (!isSupervisor) return;
    try {
      const list = await apiFetch<UserSummaryDto[]>("/users");
      setUsers(list);
      setError("");
      setLoaded(true);
      await refreshSession();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    }
  }, [isSupervisor, refreshSession]);

  useEffect(() => {
    if (!isSupervisor) return;
    let active = true;
    apiFetch<UserSummaryDto[]>("/users")
      .then((list) => {
        if (!active) return;
        setUsers(list);
        setError("");
        setLoaded(true);
      })
      .catch((err) => {
        if (!active) return;
        setError(err instanceof Error ? err.message : "Error");
      });
    return () => { active = false; };
  }, [isSupervisor]);

  const filtered = useMemo(() => {
    const q = searchTerm.trim().toLowerCase();
    if (!q) return users;
    return users.filter(
      (u) =>
        u.fullName.toLowerCase().includes(q) ||
        (u.username ?? "").toLowerCase().includes(q) ||
        u.email.toLowerCase().includes(q) ||
        u.companyAccesses.some((a) => a.companyCode.toLowerCase().includes(q) || a.companyName.toLowerCase().includes(q))
    );
  }, [users, searchTerm]);

  const loading = isSupervisor && !loaded && !error;

  const getRoleBadgeLabel = (u: UserSummaryDto) => {
    if (u.originType === "ExternalClient") return t.roles.ExternalClient;
    if (u.systemRole === "FirmOwner") return t.roles.FirmOwner;
    if (u.systemRole === "FirmSupervisor") return t.roles.FirmSupervisor;
    return t.roles.FirmStaff;
  };

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-lg font-semibold text-[#0f172a]">{t.users.title}</h1>
            <p className="text-xs text-[#475569] mt-0.5">{t.users.desc}</p>
          </div>
          {isSupervisor && (
            <div data-tour="usr-add-btn">
              <AddUserDialog language={language} companies={companies} onCreated={loadUsers} />
            </div>
          )}
        </div>

        {!isSupervisor ? (
          <AlertBanner tone="error">{t.common.forbidden}</AlertBanner>
        ) : (
          <>
            <search data-tour="usr-search" className="bg-white border border-[#e2e8f0] rounded-md p-3 text-xs">
              <label htmlFor="users-search" className="sr-only">{t.picker.searchUsersPlaceholder}</label>
              <input
                id="users-search"
                type="search"
                spellCheck={false}
                value={searchTerm}
                onChange={(e) => setSearchTerm(e.target.value)}
                placeholder={t.picker.searchUsersPlaceholder}
                className="w-full max-w-md h-9 px-3 border border-[#cbd5e1] rounded-md"
              />
            </search>

            {error && <AlertBanner tone="error">{error}</AlertBanner>}

            <div data-tour="usr-table" tabIndex={0} role="region" aria-labelledby="users-table-title" className="table-wrapper">
              <table className="fin-table fin-table-responsive">
                <caption id="users-table-title" className="sr-only">{t.users.title}</caption>
                <thead>
                  <tr>
                    <th scope="col">{t.users.name}</th>
                    <th scope="col">{t.users.email}</th>
                    <th scope="col">{t.users.origin}</th>
                    <th scope="col">{t.users.language}</th>
                    <th scope="col">{t.users.accessList}</th>
                    <th scope="col">{t.periods.action}</th>
                  </tr>
                </thead>
                <tbody>
                  {loading ? (
                    <tr><td colSpan={6} className="text-center py-6 text-[#475569]">{t.common.loading}</td></tr>
                  ) : filtered.length === 0 ? (
                    <tr><td colSpan={6} className="text-center py-6 text-[#475569]">{t.picker.noMatch}</td></tr>
                  ) : (
                    filtered.map((u) => {
                      const isSuper = u.systemRole === "FirmOwner" || u.systemRole === "FirmSupervisor";
                      return (
                        <tr key={u.id} className={!u.isActive ? "opacity-60" : undefined}>
                          <td data-label={t.users.name} className="font-medium text-[#0f172a]">
                            <div className="inline-flex items-center gap-2">
                              <UserAvatar fullName={u.fullName} avatarDataUrl={u.avatarDataUrl} size="sm" />
                              <div>
                                <div className="inline-flex flex-wrap items-center gap-1.5">
                                  <span>{u.fullName}</span>
                                  {!u.isActive && (
                                    <span className="px-1.5 py-0.5 rounded bg-slate-200 text-[#475569] text-[10px] font-semibold">
                                      {t.crud.inactiveBadge}
                                    </span>
                                  )}
                                </div>
                                {u.username && <div className="text-[11px] font-mono-num text-[#1e3a8a]">@{u.username}</div>}
                              </div>
                            </div>
                          </td>
                          <td data-label={t.users.email} className="font-mono-num text-[#334155]">{u.email}</td>
                          <td data-label={t.users.origin}>
                            <span
                              className={`px-2 py-0.5 rounded text-[11px] font-semibold border ${
                                u.originType === "ExternalClient"
                                  ? "bg-amber-50 text-amber-900 border-amber-200"
                                  : isSuper
                                  ? "bg-[#eff6ff] text-[#1e3a8a] border-[#bfdbfe]"
                                  : "bg-slate-100 text-[#0f172a] border-[#cbd5e1]"
                              }`}
                            >
                              {getRoleBadgeLabel(u)}
                            </span>
                          </td>
                          <td data-label={t.users.language} className="font-mono-num uppercase">{u.preferredLanguage}</td>
                          <td data-label={t.users.accessList}>
                            {isSuper ? (
                              <span className="text-[#0f766e] font-medium">{t.users.allCompanies}</span>
                            ) : u.originType === "InternalFirm" && u.hasAllCompaniesAccess ? (
                              <span className="px-2 py-0.5 rounded bg-teal-50 border border-teal-200 text-[#0f766e] text-[11px] font-medium">
                                {t.rev29.allCompaniesStaffBadge}
                              </span>
                            ) : (
                              <div className="flex flex-wrap gap-1">
                                {u.companyAccesses.map((a) => (
                                  <span key={a.companyId} className="px-1.5 py-0.5 rounded bg-[#f8fafc] border border-[#e2e8f0] text-[11px]">
                                    <span className="font-mono-num font-semibold text-[#1e3a8a]">{a.companyCode}</span> ({t.roles[a.companyRole]})
                                  </span>
                                ))}
                              </div>
                            )}
                          </td>
                          <td data-label={t.periods.action}>
                            {user && <EditUserDialog targetUser={u} currentUserId={user.id} companies={companies} language={language} onUpdated={loadUsers} />}
                          </td>
                        </tr>
                      );
                    })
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
