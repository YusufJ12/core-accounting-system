---
name: cjk-pdf-excel
description: >-
  Use when implementing Print Preview (View Print), PDF (QuestPDF), Excel (ClosedXML)
  exports, or Excel/CSV imports so Simplified Chinese (简体中文) and Indonesian accounting
  documents follow strict KKP commercial standards.
---

# Official Document, Print Preview, Export & Import Standards

## 1. View Print = Official Document Preview (Never Raw Web Page Print)
1. Never bind "Print / View Print" buttons directly to `window.print()` on the raw HTML screen.
2. Every "View Print / Lihat & Cetak" action must render the official server-generated PDF document inside `DocumentPreviewModal` (complete with Client Company Header, NPWP, Tax Firm License Header, Page `1/N`, and Default Signatory block), offering in-modal Print and PDF Download actions.

## 2. Automatic Language Synchronization (`ID` / `ZH` / `Bilingual`)
1. Toolbar export/print language and downloadable import templates MUST automatically track the active workspace header language (`id` or `zh`) whenever the user switches languages, while allowing manual override to `bilingual` (`ID + 中文`).
2. Never leave any PDF table header, Excel column header, or Excel worksheet tab name hardcoded in a single language; always resolve through `Label(id, zh, lang)`.

## 3. Filter & Tab Parity
1. Exported and printed documents must strictly honor active screen filters (`year`, `fromMonth`, `toMonth`, `asOfMonth`, `month`, `accountId`, `projectId`, `status`, `search`, and active report sub-tab such as Standard P&L vs 12-Month Matrix).

## 4. PDF & Excel Technical Formatting
1. Register `Noto Sans SC` / CJK fallback fonts in QuestPDF so Hanzi (`简体中文`) never renders as `□□□`.
2. Format negative numbers as `(1.000,00)` in `#B91C1C` and right-align all numeric columns.
3. In ClosedXML, store raw `decimal` values with number format `#,##0.00;[Red](#,##0.00);"-"` and live `SUM(...)` formulas, freezing header rows.

## 5. Contextual Company-Aware Import Templates
1. Excel/CSV import templates must dynamically use valid account/project codes from the active company (`X-Company-Id`), include a reference sheet of the company's valid accounts/types, and localize headers to the active language (`id` / `zh`).
