---
name: financial-grid-ui
description: >-
  Use when building frontend UI pages, tables, forms, spreadsheets, or bilingual
  i18n components in CoreAccountingSystem to enforce Anti-AI-Slop and Excel-like UX.
---

# Precision Financial Workspace UI Standards

## Anti-AI-Slop Checklist (Mandatory)
- **NO** emojis (`✨`, `🚀`, `📊`), sparkle icons, wand icons, purple/indigo/pink gradients, neon shadows, or `rounded-3xl` cards.
- **NO** marketing sentences or em-dashes (`—`) in UI labels/messages.
- **Palette:** `#FFFFFF` / `#F8FAFC` background, `1px solid #E2E8F0` borders, `#0F172A` primary text, `#475569` secondary text, `#1E3A8A` Deep Navy primary action, `#0F766E` status ok, `#B91C1C` negative/locked.
- **Radius:** Max `rounded-md` (`6px`). Tables use crisp `1px` grid lines.

## Data-Dense Financial Tables
- Row height: `34px` (`py-1.5 px-3`), compact headers with `<th scope="col">`.
- All numbers and account codes use `font-variant-numeric: tabular-nums` (`tabular-nums`), right-aligned (`text-right`).
- Format IDR: `1.698.339.877,14`. Negative numbers: red parentheses `(352.447.822,90)`.
- Keyboard navigation (`Tab`, `Enter`, `ArrowUp/Down`) and Excel clipboard block paste (`tsv`) for journal/worksheet grids.

## Official Bilingual Terminology (`id` / `zh`)
- Company / Ledger: `Perusahaan` / `账套企业`
- Chart of Accounts: `Daftar Akun (CoA)` / `会计科目表`
- Journal Entry: `Jurnal Umum` / `记账凭证`
- General Ledger: `Buku Besar` / `总分类账`
- 10-Col Worksheet: `Neraca Lajur` / `工作底稿`
- Income Statement: `Laporan Laba Rugi` / `利润表`
- Balance Sheet: `Neraca` / `资产负债表`
- Fiscal Reconciliation: `Rekonsiliasi Fiskal` / `纳税调整工作底稿`
- Debit / Credit / Balance: `Debit` / `Kredit` / `Saldo` <-> `借方` / `贷方` / `余额`
- Locked / Open: `Dikunci` / `Terbuka` <-> `已结账` / `未结账`

## Standardized Alerts & Toast Notifications
- **Inline Banners (`AlertBanner`):** Always use `<AlertBanner tone="error|warning|success|info">` with `border-l-[3px]`, `rounded-md`, and semantic Lucide icon (`aria-hidden="true"`). Reserve `role="alert"` strictly for `tone="error"`, and use `role="status"` for `warning`, `success`, and `info`.
- **Transient Toasts (`useToast()`):** Supports 4 tones (`success`, `error`, `warning`, `info`) inside a `<div role="region" aria-label="Notifications">` at `bottom-12 right-4` (above the `40px` sticky footer) with a persistent polite live-region announcer and auto-dismiss timer paused on pointer hover or keyboard focus.

## Living Contextual Help (`?`) & Interactive Spotlight Tour
- **Single Source of Truth:** All 19 workspace routes MUST be registered in `frontend/src/guides/registry.ts` (`Record<WorkspaceRoute, PageGuideDefinition>`) with full bilingual (`id` & `zh`) content split modularly under `frontend/src/guides/` (`<= 280` lines per file).
- **Stable Tour Anchors:** Target elements with explicit `data-tour="<kebab-id>"` attributes (never brittle CSS classes or text selectors). The tour engine (`SpotlightTourOverlay.tsx`) auto-skips steps whose target is hidden for the current RBAC role (`ClientInput`, `ClientViewer`, `FirmStaff`).
- **Sync Enforcement:** Any change to routes, tabs, buttons, shortcuts, or workflows MUST update `frontend/src/guides/` (`id` & `zh`) and pass `npm run check:guides` before completion.
