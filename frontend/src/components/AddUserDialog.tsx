"use client";

import React, { useRef, useState } from "react";
import { Eye, EyeOff, ImagePlus, Plus, Trash2 } from "lucide-react";
import { ModalShell } from "@/components/ui/ModalShell";
import { UserAvatar } from "@/components/ui/UserAvatar";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { ToggleSwitch } from "@/components/ui/ToggleSwitch";
import { CompanyAccessMultiSelect, type CompanyAccessItem } from "@/components/users/CompanyAccessMultiSelect";
import { useToast } from "@/context/ToastContext";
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
  const { showToast } = useToast();
  const fileRef = useRef<HTMLInputElement>(null);
  const [open, setOpen] = useState(false);

  const [email, setEmail] = useState("");
  const [username, setUsername] = useState("");
  const [usernameManual, setUsernameManual] = useState(false);
  const [fullName, setFullName] = useState("");
  const [password, setPassword] = useState("");
  const [showPass, setShowPass] = useState(false);
  const [originType, setOriginType] = useState<UserOriginType>("ExternalClient");
  const [internalRole, setInternalRole] = useState<"FirmStaff" | "FirmSupervisor">("FirmStaff");
  const [preferredLanguage, setPreferredLanguage] = useState<Language>("id");
  const [hasAllCompaniesAccess, setHasAllCompaniesAccess] = useState(false);
  const [companyAccesses, setCompanyAccesses] = useState<CompanyAccessItem[]>(() =>
    companies[0] ? [{ companyId: companies[0].id, companyRole: "ClientInput" }] : []
  );
  const [avatarDataUrl, setAvatarDataUrl] = useState<string | null>(null);
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);

  const openModal = () => {
    setError("");
    setShowPass(false);
    if (companyAccesses.length === 0 && companies[0]) {
      const defRole: CompanyRole = originType === "ExternalClient" ? "ClientInput" : "FirmAccountant";
      setCompanyAccesses([{ companyId: companies[0].id, companyRole: defRole }]);
    }
    setOpen(true);
  };

  const handleOriginChange = (nextOrigin: UserOriginType) => {
    setOriginType(nextOrigin);
    if (nextOrigin === "ExternalClient") {
      setInternalRole("FirmStaff");
      setHasAllCompaniesAccess(false);
      setCompanyAccesses((prev) => prev.map((x) => ({ ...x, companyRole: "ClientInput" })));
    } else {
      setCompanyAccesses((prev) => prev.map((x) => ({ ...x, companyRole: "FirmAccountant" })));
    }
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

  const isSupervisorAssign = originType === "InternalFirm" && internalRole === "FirmSupervisor";

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError("");

    const systemRole: SystemRole = originType === "ExternalClient" ? "ClientUser" : internalRole;
    const allCompanies = originType === "InternalFirm" && !isSupervisorAssign && hasAllCompaniesAccess;
    const payload: CreateUserRequest = {
      username: username.trim().toLowerCase(),
      email,
      fullName,
      password,
      originType,
      systemRole,
      preferredLanguage,
      hasAllCompaniesAccess: allCompanies,
      companyAccesses: isSupervisorAssign || allCompanies ? [] : companyAccesses,
      avatarDataUrl,
    };

    try {
      await apiFetch("/users", { method: "POST", body: JSON.stringify(payload) });
      await onCreated();
      showToast(t.picker.userCreatedToast, "success");
      setEmail("");
      setUsername("");
      setUsernameManual(false);
      setFullName("");
      setPassword("");
      setShowPass(false);
      setAvatarDataUrl(null);
      setOriginType("ExternalClient");
      setInternalRole("FirmStaff");
      setHasAllCompaniesAccess(false);
      setCompanyAccesses(companies[0] ? [{ companyId: companies[0].id, companyRole: "ClientInput" }] : []);
      setOpen(false);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setSaving(false);
    }
  };

  return (
    <>
      <button type="button" onClick={openModal} className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white text-xs font-semibold">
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
            <button type="button" onClick={() => setOpen(false)} className="h-9 px-3 rounded-md border border-[#cbd5e1] text-[#334155]">{t.companies.cancel}</button>
            <button type="submit" form="add-user-form" disabled={saving} className="h-9 px-4 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white font-semibold disabled:opacity-60">{t.users.saveUser}</button>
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

          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <div>
              <label htmlFor="u-name" className="block font-medium text-[#334155] mb-1">{t.users.name} *</label>
              <input id="u-name" name="fullName" required autoComplete="name" value={fullName} onChange={(e) => setFullName(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
            </div>
            <div>
              <label htmlFor="u-username" className="block font-medium text-[#334155] mb-0.5">{t.picker.usernameLabel} *</label>
              <span id="u-uname-hint" className="block text-[10px] text-[#475569] mb-1 truncate" title={t.picker.usernameHint}>{t.picker.usernameHint}</span>
              <input
                id="u-username"
                name="username"
                type="text"
                required
                pattern="^[a-z0-9][a-z0-9._-]{2,63}$"
                aria-describedby="u-uname-hint"
                autoComplete="off"
                spellCheck={false}
                autoCorrect="off"
                autoCapitalize="none"
                value={username}
                onChange={(e) => { setUsernameManual(true); setUsername(e.target.value.toLowerCase()); }}
                className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num"
              />
            </div>
            <div>
              <label htmlFor="u-email" className="block font-medium text-[#334155] mb-1">{t.users.email} *</label>
              <input
                id="u-email"
                name="email"
                type="email"
                required
                autoComplete="email"
                spellCheck={false}
                autoCorrect="off"
                autoCapitalize="none"
                value={email}
                onChange={(e) => {
                  const next = e.target.value;
                  setEmail(next);
                  if (!usernameManual) {
                    const derived = (next.split("@")[0] ?? "").toLowerCase().replace(/[^a-z0-9._-]+/g, "_").replace(/^[._-]+|[._-]+$/g, "");
                    setUsername(derived);
                  }
                }}
                className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num"
              />
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <div>
              <label htmlFor="u-pass" className="block font-medium text-[#334155] mb-1">{t.users.password} *</label>
              <div className="relative flex items-center">
                <input id="u-pass" name="password" type={showPass ? "text" : "password"} required minLength={8} autoComplete="new-password" value={password} onChange={(e) => setPassword(e.target.value)} className="w-full h-9 pl-2.5 pr-9 border border-[#cbd5e1] rounded-md" />
                <button type="button" aria-pressed={showPass} aria-label={showPass ? t.settings.hidePassword : t.settings.showPassword} onClick={() => setShowPass((v) => !v)} className="absolute right-1.5 p-1 text-[#475569] hover:text-[#0f172a] rounded">
                  {showPass ? <EyeOff className="w-4 h-4" aria-hidden="true" /> : <Eye className="w-4 h-4" aria-hidden="true" />}
                </button>
              </div>
            </div>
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

          {originType === "InternalFirm" && (
            <div>
              <label htmlFor="u-sysrole" className="block font-medium text-[#334155] mb-1">{t.picker.internalRoleLabel}</label>
              <select id="u-sysrole" value={internalRole} onChange={(e) => setInternalRole(e.target.value as "FirmStaff" | "FirmSupervisor")} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
                <option value="FirmStaff">{t.roles.FirmAccountant}</option>
                <option value="FirmSupervisor">{t.roles.FirmSupervisor}</option>
              </select>
            </div>
          )}

          {isSupervisorAssign ? (
            <AlertBanner tone="info">{t.picker.supervisorAutoAllNote}</AlertBanner>
          ) : (
            <div className="space-y-2.5">
              {originType === "InternalFirm" && (
                <ToggleSwitch
                  checked={hasAllCompaniesAccess}
                  onChange={setHasAllCompaniesAccess}
                  label={t.rev29.allCompaniesToggleLabel}
                />
              )}
              {originType === "InternalFirm" && hasAllCompaniesAccess ? (
                <AlertBanner tone="info">{t.rev29.allCompaniesToggleHint}</AlertBanner>
              ) : (
                <CompanyAccessMultiSelect companies={companies} originType={originType} value={companyAccesses} onChange={setCompanyAccesses} language={language} idPrefix="u-add-comp" />
              )}
            </div>
          )}
        </form>
      </ModalShell>
    </>
  );
}
