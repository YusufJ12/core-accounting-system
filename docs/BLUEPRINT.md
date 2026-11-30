# MASTER BLUEPRINT: CoreAccountingSystem (v2.0)

Multi-Client Core Accounting, General Ledger, & Indonesian Tax Working Paper System for Tax Consulting Firms.

## 1. Core Architecture & Technology Stack
- **Architecture:** Modular Monolith (Vertical Slice per Domain Feature).
- **Backend:** ASP.NET Core 10 LTS (`net10.0`, C# 14), EF Core 10, Dapper/SQL CTE for high-speed reporting, `.NET Channel<T> BackgroundService` for async bulk import, QuestPDF (`Noto Sans SC`), ClosedXML.
- **Database:** PostgreSQL 18 (`postgres:18-alpine`, local `127.0.0.1:5438:5432`) — Shared Schema with `company_id` + PostgreSQL Row-Level Security (`app_can_access_company(company_id)` across 15 tenant tables via `NOSUPERUSER NOBYPASSRLS` role `coreacc_app`) + composite indexes `(company_id, ...)`.
- **Financial Precision:** C# `decimal` (128-bit) mapped to PostgreSQL `NUMERIC(19,4)`. Currency: **IDR** (2-decimal display, zero floating-point drift).
- **Frontend:** Next.js 16 Static SPA (`output: 'export'`, local `http://localhost:3180`, API `http://localhost:5180`, Node 24 LTS, React 19, TypeScript 5, Tailwind CSS v4, TanStack Table v8, Google Fonts `Inter` + `Noto Sans SC` + `JetBrains Mono`).
- **Bilingual (`i18n`):** Instant UI, CoA, and report switching between Indonesian (`id`) and Simplified Chinese (`zh` / `简体中文`), plus localized PDF/Excel export (`ID`, `ZH`, `Bilingual`).
- **Deployment Target:** Non-root Docker Compose (`USER $APP_UID` & `nginxinc/nginx-unprivileged:alpine`) behind Nginx in aaPanel on Dedicated VPS (3 Core CPU, 4 GB RAM, 60 GB NVMe) with `127.0.0.1` port binding, `no-new-privileges`, and automated daily `pg_dump` backup.

## 2. Two-Dimensional RBAC (`INTERNAL_FIRM` vs `EXTERNAL_CLIENT`)
1. **`INTERNAL_FIRM` / `FIRM_OWNER` & `FIRM_SUPERVISOR`:** Full access across all client companies, cross-company monitoring dashboard, user/client-access management (with `FirmOwner`-exclusive protection), global master & effective-dated tax regulations, period lock/unlock, and white-label system settings.
2. **`INTERNAL_FIRM` / `FIRM_ACCOUNTANT` (`FirmStaff`):** Full operational access (CoA, journals, worksheets, assets, fiscal reconciliation) strictly on assigned companies.
3. **`EXTERNAL_CLIENT` / `CLIENT_INPUT` (Client Finance Admin, e.g. Admin PT A):** Locked exclusively to their assigned company (or own group). Can input Cash/Bank/Expense working sheets and view own entries (`PENDING_REVIEW` if `require_client_review = true`). Strictly blocked from seeing other firms' clients, copying CoA across clients, editing tax rules, fiscal reconciliation, or unlocking closed periods.
4. **`EXTERNAL_CLIENT` / `CLIENT_VIEWER` (Client Director / Foreign Investor):** Locked exclusively to their assigned company. Read-only access to reports and PDF/Excel exports (`ID` / `简体中文`).

## 3. "Everything by Master" & "Regulation-Proof" Data Model (22 Core Tables)
### Group A: Security, Multi-Tenant & Audit (Phase 1 & 22)
1. `users` (`username`, `origin_type`, `system_role`, `preferred_language`, `avatar_data_url`, `token_version`, `failed_login_count`, `lockout_until`)
2. `companies` (`industry_type`, `tax_regime`, `umkm_start_year`, `is_pkp`, `require_client_review`, `opening_balance_date`, `city`, `signatory_*`)
3. `user_company_access` (`company_role` per user-company)
4. `audit_logs` (immutable actor/origin/before-after `detail_json` log with paged tax-audit search & PDF/Excel export)

### Group B: Global Masters & Effective-Dated Tax Rules (Phase 2)
5. `account_types` (supports Service, Trading, Property, F&B, and Manufacturing COGM: Raw Material, WIP, Finished Goods, Direct Labor, Factory Overhead)
6. `coa_templates` & `coa_template_items` (preset bilingual CoA templates per industry)
7. `tax_regulations` & `tax_rate_brackets` (`effective_from` .. `effective_to`, multi-tier brackets, Art. 31E threshold, PP 55 UMKM rate, PPN DPP factor)
8. `fiscal_depreciation_groups` (UU HPP Art. 11/11A Groups 1-4, Permanent/Non-Permanent Buildings, Intangible Amortization)
9. `spt_account_mappings` (Coretax DJP / SPT Badan row classifications)

### Group C: Company-Specific Masters (Phase 1-3)
10. `accounts` (Dynamic "Open Akun" per PT supporting codes like `112-1.2`, parent hierarchy, bilingual labels, `fiscal_category`, `Copy CoA` across companies)
11. `company_projects` (optional unit/kavling/plant cost-center tags)
12. `worksheet_templates` & `worksheet_columns` (customizable Cash/Bank/Expense columns matching client Excel style)
13. `fiscal_periods` (monthly `OPEN` / `LOCKED` status per company)

### Group D: Transactions & Import (Phase 3)
14. `journal_entries` (`GENERAL`, `OPENING_BALANCE`, `WORKSHEET_MATRIX`, `DEPRECIATION`, `INVENTORY_CLOSING`, `IMPORT`; statuses `DRAFT`, `PENDING_REVIEW`, `POSTED`)
15. `journal_lines` (`account_id`, `project_id`, `debit`, `credit`, `fiscal_override`)
16. `import_jobs` (async background Excel/CSV import tracker)

### Group E: Fixed Assets, COGS & Annual Tax (Phase 4-5)
17. `fixed_assets` & `asset_depreciation_entries` (monthly/annual auto-depreciation, allocation to Office Expense or Factory Overhead, disposal gain/loss)
18. `inventory_closings` (stock-opname closing values for Manufacturing/Trading COGS)
19. `tax_loss_carryforwards` & `tax_loss_utilizations` (5-year fiscal loss tracking & annual FIFO utilization ledger with RLS)
20. `annual_tax_worksheets` (Fiscal Reconciliation, manual PMK adjustment rows, PKP rounding, Art. 17/31E/PP 55/Art. 4(2) tax calculation, PPh 22/23/24/25 tax credits, PPh 29/28A, and `snapshot_json` freeze on annual lock)

### Group F: White-Label System, Firm & Footer Master (Phase 7, 10, 16)
21. `system_settings` (singleton master for white-label app name/subtitle/badge, raster app logo & favicon, tax consulting firm identity/license/NPWP/contact, global UI footer, PDF/Excel report footer & default signatory, fiscal year selector bounds, idle timeout, workspace announcement, and commercial login demo panel toggle)
