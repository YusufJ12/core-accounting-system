namespace CoreAccounting.Domain.Enums;

public enum UserOriginType
{
    InternalFirm = 1,
    ExternalClient = 2
}

public enum SystemRole
{
    FirmOwner = 1,
    FirmSupervisor = 2,
    FirmStaff = 3,
    ClientUser = 4
}

public enum CompanyRole
{
    FirmSupervisor = 1,
    FirmAccountant = 2,
    ClientInput = 3,
    ClientViewer = 4
}

public enum IndustryType
{
    Service = 1,
    Trading = 2,
    Manufacturing = 3,
    PropertyConstruction = 4,
    FoodAndBeverage = 5,
    Other = 6
}

public enum TaxRegime
{
    GeneralArt17 = 1,
    UmkmFinalPp55 = 2,
    DominantFinalArt4_2 = 3
}

public enum FiscalPeriodStatus
{
    Open = 1,
    Locked = 2
}

public enum NormalBalance
{
    Debit = 1,
    Credit = 2
}

public enum ReportPosition
{
    BalanceSheet = 1,
    IncomeStatement = 2
}

public enum ReportSection
{
    CurrentAsset = 1,
    FixedAsset = 2,
    ContraAsset = 3,
    CurrentLiability = 4,
    LongTermLiability = 5,
    Equity = 6,
    ContraEquity = 7,
    OperatingRevenue = 11,
    CogsPurchase = 12,
    CogsDirect = 13,
    CogsRawMaterial = 14,
    CogsDirectLabor = 15,
    CogsOverhead = 16,
    SellingExpense = 17,
    GeneralAdminExpense = 18,
    OtherIncome = 19,
    OtherExpense = 20,
    IncomeTaxExpense = 21
}

public enum FiscalCategory
{
    DeductibleNormal = 1,
    NonDeductible100 = 2,
    NonDeductible50 = 3,
    FinalTax = 4,
    NonTaxable = 5
}

public enum DepreciationAssetKind
{
    TangibleNonBuilding = 1,
    Building = 2,
    Intangible = 3
}

public enum JournalSourceType
{
    GeneralJournal = 1,
    OpeningBalance = 2,
    CashBankWorksheet = 3,
    BulkImport = 4,
    YearEndRollover = 5,
    DepreciationAuto = 6,
    InventoryClosing = 7
}

public enum JournalStatus
{
    Draft = 1,
    PendingReview = 2,
    Posted = 3,
    Rejected = 4
}

public enum WorksheetDirection
{
    Outflow = 1,
    Inflow = 2
}

public enum ImportJobStatus
{
    Queued = 1,
    Processing = 2,
    Completed = 3,
    CompletedWithErrors = 4,
    Failed = 5
}

public enum DepreciationMethod
{
    StraightLine = 1,
    DecliningBalance = 2
}

public enum AssetCostAllocation
{
    GeneralAdmin = 1,
    FactoryOverhead = 2
}

public enum FixedAssetStatus
{
    Active = 1,
    Disposed = 2
}
