"use client";

import React, { useEffect, useId, useRef, useState } from "react";
import { useRouter } from "next/navigation";
import { Building2, ChevronDown, LogOut, SlidersHorizontal, UserCog, Users } from "lucide-react";
import { UserAvatar } from "@/components/ui/UserAvatar";
import { getDictionary } from "@/i18n";
import type { Language, UserProfileDto } from "@/types/accounting";

interface Props {
  user: UserProfileDto;
  language: Language;
  isSupervisor: boolean;
  isExternalClient: boolean;
  onLogout: () => void;
}

export function UserProfileMenu({ user, language, isSupervisor, isExternalClient, onLogout }: Props) {
  const router = useRouter();
  const t = getDictionary(language);
  const triggerId = useId();
  const menuId = useId();
  const wrapRef = useRef<HTMLDivElement>(null);
  const triggerRef = useRef<HTMLButtonElement>(null);
  const menuListRef = useRef<HTMLDivElement>(null);
  const [open, setOpen] = useState(false);

  useEffect(() => {
    if (!open) return;
    if (typeof HTMLElement !== "undefined" && !("focusGroup" in HTMLElement.prototype)) {
      const list = menuListRef.current;
      if (list) {
        list.setAttribute("role", "menu");
        list.querySelectorAll<HTMLButtonElement>("button").forEach((btn) => btn.setAttribute("role", "menuitem"));
      }
    }
    const onDocMouseDown = (e: MouseEvent) => {
      if (wrapRef.current && !wrapRef.current.contains(e.target as Node)) {
        setOpen(false);
      }
    };
    const onFocusIn = (e: FocusEvent) => {
      if (wrapRef.current && !wrapRef.current.contains(e.target as Node)) {
        setOpen(false);
      }
    };
    document.addEventListener("mousedown", onDocMouseDown);
    document.addEventListener("focusin", onFocusIn);
    return () => {
      document.removeEventListener("mousedown", onDocMouseDown);
      document.removeEventListener("focusin", onFocusIn);
    };
  }, [open]);

  const closeMenu = (restoreFocus = false) => {
    setOpen(false);
    if (restoreFocus) triggerRef.current?.focus();
  };

  const navigateSettingsTab = (tab: "profile" | "branding" | "firmFooter") => {
    closeMenu(false);
    const url = tab === "profile" ? "/settings" : `/settings?tab=${tab}`;
    if (typeof window !== "undefined" && window.location.pathname.replace(/\/$/, "") === "/settings") {
      window.history.replaceState(null, "", url);
      window.dispatchEvent(new Event("coreacc:settings-tab"));
      return;
    }
    router.push(url);
  };

  const navigateUsers = () => {
    closeMenu(false);
    router.push("/users");
  };

  const handleMenuKeyDown = (e: React.KeyboardEvent<HTMLDivElement>) => {
    if (e.key === "Escape") {
      e.preventDefault();
      e.stopPropagation();
      closeMenu(true);
      return;
    }
    if (e.key === "Tab") {
      closeMenu(false);
      return;
    }
    if (!["ArrowDown", "ArrowUp", "Home", "End"].includes(e.key)) return;
    if (typeof HTMLElement !== "undefined" && "focusGroup" in HTMLElement.prototype) return;

    const items = Array.from(menuListRef.current?.querySelectorAll<HTMLButtonElement>("button:not(:disabled)") ?? []);
    if (items.length === 0) return;
    e.preventDefault();
    const cur = items.indexOf(document.activeElement as HTMLButtonElement);
    const nextIdx =
      e.key === "Home"
        ? 0
        : e.key === "End"
        ? items.length - 1
        : (Math.max(0, cur) + (e.key === "ArrowUp" ? -1 : 1) + items.length) % items.length;
    items[nextIdx]?.focus({ preventScroll: true });
  };

  const handleTriggerKeyDown = (e: React.KeyboardEvent<HTMLButtonElement>) => {
    if (e.key !== "ArrowDown") return;
    e.preventDefault();
    if (!open) setOpen(true);
    window.setTimeout(() => {
      const first = menuListRef.current?.querySelector<HTMLButtonElement>("button:not(:disabled)");
      first?.focus({ preventScroll: true });
    }, 0);
  };

  return (
    <div ref={wrapRef} className="relative">
      <button
        ref={triggerRef}
        id={triggerId}
        type="button"
        aria-haspopup="menu"
        aria-expanded={open}
        aria-controls={menuId}
        aria-label={t.shell.profileMenuLabel}
        onClick={() => setOpen((v) => !v)}
        onKeyDown={handleTriggerKeyDown}
        className={`h-8 inline-flex items-center gap-2 pl-1 pr-2 rounded-md border text-xs transition-colors ${
          open
            ? "border-[#1e3a8a] bg-[#eff6ff] text-[#0f172a]"
            : "border-[#cbd5e1] bg-white text-[#0f172a] hover:bg-[#f8fafc]"
        }`}
      >
        <UserAvatar fullName={user.fullName} avatarDataUrl={user.avatarDataUrl} size="sm" />
        <span className="hidden lg:flex flex-col items-start leading-tight max-w-[140px]">
          <span className="font-medium text-[#0f172a] truncate w-full text-left">{user.fullName}</span>
          <span className="text-[10px] text-[#475569] font-mono-num truncate w-full text-left">
            {user.username ? `@${user.username}` : t.roles[user.originType]}
          </span>
        </span>
        <ChevronDown className="w-3.5 h-3.5 text-[#64748b] shrink-0" aria-hidden="true" />
      </button>

      {open && (
        <div
          id={menuId}
          className="absolute right-0 top-full mt-1.5 w-64 rounded-md border border-[#cbd5e1] bg-white shadow-lg z-50 p-1.5 text-xs"
        >
          <div className="flex items-center gap-2.5 px-2.5 py-2">
            <UserAvatar fullName={user.fullName} avatarDataUrl={user.avatarDataUrl} size="md" />
            <div className="min-w-0 flex-1">
              <div className="font-semibold text-[#0f172a] truncate">{user.fullName}</div>
              {user.username && <div className="text-[11px] font-mono-num font-medium text-[#1e3a8a] truncate">@{user.username}</div>}
              <div className="text-[11px] text-[#475569] font-mono-num truncate">{user.email}</div>
              <span className="inline-block mt-1 px-1.5 py-0.5 rounded bg-[#f8fafc] border border-[#e2e8f0] text-[10px] font-medium text-[#334155]">
                {t.roles[user.originType]}
              </span>
            </div>
          </div>

          <hr className="my-1 border-[#e2e8f0]" />

          <div
            ref={menuListRef}
            aria-labelledby={triggerId}
            onKeyDown={handleMenuKeyDown}
            {...({ focusgroup: "menu nomemory" } as React.HTMLAttributes<HTMLDivElement>)}
            className="space-y-0.5"
          >
            <button
              type="button"
              onClick={() => navigateSettingsTab("profile")}
              className="w-full flex items-center gap-2.5 px-2.5 py-1.5 rounded-md text-left text-[#0f172a] hover:bg-[#f8fafc]"
            >
              <UserCog className="w-4 h-4 text-[#475569] shrink-0" aria-hidden="true" />
              <span>{t.shell.editProfileMenu}</span>
            </button>

            {!isExternalClient && (
              <>
                <button
                  type="button"
                  onClick={() => navigateSettingsTab("branding")}
                  className="w-full flex items-center gap-2.5 px-2.5 py-1.5 rounded-md text-left text-[#0f172a] hover:bg-[#f8fafc]"
                >
                  <SlidersHorizontal className="w-4 h-4 text-[#475569] shrink-0" aria-hidden="true" />
                  <span>{t.shell.appSettingsMenu}</span>
                </button>
                <button
                  type="button"
                  onClick={() => navigateSettingsTab("firmFooter")}
                  className="w-full flex items-center gap-2.5 px-2.5 py-1.5 rounded-md text-left text-[#0f172a] hover:bg-[#f8fafc]"
                >
                  <Building2 className="w-4 h-4 text-[#475569] shrink-0" aria-hidden="true" />
                  <span>{t.picker.firmSettingsMenu}</span>
                </button>
              </>
            )}

            {isSupervisor && (
              <button
                type="button"
                onClick={navigateUsers}
                className="w-full flex items-center gap-2.5 px-2.5 py-1.5 rounded-md text-left text-[#0f172a] hover:bg-[#f8fafc]"
              >
                <Users className="w-4 h-4 text-[#475569] shrink-0" aria-hidden="true" />
                <span>{t.shell.manageUsersMenu}</span>
              </button>
            )}

            <hr className="my-1 border-[#e2e8f0]" />

            <button
              type="button"
              onClick={() => {
                closeMenu(false);
                onLogout();
              }}
              className="w-full flex items-center gap-2.5 px-2.5 py-1.5 rounded-md text-left text-[#b91c1c] font-medium hover:bg-red-50"
            >
              <LogOut className="w-4 h-4 shrink-0" aria-hidden="true" />
              <span>{t.nav.logout}</span>
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
