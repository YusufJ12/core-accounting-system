"use client";

import React, { useCallback, useEffect, useState } from "react";
import { Plus } from "lucide-react";
import { WorkspaceShell } from "@/components/WorkspaceShell";
import { ModalShell } from "@/components/ui/ModalShell";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { apiFetch } from "@/lib/api";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { CompanyProjectDto } from "@/types/accounting";

export default function ProjectsPage() {
  const { user, activeCompanyId, language } = useWorkspace();
  const t = getDictionary(language);
  const isInternal = user?.originType === "InternalFirm";

  const [projects, setProjects] = useState<CompanyProjectDto[]>([]);
  const [loadedCompanyId, setLoadedCompanyId] = useState<string | null>(null);
  const [error, setError] = useState("");

  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<CompanyProjectDto | null>(null);
  const [code, setCode] = useState("");
  const [nameId, setNameId] = useState("");
  const [nameZh, setNameZh] = useState("");
  const [category, setCategory] = useState("Kavling");
  const [formError, setFormError] = useState("");
  const [saving, setSaving] = useState(false);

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
    return () => {
      active = false;
    };
  }, [activeCompanyId]);

  const openModal = (item: CompanyProjectDto | null) => {
    setEditing(item);
    setCode(item?.code ?? "");
    setNameId(item?.nameId ?? "");
    setNameZh(item?.nameZh ?? "");
    setCategory(item?.category ?? "Proyek");
    setFormError("");
    setModalOpen(true);
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!activeCompanyId) return;
    setSaving(true);
    setFormError("");
    try {
      if (editing) {
        await apiFetch(`/projects/${editing.id}`, {
          method: "PUT",
          companyId: activeCompanyId,
          body: JSON.stringify({
            nameId,
            nameZh: nameZh.trim() || null,
            category,
            isActive: editing.isActive,
          }),
        });
      } else {
        await apiFetch("/projects", {
          method: "POST",
          companyId: activeCompanyId,
          body: JSON.stringify({
            code,
            nameId,
            nameZh: nameZh.trim() || null,
            category,
          }),
        });
      }
      await loadProjects();
      setModalOpen(false);
    } catch (err) {
      setFormError(err instanceof Error ? err.message : "Error");
    } finally {
      setSaving(false);
    }
  };

  const loading = Boolean(activeCompanyId && loadedCompanyId !== activeCompanyId && !error);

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
              onClick={() => openModal(null)}
              className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white text-xs font-semibold"
            >
              <Plus className="w-4 h-4" aria-hidden="true" />
              <span>{t.projects.addProject}</span>
            </button>
          )}
        </div>

        {error && <AlertBanner tone="error">{error}</AlertBanner>}

        <div tabIndex={0} role="region" aria-labelledby="projects-table-title" className="table-wrapper">
          <table className="fin-table fin-table-responsive">
            <caption id="projects-table-title" className="sr-only">
              {t.projects.title}
            </caption>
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
                <tr>
                  <td colSpan={isInternal ? 6 : 5} className="text-center py-6 text-[#475569]">
                    {t.common.loading}
                  </td>
                </tr>
              ) : projects.length === 0 ? (
                <tr>
                  <td colSpan={isInternal ? 6 : 5} className="text-center py-6 text-[#475569]">
                    {t.projects.empty}
                  </td>
                </tr>
              ) : (
                projects.map((p) => (
                  <tr key={p.id}>
                    <td data-label={t.projects.code} className="font-mono-num font-semibold text-[#1e3a8a]">
                      {p.code}
                    </td>
                    <td data-label={t.projects.nameId} className="font-medium text-[#0f172a]">
                      {p.nameId}
                    </td>
                    <td data-label={t.projects.nameZh} className="text-[#475569]">
                      {p.nameZh ?? "-"}
                    </td>
                    <td data-label={t.projects.category}>{p.category}</td>
                    <td data-label={t.coa.status}>
                      <span className="px-2 py-0.5 rounded text-[11px] bg-teal-50 text-[#0f766e] border border-teal-200 font-medium">
                        {p.isActive ? t.coa.active : t.coa.inactive}
                      </span>
                    </td>
                    {isInternal && (
                      <td data-label={t.periods.action}>
                        <button
                          type="button"
                          onClick={() => openModal(p)}
                          className="px-2 py-1 rounded text-[11px] font-semibold border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9]"
                        >
                          Edit
                        </button>
                      </td>
                    )}
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>

        <ModalShell
          open={modalOpen}
          onClose={() => setModalOpen(false)}
          size="md"
          closeLabel={t.companies.cancel}
          title={editing ? t.projects.editProject : t.projects.addProject}
          footer={
            <>
              <button
                type="button"
                onClick={() => setModalOpen(false)}
                className="h-9 px-3 rounded-md border border-[#cbd5e1] text-[#334155]"
              >
                {t.companies.cancel}
              </button>
              <button
                type="submit"
                form="project-form"
                disabled={saving}
                className="h-9 px-4 rounded-md bg-[#1e3a8a] text-white font-semibold"
              >
                {t.projects.save}
              </button>
            </>
          }
        >
          <form id="project-form" onSubmit={handleSubmit} className="space-y-3">
            {formError && <AlertBanner tone="error">{formError}</AlertBanner>}
            <div className="grid grid-cols-2 gap-3">
              <div>
                <label htmlFor="pr-code" className="block font-medium text-[#334155] mb-1">
                  {t.projects.code} *
                </label>
                <input
                  id="pr-code"
                  required
                  disabled={Boolean(editing)}
                  autoCorrect="off"
                  autoCapitalize="none"
                  spellCheck={false}
                  value={code}
                  onChange={(e) => setCode(e.target.value.toUpperCase())}
                  className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num disabled:bg-[#f1f5f9]"
                />
              </div>
              <div>
                <label htmlFor="pr-cat" className="block font-medium text-[#334155] mb-1">
                  {t.projects.category}
                </label>
                <input
                  id="pr-cat"
                  required
                  value={category}
                  onChange={(e) => setCategory(e.target.value)}
                  className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md"
                />
              </div>
            </div>
            <div>
              <label htmlFor="pr-name-id" className="block font-medium text-[#334155] mb-1">
                {t.projects.nameId} *
              </label>
              <input
                id="pr-name-id"
                required
                value={nameId}
                onChange={(e) => setNameId(e.target.value)}
                className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md"
              />
            </div>
            <div>
              <label htmlFor="pr-name-zh" className="block font-medium text-[#334155] mb-1">
                {t.projects.nameZh}
              </label>
              <input
                id="pr-name-zh"
                value={nameZh}
                onChange={(e) => setNameZh(e.target.value)}
                className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md"
              />
            </div>
          </form>
        </ModalShell>
      </div>
    </WorkspaceShell>
  );
}
