---
name: db-tenant-rls
description: >-
  Use when designing or modifying PostgreSQL 18 tables, EF Core entities,
  migrations, indexes, or Row-Level Security (RLS) policies in CoreAccountingSystem.
---

# PostgreSQL 18 Multi-Tenant & RLS Standards

## Mandatory Column & Precision Rules
1. All primary keys: `uuid` (`Guid` in C#).
2. All monetary amounts and rates: `NUMERIC(19,4)` in PostgreSQL (`decimal` in C#). Never `double`/`float`.
3. Timestamps: `timestamptz` (`DateTimeOffset` in C# UTC). Accounting dates: `date` (`DateOnly` in C#).
4. Snake_case naming for all PostgreSQL tables and columns.

## Row-Level Security (RLS) Pattern
Every company-scoped table MUST have `company_id uuid NOT NULL REFERENCES companies(id)` and enable RLS:

```sql
ALTER TABLE <table_name> ENABLE ROW LEVEL SECURITY;
ALTER TABLE <table_name> FORCE ROW LEVEL SECURITY;

CREATE POLICY <table_name>_tenant_isolation ON <table_name>
  USING (app_can_access_company(company_id))
  WITH CHECK (app_can_access_company(company_id));
```

## Connection Pool Safety (`TenantRlsConnectionInterceptor`)
Because Npgsql pools physical connections, `ConnectionOpenedAsync` MUST ALWAYS execute:
```sql
SELECT set_config('app.current_company_id', @p0, false),
       set_config('app.bypass_rls', @p1, false);
```
- When `ITenantContext.BypassRls` is `true` (Seeder / Login / Company list filtering): `@p0 = ''`, `@p1 = 'true'`.
- When inside a company-scoped request: `@p0 = companyId.ToString()`, `@p1 = 'false'`.
- When neither is set: `@p0 = ''`, `@p1 = 'false'` (fail-closed!).

## Indexing Rules
- Transactional tables: composite index `(company_id, entry_date, account_id)` or `(company_id, year, month)`.
- Always index foreign keys used in joins.
