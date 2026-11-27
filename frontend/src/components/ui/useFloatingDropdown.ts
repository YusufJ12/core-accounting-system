"use client";

import { useLayoutEffect, useState } from "react";
import type React from "react";

const INITIAL_STYLE: React.CSSProperties = {
  position: "fixed",
  left: -9999,
  top: -9999,
  zIndex: 60,
};

/** Computes viewport-clamped fixed coordinates (flipping upward near bottom edge) for combobox menus. */
export function useFloatingDropdown(
  open: boolean,
  anchorRef: React.RefObject<HTMLElement | null>,
  minWidthPx = 220
): React.CSSProperties {
  const [style, setStyle] = useState<React.CSSProperties>(INITIAL_STYLE);

  useLayoutEffect(() => {
    if (!open) return;

    const update = () => {
      const el = anchorRef.current;
      if (!el) return;
      const rect = el.getBoundingClientRect();
      const width = Math.max(rect.width, minWidthPx);
      const left = Math.max(8, Math.min(rect.left, window.innerWidth - width - 8));
      const spaceBelow = window.innerHeight - rect.bottom;
      const flipUp = spaceBelow < 220 && rect.top > spaceBelow;

      setStyle({
        position: "fixed",
        left,
        width,
        zIndex: 60,
        ...(flipUp
          ? { bottom: window.innerHeight - rect.top + 4 }
          : { top: rect.bottom + 4 }),
      });
    };

    const raf = requestAnimationFrame(update);
    window.addEventListener("resize", update);
    window.addEventListener("scroll", update, true);
    return () => {
      cancelAnimationFrame(raf);
      window.removeEventListener("resize", update);
      window.removeEventListener("scroll", update, true);
    };
  }, [open, anchorRef, minWidthPx]);

  return open ? style : INITIAL_STYLE;
}
