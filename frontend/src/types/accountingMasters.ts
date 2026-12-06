import type {
  DepreciationAssetKind,
  FiscalCategory,
  IndustryType,
  NormalBalance,
  ReportPosition,
} from "./accounting";
import type { ReportSectionCode } from "./taxAndAssets";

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

export interface CoaTemplateItemDto {
  id: string;
  code: string;
  parentCode: string | null;
  nameId: string;
  nameZh: string;
  accountTypeCode: string;
  isHeader: boolean;
  fiscalCategory: FiscalCategory;
  sptMappingCode: string | null;
  sortOrder: number;
}

export interface CoaTemplateDetailDto {
  id: string;
  code: string;
  nameId: string;
  nameZh: string;
  industryType: IndustryType;
  descriptionId: string;
  descriptionZh: string;
  isSystem: boolean;
  items: CoaTemplateItemDto[];
}

export interface SaveCoaTemplateItemInput {
  code: string;
  parentCode: string | null;
  nameId: string;
  nameZh: string;
  accountTypeCode: string;
  isHeader: boolean;
  fiscalCategory: FiscalCategory;
  sptMappingCode: string | null;
  sortOrder: number;
}

export interface SaveCoaTemplateRequest {
  code: string;
  nameId: string;
  nameZh: string;
  industryType: IndustryType;
  descriptionId: string;
  descriptionZh: string;
  items: SaveCoaTemplateItemInput[];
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
