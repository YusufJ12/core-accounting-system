# CoreAccountingSystem - AI Agent Rules

Read `docs/STATE.md` and `docs/PLAN.md` first at the start of every session. Update both after completing any task or phase.

## Stack & Local Ports (Strict - Avoid Conflicts)
- **Backend:** ASP.NET Core 10 LTS (`net10.0`, C# 14), Modular Monolith Vertical Slices, EF Core 10 + Dapper/SQL CTE, QuestPDF (`Noto Sans SC`), ClosedXML.
- **Database:** PostgreSQL 18 (`postgres:18-alpine`) in Docker on `127.0.0.1:5438:5432` (DB: `core_accounting`, User: `coreacc`).
- **Frontend:** Next.js Static SPA (`output: 'export'`, Node 24 LTS, React 19, TypeScript 5, Tailwind CSS v4, TanStack Table v8) on `http://localhost:3180`.
- **API URL:** `http://localhost:5180` (do NOT use ports 3000, 3001, 5000, 5433, 80, 443 locally).

## Mandatory Engineering Rules
1. **Zero Mock Data:** Never hardcode mock arrays, fake timers, or stub API responses in UI or backend. Every screen must query live PostgreSQL 18 data.
2. **Financial Precision:** Use `decimal` in C# and `NUMERIC(19,4)` in PostgreSQL. Never use `float` or `double` for money or quantities. Currency is IDR.
3. **Strict Multi-Tenant Isolation:** Every company-scoped table must have `company_id`, composite index `(company_id, ...)`, and PostgreSQL Row-Level Security (`app_can_access_company(company_id)`). Never leak other clients to `EXTERNAL_CLIENT` users.
4. **File Modularity (Token Efficiency):** Keep every `.cs`, `.ts`, and `.tsx` file under ~280 lines. Split by vertical feature slice.
5. **Next.js Static Export Constraint:** Never create `[id]` dynamic route folders; use query params (`?id=...`) or static routes so `npm run build` (`output: 'export'`) always succeeds.
6. **Type Safety:** No `any` in TypeScript, no empty `catch {}` blocks. Keep backend DTOs and frontend TypeScript types synchronized.
7. **Official Document Print, Export & Import Rules:** "View Print" must preview the official server-rendered PDF document (never raw `window.print()` web layout); export/template language must auto-sync with active `id`/`zh` header language with zero hardcoded single-language headers; exports must match active screen filters; and Excel import templates must dynamically use the active company's real account codes.
8. **Standardized Alerts & Notifications:** Never use `window.alert()` or ad-hoc `<div role="alert">` color blocks. Use the shared `<AlertBanner tone="error|warning|success|info">` component for all inline page/modal messages (`role="alert"` for `error`, `role="status"` for `warning|success|info`) and `useToast()` (`showToast(message, tone)`) positioned above the sticky footer (`bottom-12 right-4`) for transient feedback.
9. **Living Contextual Help (`?`) & Interactive Tour Sync (Mandatory):** Every workspace page route (`frontend/src/app/*/page.tsx`, excluding `/login`) MUST have an up-to-date bilingual (`id` & `zh`) contextual guide and interactive spotlight tour steps registered in `frontend/src/guides/registry.ts` with matching `data-tour="..."` anchors in JSX. Whenever ANY page, tab, button, workflow, keyboard shortcut, or business rule is added, renamed, or changed, you MUST update the corresponding guide and tour steps (`id` and `zh`) and pass `npm run check:guides` before completing the task.

## Anti-AI-Slop UI & Language Rules
- **Forbidden:** Sparkle/star/magic/robot emojis or icons (`✨`, `🚀`, `📊`), purple/pink/indigo gradients, neon glows, `rounded-3xl` cards, marketing fluff copy, and em-dash (`—`) in UI text.
- **Required Aesthetic:** Precision Financial Workspace (`#FFFFFF` / `#F8FAFC` surfaces, `1px solid #E2E8F0` borders, `#0F172A` text, `#1E3A8A` Deep Navy accent, max `rounded-md`, compact `32px-36px` table rows, `tabular-nums` right-aligned numbers, red parentheses `(1.000,00)` for negatives).
- **Bilingual (`id` / `zh`):** Use crisp Indonesian accounting terms and official Chinese GAAP (`企业会计准则`) Simplified Chinese (`简体中文`), never literal machine translation.

## Workspace Skills (Load On-Demand)
- `.agents/skills/db-tenant-rls/SKILL.md` — DB tables, indexes, `NUMERIC(19,4)`, and RLS policies.
- `.agents/skills/id-tax-accounting/SKILL.md` — Double-entry, 10-column worksheet, COGM/COGS, depreciation, fiscal reconciliation.
- `.agents/skills/financial-grid-ui/SKILL.md` — Compact tables, keyboard navigation, Anti-Slop styling, bilingual terms.
- `.agents/skills/cjk-pdf-excel/SKILL.md` — QuestPDF (`Noto Sans SC`) and ClosedXML bilingual export.
