import type { FiscalCategory, IndustryType, NormalBalance, ReportPosition, TaxRegime } from "./accounting";
import type { JournalSourceType } from "./journals";

export interface GeneralLedgerMutationDto {
  journalEntryId: string;
  journalNumber: string;
  entryDate: string;
  referenceNo: string;
  sourceType: JournalSourceType;
  projectCode: string | null;
  description: string;
  debit: number;
  credit: number;
  runningBalance: number;
}

export interface GeneralLedgerAccountDto {
  accountId: string;
  accountCode: string;
  nameId: string;
  nameZh: string;
  normalBalance: NormalBalance;
  openingBalance: number;
  totalDebit: number;
  totalCredit: number;
  endingBalance: number;
  mutations: GeneralLedgerMutationDto[];
}

export interface GeneralLedgerReportDto {
  year: number;
  fromMonth: number;
  toMonth: number;
  accounts: GeneralLedgerAccountDto[];
}

export interface Worksheet10RowDto {
  accountId: string;
  accountCode: string;
  nameId: string;
  nameZh: string;
  reportPosition: ReportPosition;
  normalBalance: NormalBalance;
  openingDebit: number;
  openingCredit: number;
  mutationDebit: number;
  mutationCredit: number;
  endingDebit: number;
  endingCredit: number;
  incomeDebit: number;
  incomeCredit: number;
  balanceDebit: number;
  balanceCredit: number;
}

export interface Worksheet10ReportDto {
  year: number;
  fromMonth: number;
  toMonth: number;
  rows: Worksheet10RowDto[];
  totalOpeningDebit: number;
  totalOpeningCredit: number;
  totalMutationDebit: number;
  totalMutationCredit: number;
  totalEndingDebit: number;
  totalEndingCredit: number;
  subtotalIncomeDebit: number;
  subtotalIncomeCredit: number;
  subtotalBalanceDebit: number;
  subtotalBalanceCredit: number;
  netProfitOrLoss: number;
  finalIncomeDebit: number;
  finalIncomeCredit: number;
  finalBalanceDebit: number;
  finalBalanceCredit: number;
  isFrozenSnapshot?: boolean;
}

export interface ReportAccountLineDto {
  accountId: string;
  accountCode: string;
  nameId: string;
  nameZh: string;
  section: string;
  fiscalCategory: FiscalCategory;
  amount: number;
}

export interface ManufacturingCogsBreakdownDto {
  rawMaterialUsed: number;
  directLabor: number;
  factoryOverhead: number;
  directAndPurchaseCogs: number;
  totalCogs: number;
}

export interface IncomeStatementReportDto {
  year: number;
  fromMonth: number;
  toMonth: number;
  revenueLines: ReportAccountLineDto[];
  totalOperatingRevenue: number;
  cogsLines: ReportAccountLineDto[];
  cogsBreakdown: ManufacturingCogsBreakdownDto;
  grossProfit: number;
  operatingExpenseLines: ReportAccountLineDto[];
  totalOperatingExpense: number;
  operatingProfit: number;
  otherIncomeExpenseLines: ReportAccountLineDto[];
  netOtherIncomeExpense: number;
  profitBeforeTax: number;
  taxExpenseLines: ReportAccountLineDto[];
  totalTaxExpense: number;
  netProfit: number;
  isFrozenSnapshot?: boolean;
}

export interface MonthlyMatrixRowDto {
  accountId: string;
  accountCode: string;
  nameId: string;
  nameZh: string;
  section: string;
  months: number[];
  annualTotal: number;
}

export interface IncomeStatement12MonthDto {
  year: number;
  rows: MonthlyMatrixRowDto[];
  monthlyRevenueTotals: number[];
  monthlyCogsTotals: number[];
  monthlyExpenseTotals: number[];
  monthlyNetProfitTotals: number[];
  annualRevenue: number;
  annualCogs: number;
  annualExpense: number;
  annualNetProfit: number;
  monthlyOtherNetTotals?: number[];
  annualOtherNet?: number;
}

export interface BalanceSheetReportDto {
  year: number;
  asOfMonth: number;
  asOfDate: string;
  currentAssets: ReportAccountLineDto[];
  totalCurrentAssets: number;
  fixedAndContraAssets: ReportAccountLineDto[];
  totalNetFixedAssets: number;
  totalAssets: number;
  currentLiabilities: ReportAccountLineDto[];
  totalCurrentLiabilities: number;
  longTermLiabilities: ReportAccountLineDto[];
  totalLongTermLiabilities: number;
  totalLiabilities: number;
  equityLines: ReportAccountLineDto[];
  priorYearsRetainedProfit: number;
  currentPeriodNetProfit: number;
  totalEquity: number;
  totalLiabilitiesAndEquity: number;
  difference: number;
  isBalanced: boolean;
  isFrozenSnapshot?: boolean;
}

export interface InventoryAccountBalanceDto {
  accountId: string;
  accountCode: string;
  nameId: string;
  nameZh: string;
  accountTypeCode: string;
  currentBookBalance: number;
}

export interface InventoryClosingDto {
  id: string;
  year: number;
  month: number;
  closingDate: string;
  inventoryAccountId: string;
  inventoryAccountCode: string;
  inventoryAccountNameId: string;
  inventoryAccountNameZh: string;
  cogsAccountId: string;
  cogsAccountCode: string;
  cogsAccountNameId: string;
  cogsAccountNameZh?: string;
  openingBookValue: number;
  endingStockValue: number;
  adjustmentAmount: number;
  journalEntryId: string | null;
  journalNumber: string | null;
  notes: string | null;
  createdByName: string;
  createdAt: string;
}

export interface InventoryClosingOverviewDto {
  inventoryAccounts: InventoryAccountBalanceDto[];
  history: InventoryClosingDto[];
}

export interface FirmCompanyMonitorRowDto {
  companyId: string;
  code: string;
  name: string;
  nameZh: string | null;
  industryType: IndustryType;
  taxRegime: TaxRegime;
  isPkp: boolean;
  accountsCount: number;
  postedJournalsCount: number;
  pendingReviewCount: number;
  draftCount: number;
  openPeriodsCount: number;
  lockedPeriodsCount: number;
  lastEntryDate: string | null;
  ytdRevenue: number;
  ytdNetProfit: number;
  healthStatus: string;
}

export interface FirmDashboardDto {
  year: number;
  totalCompanies: number;
  totalPendingReviews: number;
  companiesReadyOrLocked: number;
  companiesMissingCoa: number;
  companies: FirmCompanyMonitorRowDto[];
}
