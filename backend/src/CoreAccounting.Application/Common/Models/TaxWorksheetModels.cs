using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Application.Common.Models;

public sealed record TaxLossCarryforwardDto(
    Guid Id,
    int LossYear,
    int ExpiresInYear,
    decimal InitialLossAmount,
    decimal UsedAmountPriorYears,
    decimal RemainingAvailable,
    string? Notes);

public sealed record SaveTaxLossCarryforwardRequest(
    int LossYear,
    decimal InitialLossAmount,
    decimal UsedAmountPriorYears,
    string? Notes);

public sealed record FiscalReconciliationAccountLineDto(
    Guid AccountId,
    string AccountCode,
    string NameId,
    string NameZh,
    ReportSection Section,
    FiscalCategory FiscalCategory,
    decimal CommercialAmount,
    decimal PositiveCorrection,
    decimal NegativeCorrection,
    decimal FiscalAmount,
    string ReasonCode,
    string ReasonZh = "");

public sealed record ManualFiscalAdjustmentDto(
    string Id,
    string Description,
    string RegulationRef,
    decimal PositiveCorrection,
    decimal NegativeCorrection);

public sealed record LossCompensationUsageDto(
    int LossYear,
    int ExpiresInYear,
    decimal AvailableAmount,
    decimal UsedThisYear,
    decimal RemainingAfter,
    Guid TaxLossCarryforwardId = default);

public sealed record CorporateTaxComputationDto(
    int TaxYear,
    TaxRegime AppliedRegime,
    string AppliedRegulationRef,
    decimal CommercialTurnover,
    decimal FinalTaxedTurnover,
    decimal NonFinalTurnover,
    decimal CommercialProfitBeforeTax,
    IReadOnlyList<FiscalReconciliationAccountLineDto> AccountReconciliations,
    IReadOnlyList<ManualFiscalAdjustmentDto> ManualAdjustments,
    decimal TotalPositiveCorrections,
    decimal TotalNegativeCorrections,
    decimal FiscalNetIncome,
    IReadOnlyList<LossCompensationUsageDto> LossUsages,
    decimal TotalLossCompensated,
    decimal TaxableIncomePkpRounded,
    decimal Facility31EPkp,
    decimal NonFacilityPkp,
    decimal StandardRatePercent,
    decimal FacilityRatePercent,
    decimal CorporateTaxPayable,
    decimal UmkmFinalTaxEstimate,
    decimal LedgerPrepaidPph22,
    decimal LedgerPrepaidPph23,
    decimal LedgerPrepaidPph25,
    decimal CreditPph22,
    decimal CreditPph23,
    decimal CreditPph24,
    decimal CreditPph25,
    decimal TotalTaxCredits,
    decimal UnderOrOverPaymentAmount,
    string SettlementStatus,
    decimal EstimatedNextYearMonthlyPph25,
    string? Notes,
    decimal PkpRoundingUnit = 1000m,
    decimal SmallTurnoverLimit = 4_800_000_000m,
    decimal FacilityTurnoverCap = 50_000_000_000m,
    decimal UmkmRatePercent = 0.5m,
    decimal Art31EGrossTurnover = 0m,
    string? UmkmExpiredWarning = null,
    string? RegimeStatusNoteId = null,
    string? RegimeStatusNoteZh = null);

public sealed record SaveAnnualTaxWorksheetRequest(
    IReadOnlyList<ManualFiscalAdjustmentDto> ManualAdjustments,
    decimal CreditPph22,
    decimal CreditPph23,
    decimal CreditPph24,
    decimal CreditPph25,
    string? Notes);
