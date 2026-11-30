"use client";

import React, { useRef, useState } from "react";
import { Eye, EyeOff } from "lucide-react";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { useToast } from "@/context/ToastContext";
import { apiFetch, setStoredToken } from "@/lib/api";
import { getDictionary } from "@/i18n";
import type { Language } from "@/types/accounting";

export function PasswordChangeForm({ language, username = "" }: { language: Language; username?: string }) {
  const t = getDictionary(language);
  const { showToast } = useToast();
  const newPassRef = useRef<HTMLInputElement>(null);

  const [currentPassword, setCurrentPassword] = useState("");
  const [newPassword, setNewPassword] = useState("");
  const [showCurrent, setShowCurrent] = useState(false);
  const [showNew, setShowNew] = useState(false);
  const [passTouched, setPassTouched] = useState(false);
  const [newPassErr, setNewPassErr] = useState("");
  const [passSaving, setPassSaving] = useState(false);
  const [passStatus, setPassStatus] = useState("");
  const [passError, setPassError] = useState("");

  const handlePasswordSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (newPassword.length < 8) {
      setNewPassErr(t.settings.passwordTooShort);
      newPassRef.current?.focus();
      return;
    }

    setPassSaving(true);
    setPassStatus("");
    setPassError("");
    try {
      const res = await apiFetch<{ updated: boolean; accessToken?: string }>("/auth/password", {
        method: "PUT",
        body: JSON.stringify({ currentPassword, newPassword }),
      });
      if (res?.accessToken) {
        setStoredToken(res.accessToken);
      }
      setCurrentPassword("");
      setNewPassword("");
      setPassTouched(false);
      setPassStatus(t.settings.passwordSaved);
      showToast(t.settings.passwordSaved, "success");
    } catch (err) {
      const msg = err instanceof Error ? err.message : "Error";
      setPassError(msg);
      showToast(msg, "error");
    } finally {
      setPassSaving(false);
    }
  };

  return (
    <form
      method="post"
      aria-labelledby="password-form-heading"
      onSubmit={handlePasswordSubmit}
      className="bg-white border border-[#e2e8f0] rounded-md p-4 space-y-3"
    >
      <input type="text" name="username" autoComplete="username" value={username} readOnly tabIndex={-1} aria-hidden="true" className="sr-only" />
      <div>
        <h2 id="password-form-heading" className="text-sm font-semibold text-[#0f172a]">
          {t.settings.passwordLegend}
        </h2>
        <p className="text-[#475569] mt-0.5">{t.settings.passwordDesc}</p>
      </div>

      {passError && <AlertBanner tone="error">{passError}</AlertBanner>}
      {passStatus && <AlertBanner tone="success">{passStatus}</AlertBanner>}

      <fieldset className="space-y-3">
        <legend className="sr-only">{t.settings.passwordLegend}</legend>

        <div>
          <label htmlFor="cur-pass" className="block font-medium text-[#334155] mb-1">
            {t.settings.currentPasswordLabel} <span aria-hidden="true">*</span>
          </label>
          <div className="relative flex items-center">
            <input
              id="cur-pass"
              name="currentPassword"
              type={showCurrent ? "text" : "password"}
              required
              autoComplete="current-password"
              value={currentPassword}
              onChange={(e) => setCurrentPassword(e.target.value)}
              className="w-full h-9 pl-2.5 pr-9 border border-[#cbd5e1] rounded-md text-[#0f172a]"
            />
            <button
              type="button"
              aria-pressed={showCurrent}
              aria-label={showCurrent ? t.settings.hidePassword : t.settings.showPassword}
              onClick={() => setShowCurrent((v) => !v)}
              className="absolute right-1.5 p-1 text-[#475569] hover:text-[#0f172a] rounded"
            >
              {showCurrent ? <EyeOff className="w-4 h-4" aria-hidden="true" /> : <Eye className="w-4 h-4" aria-hidden="true" />}
            </button>
          </div>
        </div>

        <div>
          <label htmlFor="new-pass" className="block font-medium text-[#334155] mb-1">
            {t.settings.newPasswordLabel} <span aria-hidden="true">*</span>
          </label>
          <div className="relative flex items-center">
            <input
              ref={newPassRef}
              id="new-pass"
              name="newPassword"
              type={showNew ? "text" : "password"}
              required
              minLength={8}
              autoComplete="new-password"
              aria-invalid={newPassErr ? "true" : undefined}
              aria-describedby={newPassErr ? "new-pass-err" : undefined}
              value={newPassword}
              onChange={(e) => {
                setNewPassword(e.target.value);
                setPassTouched(true);
                if (newPassErr && e.target.value.length >= 8) setNewPassErr("");
              }}
              onBlur={() => {
                if (passTouched && newPassword.length > 0 && newPassword.length < 8) {
                  setNewPassErr(t.settings.passwordTooShort);
                }
              }}
              className="w-full h-9 pl-2.5 pr-9 border border-[#cbd5e1] rounded-md text-[#0f172a]"
            />
            <button
              type="button"
              aria-pressed={showNew}
              aria-label={showNew ? t.settings.hidePassword : t.settings.showPassword}
              onClick={() => setShowNew((v) => !v)}
              className="absolute right-1.5 p-1 text-[#475569] hover:text-[#0f172a] rounded"
            >
              {showNew ? <EyeOff className="w-4 h-4" aria-hidden="true" /> : <Eye className="w-4 h-4" aria-hidden="true" />}
            </button>
          </div>
          {newPassErr && (
            <span id="new-pass-err" className="block mt-1 text-[#b91c1c]">
              {newPassErr}
            </span>
          )}
        </div>
      </fieldset>

      <div className="pt-2 border-t border-[#e2e8f0] flex justify-end">
        <button
          type="submit"
          disabled={passSaving}
          className="h-9 px-4 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white font-semibold disabled:opacity-60"
        >
          {passSaving ? t.settings.savingBtn : t.settings.changePasswordBtn}
        </button>
      </div>
    </form>
  );
}
