"use client";

import React, { useCallback, useEffect, useMemo, useState } from "react";
import { Pencil, Plus, Trash2 } from "lucide-react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { ProjectFormDialog } from "@/components/projects/ProjectFormDialog";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { ConfirmDialog } from "@/components/ui/ConfirmDialog";
import { ForbiddenView } from "@/components/ui/ForbiddenView";
import { useToast } from "@/context/ToastContext";
import { apiFetch } from "@/lib/api";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { CompanyProjectDto } from "@/types/accounting";

export default function ProjectsPage() {
  const { user, activeCompany, activeCompanyId, language } = useWorkspace();
  const { showToast } = useToast();
  const t = getDictionary(language);
  const isInternal = user?.originType === "InternalFirm";
  const isClientInput = user?.originType === "ExternalClient" && activeCompany?.effectiveRole === "ClientInput";

  const [projects, setProjects] = useState<CompanyProjectDto[]>([]);
  const [loadedCompanyId, setLoadedCompanyId] = useState<string | null>(null);
  const [searchTerm, setSearchTerm] = useState("");
  const [error, setError] = useState("");
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<CompanyProjectDto | null>(null);
  const [pendingDelete, setPendingDelete] = useState<CompanyProjectDto | null>(null);
  const [deleting, setDeleting] = useState(false);

  const loadProjects = useCallback(async () => {
    if (!activeCompanyId) return;
    try {
      const list = await apiFetch<CompanyProjectDto[]>("/projects", { companyId: activeCompanyId });
      setProjects(list);
      setError("");
      setLoadedCompanyId(activeCompanyId);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    }
  }, [activeCompanyId]);

  useEffect(() => {
    if (!activeCompanyId) return;
    let active = true;
    apiFetch<CompanyProjectDto[]>("/projects", { companyId: activeCompanyId })
      .then((list) => {
        if (!active) return;
        setProjects(list);
        setError("");
        setLoadedCompanyId(activeCompanyId);
      })
      .catch((err) => {
        if (!active) return;
        setError(err instanceof Error ? err.message : "Error");
      });
    return () => { active = false; };
  }, [activeCompanyId]);

  const filtered = useMemo(() => {
    const q = searchTerm.trim().toLowerCase();
    if (!q) return projects;
    return projects.filter(
      (p) =>
        p.code.toLowerCase().includes(q) ||
        p.nameId.toLowerCase().includes(q) ||
        (p.nameZh ?? "").toLowerCase().includes(q) ||
        p.category.toLowerCase().includes(q)
    );
  }, [projects, searchTerm]);

  const loading = Boolean(activeCompanyId && loadedCompanyId !== activeCompanyId && !error);
  if (isClientInput) return <ForbiddenView language={language} />;

  return (
    <WorkspaceShell>
      <div className="space-y-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-lg font-semibold text-[#0f172a]">{t.projects.title}</h1>
            <p className="text-xs text-[#475569] mt-0.5">{t.projects.desc}</p>
          </div>
          {isInternal && activeCompanyId && (
            <button
              type="button"
              data-tour="proj-add-btn"
              onClick={() => { setEditing(null); setModalOpen(true); }}
              className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white text-xs font-semibold"
            >
              <Plus className="w-4 h-4" aria-hidden="true" />
              <span>{t.projects.addProject}</span>
            </button>
          )}
        </div>

        <search data-tour="proj-search" className="bg-white border border-[#e2e8f0] rounded-md p-3 text-xs">
          <label htmlFor="projects-search" className="sr-only">{t.auditUx.searchProjectsPlaceholder}</label>
          <input
            id="projects-search"
            type="search"
            spellCheck={false}
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
            placeholder={t.auditUx.searchProjectsPlaceholder}
            className="w-full max-w-md h-9 px-3 border border-[#cbd5e1] rounded-md"
          />
        </search>

        {error && <AlertBanner tone="error">{error}</AlertBanner>}

        <div data-tour="proj-table" tabIndex={0} role="region" aria-labelledby="projects-table-title" className="table-wrapper">
          <table className="fin-table fin-table-responsive">
            <caption id="projects-table-title" className="sr-only">{t.projects.title}</caption>
            <thead>
              <tr>
                <th scope="col">{t.projects.code}</th>
                <th scope="col">{t.projects.nameId}</th>
                <th scope="col">{t.projects.nameZh}</th>
                <th scope="col">{t.projects.category}</th>
                <th scope="col">{t.coa.status}</th>
                {isInternal && <th scope="col">{t.periods.action}</th>}
              </tr>
            </thead>
            <tbody>
              {loading ? (
                <tr><td colSpan={isInternal ? 6 : 5} className="text-center py-6 text-[#475569]">{t.common.loading}</td></tr>
              ) : filtered.length === 0 ? (
                <tr><td colSpan={isInternal ? 6 : 5} className="text-center py-6 text-[#475569]">{projects.length === 0 ? t.projects.empty : t.picker.noMatch}</td></tr>
              ) : (
                filtered.map((p) => (
                  <tr key={p.id} className={!p.isActive ? "opacity-60" : undefined}>
                    <td data-label={t.projects.code} className="font-mono-num font-semibold text-[#1e3a8a]">{p.code}</td>
                    <td data-label={t.projects.nameId} className="font-medium text-[#0f172a]">{p.nameId}</td>
                    <td data-label={t.projects.nameZh} className="text-[#475569]">{p.nameZh ?? "-"}</td>
                    <td data-label={t.projects.category}>{p.category}</td>
                    <td data-label={t.coa.status}>
                      <span className={`px-2 py-0.5 rounded text-[11px] font-medium border ${p.isActive ? "bg-teal-50 text-[#0f766e] border-teal-200" : "bg-slate-100 text-[#64748b] border-[#cbd5e1]"}`}>
                        {p.isActive ? t.coa.active : t.coa.inactive}
                      </span>
                    </td>
                    {isInternal && (
                      <td data-label={t.periods.action}>
                        <div className="flex items-center gap-1.5">
                          <button
                            type="button"
                            onClick={() => { setEditing(p); setModalOpen(true); }}
                            className="inline-flex items-center gap-1 px-2 py-1 rounded text-[11px] font-semibold border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9]"
                          >
                            <Pencil className="w-3 h-3" aria-hidden="true" />
                            <span>{t.masterUx.editBtn}</span>
                          </button>
                          <button
                            type="button"
                            aria-label={`${t.crud.deleteBtn} ${p.code}`}
                            onClick={() => setPendingDelete(p)}
                            className="p-1 rounded border border-red-200 text-[#b91c1c] bg-white hover:bg-red-50"
                          >
                            <Trash2 className="w-3.5 h-3.5" aria-hidden="true" />
                          </button>
                        </div>
                      </td>
                    )}
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>

        {activeCompanyId && (
          <ProjectFormDialog
            key={`${modalOpen}-${editing?.id ?? "new"}`}
            open={modalOpen}
            editing={editing}
            companyId={activeCompanyId}
            language={language}
            onClose={() => setModalOpen(false)}
            onSaved={loadProjects}
          />
        )}

        <ConfirmDialog
          open={pendingDelete !== null}
          title={t.crud.confirmDeleteProjectTitle}
          message={pendingDelete ? `${pendingDelete.code} - ${pendingDelete.nameId}. ${t.crud.confirmDeleteProjectMsg}` : t.crud.confirmDeleteProjectMsg}
          confirmLabel={t.ux.confirmProceed}
          cancelLabel={t.companies.cancel}
          busy={deleting}
          onCancel={() => setPendingDelete(null)}
          onConfirm={async () => {
            if (!activeCompanyId || !pendingDelete) return;
            setDeleting(true);
            try {
              await apiFetch(`/projects/${pendingDelete.id}`, { method: "DELETE", companyId: activeCompanyId });
              setPendingDelete(null);
              showToast(t.crud.toastProjectDeleted, "success");
              await loadProjects();
            } catch (err) {
              setPendingDelete(null);
              setError(err instanceof Error ? err.message : "Error");
            } finally {
              setDeleting(false);
            }
          }}
        />
      </div>
    </WorkspaceShell>
  );
}
