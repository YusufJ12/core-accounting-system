"use client";

import React, { useRef, useState } from "react";
import { ImagePlus, Plus, Trash2 } from "lucide-react";
import { ModalShell } from "@/components/ui/ModalShell";
import { UserAvatar } from "@/components/ui/UserAvatar";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { apiFetch } from "@/lib/api";
import { resizeImageToAvatarDataUrl } from "@/lib/avatar";
import { getDictionary } from "@/i18n";
import type {
  CompanyDto,
  CompanyRole,
  CreateUserRequest,
  Language,
  SystemRole,
  UserOriginType,
} from "@/types/accounting";

interface Props {
  language: Language;
  companies: CompanyDto[];
  onCreated: () => Promise<void>;
}

export function AddUserDialog({ language, companies, onCreated }: Props) {
  const t = getDictionary(language);
  const fileRef = useRef<HTMLInputElement>(null);
  const [open, setOpen] = useState(false);

  const [email, setEmail] = useState("");
  const [fullName, setFullName] = useState("");
  const [password, setPassword] = useState("");
  const [originType, setOriginType] = useState<UserOriginType>("ExternalClient");
  const [preferredLanguage, setPreferredLanguage] = useState<Language>("id");
  const [selectedCompanyId, setSelectedCompanyId] = useState(companies[0]?.id ?? "");
  const [companyRole, setCompanyRole] = useState<CompanyRole>("ClientInput");
  const [avatarDataUrl, setAvatarDataUrl] = useState<string | null>(null);
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);

  const openModal = () => {
    setError("");
    if (!selectedCompanyId && companies.length > 0) setSelectedCompanyId(companies[0].id);
    setOpen(true);
  };

  const handleOriginChange = (nextOrigin: UserOriginType) => {
    setOriginType(nextOrigin);
    setCompanyRole(nextOrigin === "ExternalClient" ? "ClientInput" : "FirmAccountant");
  };

  const handlePhotoPick = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    e.target.value = "";
    if (!file) return;
    try {
      setAvatarDataUrl(await resizeImageToAvatarDataUrl(file));
      setError("");
    } catch {
      setError(t.avatar.photoInvalidErr);
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError("");

    const systemRole: SystemRole = originType === "ExternalClient" ? "ClientUser" : "FirmStaff";
    const payload: CreateUserRequest = {
      email,
      fullName,
      password,
      originType,
      systemRole,
      preferredLanguage,
      companyAccesses: selectedCompanyId ? [{ companyId: selectedCompanyId, companyRole }] : [],
      avatarDataUrl,
    };

    try {
      await apiFetch("/users", { method: "POST", body: JSON.stringify(payload) });
      await onCreated();
      setEmail("");
      setFullName("");
      setPassword("");
      setAvatarDataUrl(null);
      setOpen(false);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setSaving(false);
    }
  };

  return (
    <>
      <button
        type="button"
        onClick={openModal}
        className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white text-xs font-semibold"
      >
        <Plus className="w-4 h-4" aria-hidden="true" />
        <span>{t.users.addUser}</span>
      </button>

      <ModalShell
        open={open}
        onClose={() => setOpen(false)}
        size="lg"
        closeLabel={t.companies.cancel}
        title={t.users.addUser}
        footer={
          <>
            <button type="button" onClick={() => setOpen(false)} className="h-9 px-3 rounded-md border border-[#cbd5e1] text-[#334155]">
              {t.companies.cancel}
            </button>
            <button type="submit" form="add-user-form" disabled={saving} className="h-9 px-4 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white font-semibold">
              {t.users.saveUser}
            </button>
          </>
        }
      >
        <form id="add-user-form" onSubmit={handleSubmit} className="space-y-3">
          {error && <AlertBanner tone="error">{error}</AlertBanner>}

          <div className="flex flex-wrap items-center gap-3 p-2.5 rounded-md bg-[#f8fafc] border border-[#e2e8f0]">
            <UserAvatar fullName={fullName || "User"} avatarDataUrl={avatarDataUrl} size="lg" />
            <div className="flex flex-wrap items-center gap-2">
              <input ref={fileRef} type="file" accept="image/png,image/jpeg,image/webp" onChange={(e) => void handlePhotoPick(e)} className="sr-only" />
              <button type="button" onClick={() => fileRef.current?.click()} className="inline-flex items-center gap-1.5 h-8 px-2.5 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-[#0f172a] font-medium">
                <ImagePlus className="w-3.5 h-3.5 text-[#1e3a8a]" aria-hidden="true" />
                <span>{t.avatar.uploadPhotoBtn}</span>
              </button>
              {avatarDataUrl && (
                <button type="button" onClick={() => setAvatarDataUrl(null)} className="inline-flex items-center gap-1 h-8 px-2.5 rounded-md border border-red-200 bg-white text-[#b91c1c]">
                  <Trash2 className="w-3.5 h-3.5" aria-hidden="true" />
                  <span>{t.avatar.removePhotoBtn}</span>
                </button>
              )}
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label htmlFor="u-name" className="block font-medium text-[#334155] mb-1">{t.users.name} *</label>
              <input id="u-name" required value={fullName} onChange={(e) => setFullName(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
            </div>
            <div>
              <label htmlFor="u-email" className="block font-medium text-[#334155] mb-1">{t.users.email} *</label>
              <input id="u-email" type="email" required spellCheck={false} value={email} onChange={(e) => setEmail(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
            </div>
          </div>

          <div>
            <label htmlFor="u-pass" className="block font-medium text-[#334155] mb-1">{t.users.password} *</label>
            <input id="u-pass" type="password" required minLength={6} value={password} onChange={(e) => setPassword(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label htmlFor="u-origin" className="block font-medium text-[#334155] mb-1">{t.users.origin}</label>
              <select id="u-origin" value={originType} onChange={(e) => handleOriginChange(e.target.value as UserOriginType)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
                <option value="ExternalClient">{t.roles.ExternalClient}</option>
                <option value="InternalFirm">{t.roles.InternalFirm}</option>
              </select>
            </div>
            <div>
              <label htmlFor="u-lang" className="block font-medium text-[#334155] mb-1">{t.users.language}</label>
              <select id="u-lang" value={preferredLanguage} onChange={(e) => setPreferredLanguage(e.target.value as Language)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
                <option value="id">Indonesia</option>
                <option value="zh">简体中文</option>
              </select>
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label htmlFor="u-comp" className="block font-medium text-[#334155] mb-1">{t.users.assignCompany}</label>
              <select id="u-comp" value={selectedCompanyId} onChange={(e) => setSelectedCompanyId(e.target.value)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
                {companies.map((c) => (
                  <option key={c.id} value={c.id}>{c.code} - {c.name}</option>
                ))}
              </select>
            </div>
            <div>
              <label htmlFor="u-role" className="block font-medium text-[#334155] mb-1">{t.users.companyRole}</label>
              <select id="u-role" value={companyRole} onChange={(e) => setCompanyRole(e.target.value as CompanyRole)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
                {originType === "ExternalClient" ? (
                  <>
                    <option value="ClientInput">{t.roles.ClientInput}</option>
                    <option value="ClientViewer">{t.roles.ClientViewer}</option>
                  </>
                ) : (
                  <option value="FirmAccountant">{t.roles.FirmAccountant}</option>
                )}
              </select>
            </div>
          </div>
        </form>
      </ModalShell>
    </>
  );
}
