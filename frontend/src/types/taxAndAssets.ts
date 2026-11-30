import type { DepreciationAssetKind, FiscalCategory, TaxRegime } from "./accounting";

export type DepreciationMethod = "StraightLine" | "DecliningBalance";
export type AssetCostAllocation = "GeneralAdmin" | "FactoryOverhead";
export type FixedAssetStatus = "Active" | "Disposed";

export type ReportSectionCode =
  | "CurrentAsset"
  | "FixedAsset"
  | "ContraAsset"
  | "CurrentLiability"
  | "LongTermLiability"
  | "Equity"
  | "ContraEquity"
  | "OperatingRevenue"
  | "CogsPurchase"
  | "CogsDirect"
  | "CogsRawMaterial"
  | "CogsDirectLabor"
  | "CogsOverhead"
  | "SellingExpense"
  | "GeneralAdminExpense"
  | "OtherIncome"
  | "OtherExpense"
  | "IncomeTaxExpense";

export interface SaveTaxRegulationPayload {
  ruleCode: string;
  nameId: string;
  nameZh: string;
  regulationRef: string;
  effectiveFrom: string;
  effectiveTo: string | null;
  standardRatePercent: number;
  smallTurnoverLimit: number | null;
  facilityTurnoverCap: number | null;
  facilityDiscountPercent: number | null;
  dppFactorNumerator: number;
  dppFactorDenominator: number;
  pkpRoundingUnit: number;
  notes: string | null;
}

export interface SaveDepreciationGroupPayload {
  code: string;
  nameId: string;
  nameZh: string;
  assetKind: DepreciationAssetKind;
  usefulLifeYears: number;
  straightLineRatePercent: number | null;
  decliningBalanceRatePercent: number | null;
  effectiveFrom: string;
  effectiveTo: string | null;
  regulationRef: string;
}

export interface SaveAccountTypePayload {
  code: string;
  nameId: string;
  nameZh: string;
  normalBalance: "Debit" | "Credit";
  reportPosition: "BalanceSheet" | "IncomeStatement";
  reportSection: ReportSectionCode;
  defaultFiscalCategory: FiscalCategory;
  sortOrder: number;
  isActive: boolean;
}

export interface SaveSptMappingPayload {
  code: string;
  nameId: string;
  nameZh: string;
  reportPosition: "BalanceSheet" | "IncomeStatement";
  sortOrder: number;
}

export interface AssetDepreciationEntryDto {
  id: string;
  year: number;
  month: number;
  periodDate: string;
  depreciationAmount: number;
  accumulatedAfter: number;
  bookValueAfter: number;
  journalEntryId: string | null;
  journalNumber: string | null;
}

export interface FixedAssetDto {
  id: string;
  assetCode: string;
  nameId: string;
  nameZh: string;
  depreciationGroupId: string;
  depreciationGroupCode: string;
  depreciationGroupNameId: string;
  usefulLifeYears: number;
  assetKind: DepreciationAssetKind;
  depreciationMethod: DepreciationMethod;
  allocation: AssetCostAllocation;
  acquisitionDate: string;
  acquisitionCost: number;
  salvageValue: number;
  assetAccountId: string;
  assetAccountCode: string;
  accumDepAccountId: string;
  accumDepAccountCode: string;
  depExpenseAccountId: string;
  depExpenseAccountCode: string;
  projectId: string | null;
  projectCode: string | null;
  status: FixedAssetStatus;
  accumulatedDepreciation: number;
  currentBookValue: number;
  disposedDate: string | null;
  disposalProceeds: number | null;
  disposalGainLoss: number | null;
  entries: AssetDepreciationEntryDto[];
  initialAccumulatedDepreciation?: number;
  initialDepreciatedMonths?: number;
}

export interface RunDepreciationResultDto {
  processedAssetsCount: number;
  totalDepreciationAmount: number;
  journalEntryId: string | null;
  journalNumber: string | null;
}

export interface TaxLossCarryforwardDto {
  id: string;
  lossYear: number;
  expiresInYear: number;
  initialLossAmount: number;
  usedAmountPriorYears: number;
  remainingAvailable: number;
  notes: string | null;
}

export interface FiscalReconciliationAccountLineDto {
  accountId: string;
  accountCode: string;
  nameId: string;
  nameZh: string;
  section: string;
  fiscalCategory: FiscalCategory;
  commercialAmount: number;
  positiveCorrection: number;
  negativeCorrection: number;
  fiscalAmount: number;
  reasonCode: string;
  reasonZh?: string;
}

export interface ManualFiscalAdjustmentDto {
  id: string;
  description: string;
  regulationRef: string;
  positiveCorrection: number;
  negativeCorrection: number;
}

export interface LossCompensationUsageDto {
  lossYear: number;
  expiresInYear: number;
  availableAmount: number;
  usedThisYear: number;
  remainingAfter: number;
  taxLossCarryforwardId?: string;
}

export interface CorporateTaxComputationDto {
  taxYear: number;
  appliedRegime: TaxRegime;
  appliedRegulationRef: string;
  commercialTurnover: number;
  finalTaxedTurnover: number;
  nonFinalTurnover: number;
  commercialProfitBeforeTax: number;
  accountReconciliations: FiscalReconciliationAccountLineDto[];
  manualAdjustments: ManualFiscalAdjustmentDto[];
  totalPositiveCorrections: number;
  totalNegativeCorrections: number;
  fiscalNetIncome: number;
  lossUsages: LossCompensationUsageDto[];
  totalLossCompensated: number;
  taxableIncomePkpRounded: number;
  facility31EPkp: number;
  nonFacilityPkp: number;
  standardRatePercent: number;
  facilityRatePercent: number;
  corporateTaxPayable: number;
  umkmFinalTaxEstimate: number;
  ledgerPrepaidPph22: number;
  ledgerPrepaidPph23: number;
  ledgerPrepaidPph25: number;
  creditPph22: number;
  creditPph23: number;
  creditPph24: number;
  creditPph25: number;
  totalTaxCredits: number;
  underOrOverPaymentAmount: number;
  settlementStatus: string;
  estimatedNextYearMonthlyPph25: number;
  notes: string | null;
  pkpRoundingUnit?: number;
  smallTurnoverLimit?: number;
  facilityTurnoverCap?: number;
  umkmRatePercent?: number;
  art31EGrossTurnover?: number;
  umkmExpiredWarning?: string | null;
  regimeStatusNoteId?: string | null;
  regimeStatusNoteZh?: string | null;
}

export interface AnnualClosingStatusDto {
  taxYear: number;
  isLocked: boolean;
  lockedAt: string | null;
  lockedByName: string | null;
  frozenNetProfit: number | null;
  frozenCorporateTaxPayable: number | null;
  openPeriodsCount: number;
  lockedPeriodsCount: number;
  pendingReviewJournalsCount: number;
}
