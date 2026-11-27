---
name: id-tax-accounting
description: >-
  Use when implementing accounting logic, Chart of Accounts, 10-column worksheet,
  manufacturing COGM/COGS, fixed asset depreciation, or Indonesian corporate tax calculations.
---

# Indonesian Accounting & Tax Calculation Rules

## 1. Double-Entry & Account Normal Balance
- Assets, HPP/COGS, Purchases, Expenses -> Normal Balance: `Debit`.
- Contra-Assets (Accumulated Depreciation), Liabilities, Equity, Revenue -> Normal Balance: `Kredit`.
- Contra-Equity (`Prive`) -> Normal Balance: `Debit`.
- Every posted journal MUST satisfy `SUM(debit) == SUM(credit)` with `SUM(debit) > 0`.

## 2. 10-Column Worksheet (Neraca Lajur) & Auto-Rollover
- Columns: `Opening Balance (D/K)`, `Period Mutation (D/K)`, `Ending Balance (D/K)`, `Income Statement (D/K)`, `Balance Sheet (D/K)`.
- Ending Balance of Balance Sheet accounts at `Dec 31` becomes Opening Balance on `Jan 1` of the next year.
- Prior years' net profit/loss automatically rolls into Retained Earnings (`312 Laba Ditahan`), while current period net profit/loss feeds `313 Laba Periode Berjalan` dynamically so Assets = Liabilities + Equity always balances.

## 3. Multi-Industry Income Statement Sections
1. `OPERATING_REVENUE` (`营业收入`)
2. `COGS` (`营业成本`) — supports Manufacturing COGM (`Raw Materials + Direct Labor + Factory Overhead + WIP adjustment + Finished Goods adjustment`) and Trading (`Beginning Inv + Net Purchases - Ending Inv`) -> **Gross Profit** (`毛利润`)
3. `OPERATING_EXPENSE` (`营业费用`) — Selling + General & Admin -> **Operating Profit** (`营业利润`)
4. `OTHER_INCOME_EXPENSE` (`营业外收支`) — Bank interest, bank admin, tax on bank interest, gain/loss on asset disposal -> **Profit Before Tax** (`税前利润`)
5. `INCOME_TAX_EXPENSE` (`所得税费用`) -> **Net Profit** (`净利润`)

## 4. Indonesian Tax Regimes & Effective-Dated Master Rules
Always resolve tax rules by `tax_year` / `effective_from`..`effective_to` from `tax_regulations` & `tax_rate_brackets`:
- **General Art. 17 / Art. 31E:** Round Taxable Income (`PKP`) down to nearest `Rp 1.000`. If gross turnover <= `4.8B`, 50% discount applies (effective `11%`). If `4.8B < turnover <= 50B`, proportional Art. 31E split (`11%` on `(4.8B / turnover) * PKP`, `22%` on remainder). Over `50B`: flat `22%`.
- **UMKM PP 55/2022:** `0.5% * monthly gross turnover` (max `4.8B/yr`, time-limited PT 3 yrs / CV 4 yrs).
- **Final Art. 4(2) (Property/Construction):** Final revenue & related expenses excluded via fiscal reconciliation.
- **Fiscal Depreciation (Art. 11/11A):** Group 1 (4y), Group 2 (8y), Group 3 (16y), Group 4 (20y), Permanent Building (20y SL), Non-Permanent Building (10y SL).
