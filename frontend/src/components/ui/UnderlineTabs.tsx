"use client";

import React, { useRef } from "react";

export interface UnderlineTabItem<T extends string> {
  key: T;
  label: string;
}

interface Props<T extends string> {
  items: UnderlineTabItem<T>[];
  activeKey: T;
  onChange: (key: T) => void;
  ariaLabel?: string;
}

/** Single-row accessible underline tablist with ArrowLeft/ArrowRight/Home/End keyboard navigation. */
export function UnderlineTabs<T extends string>({ items, activeKey, onChange, ariaLabel }: Props<T>) {
  const listRef = useRef<HTMLDivElement>(null);

  const selectAndFocus = (next: T) => {
    onChange(next);
    const btn = listRef.current?.querySelector<HTMLButtonElement>(`[data-tab-key="${next}"]`);
    if (btn) {
      btn.scrollIntoView({ block: "nearest", inline: "nearest" });
      btn.focus();
    }
  };

  const handleKeyDown = (e: React.KeyboardEvent<HTMLDivElement>) => {
    const idx = items.findIndex((x) => x.key === activeKey);
    if (idx === -1) return;
    if (e.key === "ArrowRight") {
      e.preventDefault();
      selectAndFocus(items[(idx + 1) % items.length].key);
    } else if (e.key === "ArrowLeft") {
      e.preventDefault();
      selectAndFocus(items[(idx - 1 + items.length) % items.length].key);
    } else if (e.key === "Home") {
      e.preventDefault();
      selectAndFocus(items[0].key);
    } else if (e.key === "End") {
      e.preventDefault();
      selectAndFocus(items[items.length - 1].key);
    }
  };

  return (
    <div ref={listRef} role="tablist" aria-label={ariaLabel} onKeyDown={handleKeyDown} className="settings-tablist">
      {items.map((item) => {
        const selected = item.key === activeKey;
        return (
          <button
            key={item.key}
            type="button"
            role="tab"
            data-tab-key={item.key}
            aria-selected={selected}
            tabIndex={selected ? 0 : -1}
            onClick={() => onChange(item.key)}
            className="settings-tab"
          >
            {item.label}
          </button>
        );
      })}
    </div>
  );
}
