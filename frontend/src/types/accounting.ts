import type { ReportSectionCode } from "./taxAndAssets";
export * from "./journals";
export * from "./reports";
export * from "./taxAndAssets";

export type UserOriginType = "InternalFirm" | "ExternalClient";
export type SystemRole = "FirmOwner" | "FirmSupervisor" | "FirmStaff" | "ClientUser";
export type CompanyRole = "FirmSupervisor" | "FirmAccountant" | "ClientInput" | "ClientViewer";
export type IndustryType =
  | "Service"
  | "Trading"
  | "Manufacturing"
  | "PropertyConstruction"
  | "FoodAndBeverage"
  | "Other";
export type TaxRegime = "GeneralArt17" | "UmkmFinalPp55" | "DominantFinalArt4_2";
export type FiscalPeriodStatus = "Open" | "Locked";
export type Language = "id" | "zh";
export type NormalBalance = "Debit" | "Credit";
export type ReportPosition = "BalanceSheet" | "IncomeStatement";
export type FiscalCategory =
  | "DeductibleNormal"
  | "NonDeductible100"
  | "NonDeductible50"
  | "FinalTax"
  | "NonTaxable";
export type DepreciationAssetKind = "TangibleNonBuilding" | "Building" | "Intangible";

export interface CompanyAccessDto {
  companyId: string;
  companyCode: string;
  companyName: string;
  companyNameZh: string | null;
  companyRole: CompanyRole;
}

export interface UserProfileDto {
  id: string;
  username: string;
  email: string;
  fullName: string;
  originType: UserOriginType;
  systemRole: SystemRole;
  preferredLanguage: Language;
  companies: CompanyAccessDto[];
  avatarDataUrl?: string | null;
}

export interface AuthResponse {
  accessToken: string;
  expiresAt: string;
  user: UserProfileDto;
}

export interface CompanyDto {
  id: string;
  code: string;
  name: string;
  nameZh: string | null;
  npwp: string;
  industryType: IndustryType;
  isPkp: boolean;
  taxRegime: TaxRegime;
  umkmStartYear: number | null;
  requireClientReview: boolean;
  fiscalYearStartMonth: number;
  openingBalanceDate: string;
  address: string;
  city: string;
  signatoryName: string;
  signatoryTitleId: string;
  signatoryTitleZh: string;
  isActive: boolean;
  effectiveRole: CompanyRole;
  openPeriodsCount: number;
  lockedPeriodsCount: number;
  accountsCount: number;
  hasOpeningBalance: boolean;
  postedJournalsCount: number;
  pendingReviewCount: number;
}

export interface CreateCompanyRequest {
  code: string;
  name: string;
  nameZh: string | null;
  npwp: string;
  industryType: IndustryType;
  isPkp: boolean;
  taxRegime: TaxRegime;
  umkmStartYear: number | null;
  requireClientReview: boolean;
  openingBalanceDate: string;
  address: string;
  city?: string;
  signatoryName?: string;
  signatoryTitleId?: string;
  signatoryTitleZh?: string;
}

export interface UserSummaryDto {
  id: string;
  username: string;
  email: string;
  fullName: string;
  originType: UserOriginType;
  systemRole: SystemRole;
  preferredLanguage: Language;
  isActive: boolean;
  lastLoginAt: string | null;
  companyAccesses: CompanyAccessDto[];
  avatarDataUrl?: string | null;
}

export interface CreateUserRequest {
  username?: string;
  email: string;
  fullName: string;
  password: string;
  originType: UserOriginType;
  systemRole: SystemRole;
  preferredLanguage: Language;
  companyAccesses: { companyId: string; companyRole: CompanyRole }[];
  avatarDataUrl?: string | null;
}

export interface FiscalPeriodDto {
  id: string;
  companyId: string;
  year: number;
  month: number;
  status: FiscalPeriodStatus;
  lockedAt: string | null;
  lockedByUserId: string | null;
}

export interface AuditLogDto {
  id: string;
  companyId: string | null;
  userId: string | null;
  actorName: string;
  actorOrigin: UserOriginType;
  action: string;
  entityName: string;
  entityId: string | null;
  summary: string;
  detailJson: string | null;
  createdAt: string;
}

export interface AccountTypeDto {
  id: string;
  code: string;
  nameId: string;
  nameZh: string;
  normalBalance: NormalBalance;
  reportPosition: ReportPosition;
  reportSection: ReportSectionCode;
  defaultFiscalCategory: FiscalCategory;
  sortOrder: number;
  isSystem: boolean;
  isActive: boolean;
}

export interface TaxRateBracketDto {
  id: string;
  tierOrder: number;
  minAmount: number;
  maxAmount: number | null;
  ratePercent: number;
}

export interface TaxRegulationDto {
  id: string;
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
  brackets: TaxRateBracketDto[];
}

export interface FiscalDepreciationGroupDto {
  id: string;
  code: string;
  nameId: string;
  nameZh: string;
  assetKind: DepreciationAssetKind;
  usefulLifeYears: number;
  straightLineRatePercent: number;
  decliningBalanceRatePercent: number | null;
  effectiveFrom: string;
  effectiveTo: string | null;
  regulationRef: string;
}

export interface SptAccountMappingDto {
  id: string;
  code: string;
  nameId: string;
  nameZh: string;
  reportPosition: ReportPosition;
  sortOrder: number;
}

export interface CoaTemplateSummaryDto {
  id: string;
  code: string;
  nameId: string;
  nameZh: string;
  industryType: IndustryType;
  descriptionId: string;
  descriptionZh: string;
  itemsCount: number;
}

export interface AccountDto {
  id: string;
  companyId: string;
  code: string;
  parentId: string | null;
  parentCode: string | null;
  nameId: string;
  nameZh: string;
  accountTypeId: string;
  accountTypeCode: string;
  accountTypeNameId: string;
  accountTypeNameZh: string;
  normalBalance: NormalBalance;
  reportPosition: ReportPosition;
  reportSection: string;
  isHeader: boolean;
  fiscalCategory: FiscalCategory;
  sptMappingId: string | null;
  sptMappingCode: string | null;
  isActive: boolean;
}

export interface CompanyProjectDto {
  id: string;
  companyId: string;
  code: string;
  nameId: string;
  nameZh: string | null;
  category: string;
  isActive: boolean;
}

export interface DemoAccountHintDto {
  fullName: string;
  username?: string;
  email: string;
  roleLabelId: string;
  roleLabelZh: string;
  defaultHintPassword: string;
}

export interface PublicSystemSettingsDto {
  appNameId: string;
  appNameZh: string;
  appSubtitleId: string;
  appSubtitleZh: string;
  brandShortCode: string;
  firmNameId: string;
  firmNameZh: string;
  firmLicenseNo: string;
  footerTextId: string;
  footerTextZh: string;
  supportContact: string;
  defaultCurrencyCode: string;
  defaultFiscalYear: number;
  fiscalYearMin: number;
  fiscalYearMax: number;
  showLoginDemoPanel: boolean;
  systemAnnouncementId: string | null;
  systemAnnouncementZh: string | null;
  demoAccounts: DemoAccountHintDto[];
  defaultExportLangMode: "auto" | "bilingual";
  idleTimeoutMinutes: number;
  appLogoDataUrl?: string | null;
  faviconDataUrl?: string | null;
}

export interface SystemSettingsDto {
  id: string;
  appNameId: string;
  appNameZh: string;
  appSubtitleId: string;
  appSubtitleZh: string;
  brandShortCode: string;
  firmNameId: string;
  firmNameZh: string;
  firmLicenseNo: string;
  firmNpwp: string;
  firmAddress: string;
  firmEmail: string;
  firmPhone: string;
  footerTextId: string;
  footerTextZh: string;
  supportContact: string;
  pdfFooterNoteId: string;
  pdfFooterNoteZh: string;
  defaultSignatoryName: string;
  defaultSignatoryTitleId: string;
  defaultSignatoryTitleZh: string;
  defaultCurrencyCode: string;
  defaultFiscalYear: number;
  fiscalYearMin: number;
  fiscalYearMax: number;
  showLoginDemoPanel: boolean;
  systemAnnouncementId: string | null;
  systemAnnouncementZh: string | null;
  updatedAt: string;
  defaultExportLangMode: "auto" | "bilingual";
  showPdfAddresses: boolean;
  showPdfSignatureBlock: boolean;
  idleTimeoutMinutes: number;
  appLogoDataUrl?: string | null;
  faviconDataUrl?: string | null;
}

export type UpdateSystemSettingsRequest = Omit<SystemSettingsDto, "id" | "updatedAt"> & {
  updateLogos?: boolean;
};

