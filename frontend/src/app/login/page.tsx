"use client";

import React, { useState, useSyncExternalStore } from "react";
import { useRouter } from "next/navigation";
import { Eye, EyeOff, LockKeyhole } from "lucide-react";
import { AppFooter } from "@/components/AppFooter";
import { AlertBanner } from "@/components/ui/AlertBanner";
import { BrandMark } from "@/components/ui/BrandMark";
import { ApiError, apiFetch } from "@/lib/api";
import { useWorkspace } from "@/context/WorkspaceContext";
import { getDictionary } from "@/i18n";
import type { AuthResponse, Language } from "@/types/accounting";

export default function LoginPage() {
  const router = useRouter();
  const { loginWithToken, systemSettings } = useWorkspace();

  const [lang, setLang] = useState<Language>("id");
  const [identifier, setIdentifier] = useState("");
  const [password, setPassword] = useState("");
  const [showPassword, setShowPassword] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [errorMsg, setErrorMsg] = useState("");
  const sessionExpired = useSyncExternalStore(
    () => () => {},
    () => new URLSearchParams(window.location.search).get("expired") === "1",
    () => false
  );

  const t = getDictionary(lang);
  const appName = lang === "zh" ? systemSettings.appNameZh || systemSettings.appNameId : systemSettings.appNameId;
  const appSub = lang === "zh" ? systemSettings.appSubtitleZh || systemSettings.appSubtitleId : systemSettings.appSubtitleId;
  const firmName = lang === "zh" ? systemSettings.firmNameZh || systemSettings.firmNameId : systemSettings.firmNameId;

  const handleSubmit = async (e: React.FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    setSubmitting(true);
    setErrorMsg("");

    try {
      const res = await apiFetch<AuthResponse>("/auth/login", {
        method: "POST",
        body: JSON.stringify({ email: identifier, identifier, password }),
      });
      await loginWithToken(res.accessToken, res.user);
      router.replace("/");
    } catch (err) {
      if (err instanceof ApiError && err.status === 401) {
        setErrorMsg(t.login.invalidCredentials);
      } else if (err instanceof ApiError && err.status === 429) {
        setErrorMsg(err.message);
      } else {
        setErrorMsg(t.login.networkError);
      }
      setSubmitting(false);
    }
  };

  return (
    <div className="min-h-screen flex flex-col bg-[#f8fafc]">
      <main className="flex-1 flex items-center justify-center px-4 py-8">
        <div className="w-full max-w-md space-y-4">
          <div className="bg-white border border-[#e2e8f0] rounded-md p-6">
            <div className="flex items-center justify-between gap-2 pb-4 mb-5 border-b border-[#e2e8f0]">
              <div className="flex items-center gap-2.5 min-w-0">
                <BrandMark settings={systemSettings} alt="" />
                <div className="min-w-0">
                  <div className="text-sm font-semibold text-[#0f172a] truncate">{appName}</div>
                  <div className="text-[11px] text-[#475569] truncate">{firmName || appSub}</div>
                </div>
              </div>

              <div className="inline-flex rounded-md border border-[#cbd5e1] overflow-hidden text-xs shrink-0">
                <button
                  type="button"
                  onClick={() => setLang("id")}
                  aria-pressed={lang === "id"}
                  className={`px-2 py-1 font-medium ${
                    lang === "id" ? "bg-[#1e3a8a] text-white" : "bg-white text-[#475569]"
                  }`}
                >
                  ID
                </button>
                <button
                  type="button"
                  onClick={() => setLang("zh")}
                  aria-pressed={lang === "zh"}
                  className={`px-2 py-1 font-medium ${
                    lang === "zh" ? "bg-[#1e3a8a] text-white" : "bg-white text-[#475569]"
                  }`}
                >
                  中文
                </button>
              </div>
            </div>

            <h1 id="login-heading" className="text-base font-semibold text-[#0f172a]">
              {t.login.title}
            </h1>
            <p className="text-xs text-[#475569] mt-1 mb-4">{appSub}</p>

            {sessionExpired && !errorMsg && (
              <AlertBanner tone="warning" className="mb-4">
                {t.ux.sessionExpired}
              </AlertBanner>
            )}

            {errorMsg && (
              <div id="login-error" className="mb-4">
                <AlertBanner tone="error">{errorMsg}</AlertBanner>
              </div>
            )}

            <form method="post" aria-labelledby="login-heading" onSubmit={handleSubmit} className="space-y-4">
              <div>
                <label htmlFor="identifier" className="block text-xs font-medium text-[#334155] mb-1">
                  {t.login.emailLabel}
                </label>
                <input
                  id="identifier"
                  name="username"
                  type="text"
                  autoComplete="username"
                  spellCheck={false}
                  autoCorrect="off"
                  autoCapitalize="none"
                  enterKeyHint="next"
                  required
                  placeholder={t.picker.loginPlaceholder}
                  aria-invalid={errorMsg ? "true" : undefined}
                  aria-describedby={errorMsg ? "login-error" : undefined}
                  value={identifier}
                  onChange={(e) => {
                    setIdentifier(e.target.value);
                    if (errorMsg) setErrorMsg("");
                  }}
                  className="w-full h-10 px-3 text-sm bg-white border border-[#cbd5e1] rounded-md text-[#0f172a]"
                />
              </div>

              <div>
                <label htmlFor="password" className="block text-xs font-medium text-[#334155] mb-1">
                  {t.login.passwordLabel}
                </label>
                <div className="relative flex items-center">
                  <input
                    id="password"
                    name="password"
                    type={showPassword ? "text" : "password"}
                    autoComplete="current-password"
                    enterKeyHint="done"
                    required
                    aria-invalid={errorMsg ? "true" : undefined}
                    value={password}
                    onChange={(e) => {
                      setPassword(e.target.value);
                      if (errorMsg) setErrorMsg("");
                    }}
                    className="w-full h-10 pl-3 pr-10 text-sm bg-white border border-[#cbd5e1] rounded-md text-[#0f172a]"
                  />
                  <button
                    type="button"
                    aria-pressed={showPassword}
                    aria-label={showPassword ? t.login.hidePassword : t.login.showPassword}
                    onClick={() => setShowPassword((v) => !v)}
                    className="absolute right-2 p-1.5 text-[#475569] hover:text-[#0f172a] rounded-md"
                  >
                    {showPassword ? (
                      <EyeOff className="w-4 h-4" aria-hidden="true" />
                    ) : (
                      <Eye className="w-4 h-4" aria-hidden="true" />
                    )}
                  </button>
                </div>
              </div>

              <button
                type="submit"
                disabled={submitting}
                className="w-full h-10 inline-flex items-center justify-center gap-2 rounded-md bg-[#1e3a8a] hover:bg-[#172554] text-white text-sm font-semibold disabled:opacity-60"
              >
                <LockKeyhole className="w-4 h-4" aria-hidden="true" />
                <span>{submitting ? t.login.submitting : t.login.submit}</span>
              </button>
            </form>
          </div>

          {systemSettings.showLoginDemoPanel && systemSettings.demoAccounts.length > 0 && (
            <section className="bg-white border border-[#e2e8f0] rounded-md p-4">
              <h2 className="text-xs font-semibold text-[#0f172a]">{t.login.devQuickTitle}</h2>
              <p className="text-[11px] text-[#475569] mt-0.5 mb-2.5">{t.login.devQuickNote}</p>
              <div className="grid grid-cols-1 gap-1.5">
                {systemSettings.demoAccounts.map((acc) => (
                  <button
                    key={acc.email}
                    type="button"
                    onClick={() => {
                      setIdentifier(acc.username || acc.email);
                      if (acc.defaultHintPassword) setPassword(acc.defaultHintPassword);
                      setErrorMsg("");
                    }}
                    className="text-left px-2.5 py-2 rounded-md border border-[#e2e8f0] hover:border-[#1e3a8a] hover:bg-[#f8fafc] text-xs transition-colors"
                  >
                    <div className="font-medium text-[#0f172a]">
                      {lang === "zh" ? acc.roleLabelZh : acc.roleLabelId}
                    </div>
                    <div className="flex items-center justify-between gap-2 mt-0.5 font-mono-num text-[11px] text-[#475569]">
                      <span className="truncate">
                        {acc.username ? `@${acc.username} · ${acc.email}` : acc.email}
                      </span>
                      {acc.defaultHintPassword && (
                        <span className="px-1.5 py-0.5 rounded bg-[#f1f5f9] border border-[#e2e8f0] text-[#1e3a8a] shrink-0">
                          {acc.defaultHintPassword}
                        </span>
                      )}
                    </div>
                  </button>
                ))}
              </div>
            </section>
          )}
        </div>
      </main>

      <AppFooter settings={systemSettings} language={lang} />
    </div>
  );
}
