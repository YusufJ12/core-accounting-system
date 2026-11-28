"use client";

import React, { useRef, useState } from "react";
import { ImagePlus, Trash2 } from "lucide-react";
import { PasswordChangeForm } from "@/components/settings/PasswordChangeForm";
import { UserAvatar } from "@/components/ui/UserAvatar";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { useToast } from "@/context/ToastContext";
import { apiFetch } from "@/lib/api";
import { resizeImageToAvatarDataUrl } from "@/lib/avatar";
import { getDictionary } from "@/i18n";
import type { AuthResponse, Language, UserProfileDto } from "@/types/accounting";

interface Props {
  user: UserProfileDto;
  language: Language;
  onProfileSaved: (res: AuthResponse) => void;
  onRefreshPublicSettings: () => Promise<void>;
}

function fallbackUsernameFromEmail(email: string): string {
  const local = (email.split("@")[0] ?? "").trim().toLowerCase().replace(/[^a-z0-9._-]+/g, "_").replace(/^[._-]+|[._-]+$/g, "");
  if (!local) return "user";
  return local.length < 3 ? `${local}_usr` : local.slice(0, 56);
}

export function ProfileSettingsPanel({ user, language, onProfileSaved, onRefreshPublicSettings }: Props) {
  const t = getDictionary(language);
  const { showToast } = useToast();
  const fullNameRef = useRef<HTMLInputElement>(null);
  const usernameRef = useRef<HTMLInputElement>(null);
  const emailRef = useRef<HTMLInputElement>(null);
  const fileInputRef = useRef<HTMLInputElement>(null);

  const initialUsername = user.username?.trim() || fallbackUsernameFromEmail(user.email);
  const [fullName, setFullName] = useState(user.fullName);
  const [username, setUsername] = useState(initialUsername);
  const [email, setEmail] = useState(user.email);
  const [preferredLanguage, setPreferredLanguage] = useState<Language>(user.preferredLanguage);
  const [avatarDataUrl, setAvatarDataUrl] = useState<string | null>(user.avatarDataUrl ?? null);
  const [nameTouched, setNameTouched] = useState(false);
  const [usernameTouched, setUsernameTouched] = useState(false);
  const [emailTouched, setEmailTouched] = useState(false);
  const [nameErr, setNameErr] = useState("");
  const [usernameErr, setUsernameErr] = useState("");
  const [emailErr, setEmailErr] = useState("");
  const [profileSaving, setProfileSaving] = useState(false);
  const [profileStatus, setProfileStatus] = useState("");
  const [profileError, setProfileError] = useState("");

  const validateName = (val: string) => (!val.trim() ? t.settings.requiredField : "");
  const validateUsername = (val: string) => {
    const clean = val.trim().toLowerCase();
    if (!clean) return t.settings.requiredField;
    return /^[a-z0-9][a-z0-9._-]{2,63}$/.test(clean) ? "" : t.picker.invalidUsername;
  };
  const validateEmail = (val: string) =>
    !val.trim() ? t.settings.requiredField : !val.includes("@") ? t.settings.invalidEmail : "";

  const handlePhotoPick = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    e.target.value = "";
    if (!file) return;
    try {
      const dataUrl = await resizeImageToAvatarDataUrl(file);
      setAvatarDataUrl(dataUrl);
      setProfileError("");
      setProfileStatus("");
    } catch {
      setProfileError(t.avatar.photoInvalidErr);
    }
  };

  const handleProfileSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    const nErr = validateName(fullName);
    const uErr = validateUsername(username);
    const eErr = validateEmail(email);
    setNameErr(nErr);
    setUsernameErr(uErr);
    setEmailErr(eErr);
    if (nErr) { fullNameRef.current?.focus(); return; }
    if (uErr) { usernameRef.current?.focus(); return; }
    if (eErr) { emailRef.current?.focus(); return; }

    setProfileSaving(true);
    setProfileStatus("");
    setProfileError("");
    try {
      const res = await apiFetch<AuthResponse>("/auth/profile", {
        method: "PUT",
        body: JSON.stringify({
          fullName,
          username: username.trim().toLowerCase(),
          email,
          preferredLanguage,
          avatarDataUrl,
          updateAvatar: true,
        }),
      });
      onProfileSaved(res);
      await onRefreshPublicSettings();
      setProfileStatus(t.settings.profileSaved);
      showToast(t.settings.profileSaved, "success");
    } catch (err) {
      const msg = err instanceof Error ? err.message : "Error";
      setProfileError(msg);
      showToast(msg, "error");
    } finally {
      setProfileSaving(false);
    }
  };

  return (
    <div className="grid grid-cols-1 lg:grid-cols-2 gap-4 text-xs">
      <form method="post" aria-labelledby="profile-form-heading" onSubmit={handleProfileSubmit} className="bg-white border border-[#e2e8f0] rounded-md p-4 space-y-3">
        <div>
          <h2 id="profile-form-heading" className="text-sm font-semibold text-[#0f172a]">{t.settings.profileLegend}</h2>
          <p className="text-[#475569] mt-0.5">{t.settings.profileDesc}</p>
        </div>

        {profileError && <AlertBanner tone="error">{profileError}</AlertBanner>}
        {profileStatus && <AlertBanner tone="success">{profileStatus}</AlertBanner>}

        <div className="flex flex-wrap items-center gap-3 p-3 rounded-md bg-[#f8fafc] border border-[#e2e8f0]">
          <UserAvatar fullName={fullName || user.fullName} avatarDataUrl={avatarDataUrl} size="lg" />
          <div className="flex-1 min-w-[200px] space-y-1">
            <div className="flex flex-wrap items-center gap-2">
              <span className="font-semibold text-[#0f172a]">{fullName || user.fullName}</span>
              <span className="px-1.5 py-0.5 rounded bg-[#eff6ff] border border-[#bfdbfe] text-[#1e3a8a] font-mono-num text-[11px] font-medium">
                @{username || initialUsername}
              </span>
              <span className="px-1.5 py-0.5 rounded bg-white border border-[#cbd5e1] text-[#334155] text-[10px] font-medium">
                {user.originType === "ExternalClient"
                  ? t.roles.ExternalClient
                  : user.systemRole === "FirmOwner" || user.systemRole === "FirmSupervisor"
                  ? t.roles.FirmSupervisor
                  : t.roles.FirmAccountant}
              </span>
            </div>
            <p className="text-[11px] text-[#475569]">{t.avatar.photoHint}</p>
            <div className="flex flex-wrap gap-2 pt-0.5">
              <input ref={fileInputRef} type="file" accept="image/png,image/jpeg,image/webp" onChange={(e) => void handlePhotoPick(e)} className="sr-only" />
              <button type="button" onClick={() => fileInputRef.current?.click()} className="inline-flex items-center gap-1.5 h-8 px-2.5 rounded-md border border-[#cbd5e1] bg-white hover:bg-[#f1f5f9] text-[#0f172a] font-medium">
                <ImagePlus className="w-3.5 h-3.5 text-[#1e3a8a]" aria-hidden="true" />
                <span>{t.avatar.uploadPhotoBtn}</span>
              </button>
              {avatarDataUrl && (
                <button type="button" onClick={() => { setAvatarDataUrl(null); setProfileStatus(""); }} className="inline-flex items-center gap-1 h-8 px-2.5 rounded-md border border-red-200 bg-white hover:bg-red-50 text-[#b91c1c] font-medium">
                  <Trash2 className="w-3.5 h-3.5" aria-hidden="true" />
                  <span>{t.avatar.removePhotoBtn}</span>
                </button>
              )}
            </div>
          </div>
        </div>

        <fieldset className="space-y-3">
          <legend className="sr-only">{t.settings.profileLegend}</legend>

          <div>
            <label htmlFor="prof-fullname" className="block font-medium text-[#334155] mb-1">
              {t.settings.fullNameLabel} <span aria-hidden="true">*</span>
            </label>
            <input
              ref={fullNameRef}
              id="prof-fullname"
              name="fullName"
              required
              autoComplete="name"
              aria-invalid={nameErr ? "true" : "false"}
              aria-describedby={nameErr ? "prof-name-err" : undefined}
              value={fullName}
              onChange={(e) => { setFullName(e.target.value); setNameTouched(true); if (nameErr) setNameErr(""); if (profileStatus) setProfileStatus(""); }}
              onBlur={() => { if (nameTouched) setNameErr(validateName(fullName)); }}
              className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md text-[#0f172a]"
            />
            {nameErr && <span id="prof-name-err" className="block mt-1 text-[#b91c1c]">{nameErr}</span>}
          </div>

          <div>
            <label htmlFor="prof-username" className="block font-medium text-[#334155] mb-0.5">
              {t.picker.usernameLabel} <span aria-hidden="true">*</span>
            </label>
            <span id="prof-uname-hint" className="block mb-1 text-[11px] text-[#475569]">{t.picker.usernameHint}</span>
            <input
              ref={usernameRef}
              id="prof-username"
              name="username"
              type="text"
              required
              autoComplete="username"
              spellCheck={false}
              autoCorrect="off"
              autoCapitalize="none"
              aria-invalid={usernameErr ? "true" : "false"}
              aria-describedby={usernameErr ? "prof-uname-hint prof-uname-err" : "prof-uname-hint"}
              value={username}
              onChange={(e) => { setUsername(e.target.value.toLowerCase()); setUsernameTouched(true); if (usernameErr) setUsernameErr(""); if (profileStatus) setProfileStatus(""); }}
              onBlur={() => { if (usernameTouched) setUsernameErr(validateUsername(username)); }}
              className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num text-[#0f172a]"
            />
            {usernameErr && <span id="prof-uname-err" className="block mt-1 text-[#b91c1c]">{usernameErr}</span>}
          </div>

          <div>
            <label htmlFor="prof-email" className="block font-medium text-[#334155] mb-1">
              {t.settings.emailLabel} <span aria-hidden="true">*</span>
            </label>
            <input
              ref={emailRef}
              id="prof-email"
              name="email"
              type="email"
              required
              autoComplete="email"
              spellCheck={false}
              autoCorrect="off"
              autoCapitalize="none"
              aria-invalid={emailErr ? "true" : "false"}
              aria-describedby={emailErr ? "prof-email-err" : undefined}
              value={email}
              onChange={(e) => { setEmail(e.target.value); setEmailTouched(true); if (emailErr) setEmailErr(""); if (profileStatus) setProfileStatus(""); }}
              onBlur={() => { if (emailTouched) setEmailErr(validateEmail(email)); }}
              className="w-full h-9 px-2.5 border border-[#cbd5e1] rounded-md font-mono-num text-[#0f172a]"
            />
            {emailErr && <span id="prof-email-err" className="block mt-1 text-[#b91c1c]">{emailErr}</span>}
          </div>

          <div>
            <label htmlFor="prof-lang" className="block font-medium text-[#334155] mb-1">{t.settings.defaultLangLabel}</label>
            <select id="prof-lang" name="preferredLanguage" value={preferredLanguage} onChange={(e) => setPreferredLanguage(e.target.value as Language)} className="w-full h-9 px-2 border border-[#cbd5e1] rounded-md bg-white text-[#0f172a]">
              <option value="id">Bahasa Indonesia (ID)</option>
              <option value="zh">简体中文 (ZH)</option>
            </select>
          </div>
        </fieldset>

        <div className="pt-2 border-t border-[#e2e8f0] flex justify-end">
          <button type="submit" disabled={profileSaving} className="h-9 px-4 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white font-semibold disabled:opacity-60">
            {profileSaving ? t.settings.savingBtn : t.settings.saveProfileBtn}
          </button>
        </div>
      </form>

      <PasswordChangeForm language={language} username={username || initialUsername} />
    </div>
  );
}
