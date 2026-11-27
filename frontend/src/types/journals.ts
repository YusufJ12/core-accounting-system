import type { FiscalCategory, NormalBalance, UserOriginType } from "./accounting";

export type JournalSourceType =
  | "GeneralJournal"
  | "OpeningBalance"
  | "CashBankWorksheet"
  | "BulkImport"
  | "YearEndRollover"
  | "DepreciationAuto"
  | "InventoryClosing";

export type JournalStatus = "Draft" | "PendingReview" | "Posted" | "Rejected";
export type WorksheetDirection = "Outflow" | "Inflow";
export type ImportJobStatus = "Queued" | "Processing" | "Completed" | "CompletedWithErrors" | "Failed";

export interface JournalLineDto {
  id: string;
  lineNo: number;
  accountId: string;
  accountCode: string;
  accountNameId: string;
  accountNameZh: string;
  projectId: string | null;
  projectCode: string | null;
  description: string;
  debit: number;
  credit: number;
  fiscalOverrideCategory: FiscalCategory | null;
}

export interface JournalEntryDto {
  id: string;
  companyId: string;
  journalNumber: string;
  entryDate: string;
  year: number;
  month: number;
  referenceNo: string;
  sourceType: JournalSourceType;
  status: JournalStatus;
  description: string;
  totalDebit: number;
  totalCredit: number;
  createdByUserId: string;
  createdByName: string;
  createdByOrigin: UserOriginType;
  reviewedByUserId: string | null;
  reviewedByName: string | null;
  reviewedAt: string | null;
  reviewNote: string | null;
  createdAt: string;
  updatedAt: string;
  lines: JournalLineDto[];
}

export interface JournalListSummaryDto {
  items: JournalEntryDto[];
  totalCount: number;
  postedCount: number;
  pendingReviewCount: number;
  draftCount: number;
  totalPostedDebit: number;
  totalPostedCredit: number;
  filteredCount?: number;
  page?: number;
  pageSize?: number;
}

export interface OpeningBalanceRowDto {
  accountId: string;
  accountCode: string;
  nameId: string;
  nameZh: string;
  normalBalance: NormalBalance;
  debit: number;
  credit: number;
}

export interface OpeningBalanceSheetDto {
  companyId: string;
  openingBalanceDate: string;
  journalEntryId: string | null;
  journalNumber: string | null;
  status: JournalStatus | null;
  totalDebit: number;
  totalCredit: number;
  rows: OpeningBalanceRowDto[];
}

export interface RolloverPreviewRowDto {
  accountId: string;
  accountCode: string;
  nameId: string;
  nameZh: string;
  normalBalance: NormalBalance;
  endingDebit: number;
  endingCredit: number;
  isRetainedEarningsRollover: boolean;
}

export interface RolloverPreviewDto {
  companyId: string;
  targetYear: number;
  effectiveDate: string;
  priorYearsNetProfit: number;
  retainedEarningsAccountCode: string | null;
  totalDebit: number;
  totalCredit: number;
  rows: RolloverPreviewRowDto[];
}

export interface WorksheetColumnDto {
  id: string;
  columnOrder: number;
  headerId: string;
  headerZh: string;
  contraAccountId: string;
  contraAccountCode: string;
  contraAccountNameId: string;
  contraAccountNameZh: string;
  direction: WorksheetDirection;
}

export interface WorksheetTemplateDto {
  id: string;
  companyId: string;
  code: string;
  nameId: string;
  nameZh: string;
  primaryAccountId: string;
  primaryAccountCode: string;
  primaryAccountNameId: string;
  primaryAccountNameZh: string;
  description: string | null;
  isActive: boolean;
  columns: WorksheetColumnDto[];
}

export interface ImportRowErrorDto {
  rowNumber: number;
  message: string;
}

export interface ImportJobDto {
  id: string;
  companyId: string;
  uploadedByName: string;
  uploadedByOrigin: UserOriginType;
  fileName: string;
  status: ImportJobStatus;
  totalRows: number;
  processedRows: number;
  createdJournalsCount: number;
  errors: ImportRowErrorDto[];
  createdAt: string;
  completedAt: string | null;
}
