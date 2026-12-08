"use client";

import React, { useRef, useState } from "react";
import { Eye, EyeOff, ImagePlus, Pencil, Trash2 } from "lucide-react";
import { ModalShell } from "@/components/ui/ModalShell";
import { UserAvatar } from "@/components/ui/UserAvatar";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { ToggleSwitch } from "@/components/ui/ToggleSwitch";
import { CompanyAccessMultiSelect, type CompanyAccessItem } from "@/components/users/CompanyAccessMultiSelect";
import { useToast } from "@/context/ToastContext";
import { apiFetch } from "@/lib/api";
import { resizeImageToAvatarDataUrl } from "@/lib/avatar";
import { getDictionary } from "@/i18n";
import type { CompanyDto, Language, SystemRole, UserSummaryDto } from "@/types/accounting";

interface Props {
  targetUser: UserSummaryDto;
  currentUserId: string;
  companies: CompanyDto[];
  language: Language;
  onUpdated: () => Promise<void>;
}

export function EditUserDialog({ targetUser, currentUserId, companies, language, onUpdated }: Props) {
  const t = getDictionary(language);
  const { showToast } = useToast();
  const fileRef = useRef<HTMLInputElement>(null);
  const [open, setOpen] = useState(false);

  const isInternal = targetUser.originType === "InternalFirm";
  const isOwner = targetUser.systemRole === "FirmOwner";
  const isSelf = targetUser.id === currentUserId;
  const initialInternalRole: "FirmStaff" | "FirmSupervisor" =
    targetUser.systemRole === "FirmSupervisor" || isOwner ? "FirmSupervisor" : "FirmStaff";

  const [fullName, setFullName] = useState(targetUser.fullName);
  const [username, setUsername] = useState(targetUser.username ?? "");
  const [email, setEmail] = useState(targetUser.email);
  const [preferredLanguage, setPreferredLanguage] = useState<Language>(targetUser.preferredLanguage);
  const [internalRole, setInternalRole] = useState<"FirmStaff" | "FirmSupervisor">(initialInternalRole);
  const [isActive, setIsActive] = useState(targetUser.isActive);
  const [newPassword, setNewPassword] = useState("");
  const [showPass, setShowPass] = useState(false);
  const [avatarDataUrl, setAvatarDataUrl] = useState<string | null>(targetUser.avatarDataUrl ?? null);
  const [hasAllCompaniesAccess, setHasAllCompaniesAccess] = useState(Boolean(targetUser.hasAllCompaniesAccess));
  const [companyAccesses, setCompanyAccesses] = useState<CompanyAccessItem[]>(() =>
    targetUser.companyAccesses.map((a) => ({ companyId: a.companyId, companyRole: a.companyRole }))
  );
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);

  const openModal = () => {
    setFullName(targetUser.fullName);
    setUsername(targetUser.username ?? "");
    setEmail(targetUser.email);
    setPreferredLanguage(targetUser.preferredLanguage);
    setInternalRole(targetUser.systemRole === "FirmSupervisor" || isOwner ? "FirmSupervisor" : "FirmStaff");
    setIsActive(targetUser.isActive);
    setNewPassword("");
    setShowPass(false);
    setAvatarDataUrl(targetUser.avatarDataUrl ?? null);
    setHasAllCompaniesAccess(Boolean(targetUser.hasAllCompaniesAccess));
    setCompanyAccesses(targetUser.companyAccesses.map((a) => ({ companyId: a.companyId, companyRole: a.companyRole })));
    setError("");
    setOpen(true);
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

  const effectiveIsSuper = isInternal && (isOwner || internalRole === "FirmSupervisor");

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError("");
    const nextSystemRole: SystemRole | undefined =
      isInternal && !isOwner ? internalRole : undefined;

    const allCompanies = isInternal && !effectiveIsSuper && hasAllCompaniesAccess;

    try {
      await apiFetch(`/users/${targetUser.id}`, {
        method: "PUT",
        body: JSON.stringify({
          username: username.trim().toLowerCase(),
          fullName,
          email,
          preferredLanguage,
          isActive,
          newPassword: newPassword.trim() || null,
          hasAllCompaniesAccess: allCompanies,
          companyAccesses: effectiveIsSuper || allCompanies ? [] : companyAccesses,
          avatarDataUrl,
          updateAvatar: true,
          ...(nextSystemRole ? { systemRole: nextSystemRole } : {}),
        }),
      });
      await onUpdated();
      showToast(t.picker.userSavedToast, "success");
      setOpen(false);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setSaving(false);
    }
  };

  const formId = `edit-u-form-${targetUser.id}`;

  return (
    <>
      <button type="button" onClick={openModal} className="inline-flex items-center gap-1 px-2 py-1 rounded text-[11px] font-medium border border-[#cbd5e1] bg-white text-[#334155] hover:bg-[#f1f5f9]">
        <Pencil className="w-3 h-3" aria-hidden="true" />
        <span>{t.settings.editUser}</span>
      </button>

      <ModalShell
        open={open}
        onClose={() => setOpen(false)}
        size="lg"
        closeLabel={t.companies.cancel}
        title={`${t.settings.editUser}: ${targetUser.fullName}`}
        footer={
          <>
            <button type="button" onClick={() => setOpen(false)} className="h-9 px-3 rounded-md border border-[#cbd5e1] text-[#334155]">{t.companies.cancel}</button>
            <button type="submit" form={formId} disabled={saving} className="h-9 px-4 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white font-semibold disabled:opacity-60">
              {saving ? t.settings.savingBtn : t.users.saveUser}
            </button>
          </>
        }
      >
        <form id={formId} method="post" onSubmit={handleSubmit} className="space-y-3 text-left">
          {error && <AlertBanner tone="error">{error}</AlertBanner>}

          <div className="flex flex-wrap items-center gap-3 p-2.5 rounded-md bg-[#f8fafc] border border-[#e2e8f0]">
            <UserAvatar fullName={fullName || targetUser.fullName} avatarDataUrl={avatarDataUrl} size="lg" />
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
              <label htmlFor={`eu-name-${targetUser.id}`} className="block font-medium text-[#334155] mb-1">{t.users.name} *</label>
              <input id={`eu-name-${targetUser.id}`} name="fullName" required autoComplete="name" value={fullName} onChange={(e) => setFullName(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md" />
            </div>
            <div>
              <label htmlFor={`eu-uname-${targetUser.id}`} className="block font-medium text-[#334155] mb-0.5">{t.picker.usernameLabel} *</label>
              <span id={`eu-uhint-${targetUser.id}`} className="block text-[10px] text-[#475569] mb-1 truncate" title={t.picker.usernameHint}>{t.picker.usernameHint}</span>
              <input id={`eu-uname-${targetUser.id}`} name="username" type="text" required pattern="^[a-z0-9][a-z0-9._-]{2,63}$" aria-describedby={`eu-uhint-${targetUser.id}`} autoComplete="off" spellCheck={false} autoCorrect="off" autoCapitalize="none" value={username} onChange={(e) => setUsername(e.target.value.toLowerCase())} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
            </div>
            <div>
              <label htmlFor={`eu-email-${targetUser.id}`} className="block font-medium text-[#334155] mb-1">{t.users.email} *</label>
              <input id={`eu-email-${targetUser.id}`} name="email" type="email" required autoComplete="email" spellCheck={false} autoCorrect="off" autoCapitalize="none" value={email} onChange={(e) => setEmail(e.target.value)} className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num" />
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label htmlFor={`eu-lang-${targetUser.id}`} className="block font-medium text-[#334155] mb-1">{t.users.language}</label>
              <select id={`eu-lang-${targetUser.id}`} name="preferredLanguage" value={preferredLanguage} onChange={(e) => setPreferredLanguage(e.target.value as Language)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white">
                <option value="id">Indonesia</option>
                <option value="zh">简体中文</option>
              </select>
            </div>
            <div>
              <label htmlFor={`eu-pass-${targetUser.id}`} className="block font-medium text-[#334155] mb-1">{t.settings.newPasswordOptional}</label>
              <div className="relative flex items-center">
                <input id={`eu-pass-${targetUser.id}`} name="newPassword" type={showPass ? "text" : "password"} minLength={8} autoComplete="new-password" value={newPassword} onChange={(e) => setNewPassword(e.target.value)} className="w-full h-9 pl-2.5 pr-9 border border-[#cbd5e1] rounded-md" />
                <button type="button" aria-pressed={showPass} aria-label={showPass ? t.settings.hidePassword : t.settings.showPassword} onClick={() => setShowPass((v) => !v)} className="absolute right-1.5 p-1 text-[#475569] hover:text-[#0f172a] rounded">
                  {showPass ? <EyeOff className="w-4 h-4" aria-hidden="true" /> : <Eye className="w-4 h-4" aria-hidden="true" />}
                </button>
              </div>
            </div>
          </div>

          {isInternal && !isOwner && (
            <div>
              <label htmlFor={`eu-role-${targetUser.id}`} className="block font-medium text-[#334155] mb-1">{t.picker.internalRoleLabel}</label>
              <select id={`eu-role-${targetUser.id}`} disabled={isSelf} value={internalRole} onChange={(e) => setInternalRole(e.target.value as "FirmStaff" | "FirmSupervisor")} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white disabled:bg-[#f8fafc]">
                <option value="FirmStaff">{t.roles.FirmAccountant}</option>
                <option value="FirmSupervisor">{t.roles.FirmSupervisor}</option>
              </select>
              {isSelf && <span className="block mt-1 text-[11px] text-[#475569]">{t.picker.selfDemoteDisabledHint}</span>}
            </div>
          )}

          {!isSelf && (
            <div className="flex items-center gap-2">
              <input id={`eu-active-${targetUser.id}`} name="isActive" type="checkbox" checked={isActive} onChange={(e) => setIsActive(e.target.checked)} />
              <label htmlFor={`eu-active-${targetUser.id}`} className="text-[#0f172a] font-medium">{t.settings.activeStatus}</label>
            </div>
          )}

          {effectiveIsSuper ? (
            <AlertBanner tone="info">{t.picker.supervisorAutoAllNote}</AlertBanner>
          ) : (
            <div className="space-y-2.5">
              {isInternal && (
                <ToggleSwitch
                  checked={hasAllCompaniesAccess}
                  onChange={setHasAllCompaniesAccess}
                  label={t.rev29.allCompaniesToggleLabel}
                />
              )}
              {isInternal && hasAllCompaniesAccess ? (
                <AlertBanner tone="info">{t.rev29.allCompaniesToggleHint}</AlertBanner>
              ) : (
                <CompanyAccessMultiSelect companies={companies} originType={targetUser.originType} value={companyAccesses} onChange={setCompanyAccesses} language={language} idPrefix={`eu-${targetUser.id}`} />
              )}
            </div>
          )}
        </form>
      </ModalShell>
    </>
  );
}
