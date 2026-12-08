export * from "./accountingMasters";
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
  hasAllCompaniesAccess?: boolean;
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
  hasAllCompaniesAccess?: boolean;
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

export interface AuditLogPageDto {
  items: AuditLogDto[];
  totalCount: number;
  page: number;
  pageSize: number;
  availableActions: string[];
}
