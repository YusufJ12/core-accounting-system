"use client";

import { useEffect } from "react";
import { LAST_ACTIVITY_KEY, readLastActivity, writeLastActivity } from "@/lib/sessionDefaults";

export function useIdleSessionGuard(
  isAuthenticated: boolean,
  idleTimeoutMinutes: number,
  onExpire: () => void,
  onRemoteLogout: () => void
) {
  useEffect(() => {
    if (typeof window === "undefined" || !isAuthenticated || idleTimeoutMinutes <= 0) return;

    const idleLimitMs = idleTimeoutMinutes * 60 * 1000;
    let lastReset = Date.now();
    writeLastActivity(lastReset);

    const expireSession = () => {
      onExpire();
      window.location.replace("/login?expired=1");
    };

    const scheduleCheck = (): number =>
      window.setTimeout(() => {
        const persisted = readLastActivity();
        const elapsed = Date.now() - Math.max(lastReset, persisted);
        if (elapsed >= idleLimitMs) {
          expireSession();
        } else {
          timerId = window.setTimeout(expireSession, Math.max(1000, idleLimitMs - elapsed));
        }
      }, idleLimitMs);

    let timerId = scheduleCheck();

    const resetTimer = () => {
      const now = Date.now();
      if (now - lastReset < 5000) return;
      lastReset = now;
      writeLastActivity(now);
      window.clearTimeout(timerId);
      timerId = scheduleCheck();
    };

    const onStorage = (ev: StorageEvent) => {
      if (ev.key === "coreacc_token" && !ev.newValue) {
        onRemoteLogout();
      } else if (ev.key === LAST_ACTIVITY_KEY && ev.newValue) {
        const parsed = Number(ev.newValue);
        if (Number.isFinite(parsed) && parsed > lastReset) {
          lastReset = parsed;
        }
      }
    };

    const events: (keyof WindowEventMap)[] = ["mousedown", "keydown", "scroll", "touchstart"];
    events.forEach((ev) => window.addEventListener(ev, resetTimer, { passive: true }));
    window.addEventListener("storage", onStorage);
    return () => {
      window.clearTimeout(timerId);
      events.forEach((ev) => window.removeEventListener(ev, resetTimer));
      window.removeEventListener("storage", onStorage);
    };
  }, [isAuthenticated, idleTimeoutMinutes, onExpire, onRemoteLogout]);
}
