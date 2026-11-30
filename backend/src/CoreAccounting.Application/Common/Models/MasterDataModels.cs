using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Application.Common.Models;

public sealed record AccountTypeDto(
    Guid Id,
    string Code,
    string NameId,
    string NameZh,
    NormalBalance NormalBalance,
    ReportPosition ReportPosition,
    ReportSection ReportSection,
    FiscalCategory DefaultFiscalCategory,
    int SortOrder,
    bool IsSystem,
    bool IsActive
);

public sealed record CreateAccountTypeRequest(
    string Code,
    string NameId,
    string NameZh,
    NormalBalance NormalBalance,
    ReportPosition ReportPosition,
    ReportSection ReportSection,
    FiscalCategory DefaultFiscalCategory,
    int SortOrder
);

public sealed record UpdateAccountTypeRequest(
    string NameId,
    string NameZh,
    NormalBalance NormalBalance,
    ReportPosition ReportPosition,
    ReportSection ReportSection,
    FiscalCategory DefaultFiscalCategory,
    int SortOrder,
    bool IsActive
);

public sealed record TaxRateBracketDto(
    Guid Id,
    int TierOrder,
    decimal MinAmount,
    decimal? MaxAmount,
    decimal RatePercent
);

public sealed record TaxRegulationDto(
    Guid Id,
    string RuleCode,
    string NameId,
    string NameZh,
    string RegulationRef,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    decimal StandardRatePercent,
    decimal? SmallTurnoverLimit,
    decimal? FacilityTurnoverCap,
    decimal? FacilityDiscountPercent,
    int DppFactorNumerator,
    int DppFactorDenominator,
    decimal PkpRoundingUnit,
    string? Notes,
    IReadOnlyList<TaxRateBracketDto> Brackets
);

public sealed record CreateTaxRateBracketRequest(
    int TierOrder,
    decimal MinAmount,
    decimal? MaxAmount,
    decimal RatePercent
);

public sealed record CreateTaxRegulationRequest(
    string RuleCode,
    string NameId,
    string NameZh,
    string RegulationRef,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    decimal StandardRatePercent,
    decimal? SmallTurnoverLimit,
    decimal? FacilityTurnoverCap,
    decimal? FacilityDiscountPercent,
    int DppFactorNumerator,
    int DppFactorDenominator,
    decimal PkpRoundingUnit,
    string? Notes,
    IReadOnlyList<CreateTaxRateBracketRequest>? Brackets
);

public sealed record UpdateTaxRegulationRequest(
    string NameId,
    string NameZh,
    string RegulationRef,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    decimal StandardRatePercent,
    decimal? SmallTurnoverLimit,
    decimal? FacilityTurnoverCap,
    decimal? FacilityDiscountPercent,
    int DppFactorNumerator,
    int DppFactorDenominator,
    decimal PkpRoundingUnit,
    string? Notes
);

public sealed record SaveDepreciationGroupRequest(
    string Code,
    string NameId,
    string NameZh,
    DepreciationAssetKind AssetKind,
    int UsefulLifeYears,
    decimal? StraightLineRatePercent,
    decimal? DecliningBalanceRatePercent,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    string RegulationRef
);

public sealed record SaveSptMappingRequest(
    string Code,
    string NameId,
    string NameZh,
    ReportPosition ReportPosition,
    int SortOrder
);

public sealed record FiscalDepreciationGroupDto(
    Guid Id,
    string Code,
    string NameId,
    string NameZh,
    DepreciationAssetKind AssetKind,
    int UsefulLifeYears,
    decimal StraightLineRatePercent,
    decimal? DecliningBalanceRatePercent,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    string RegulationRef
);

public sealed record SptAccountMappingDto(
    Guid Id,
    string Code,
    string NameId,
    string NameZh,
    ReportPosition ReportPosition,
    int SortOrder
);

public sealed record CoaTemplateSummaryDto(
    Guid Id,
    string Code,
    string NameId,
    string NameZh,
    IndustryType IndustryType,
    string DescriptionId,
    string DescriptionZh,
    int ItemsCount
);

public sealed record CoaTemplateItemDto(
    Guid Id,
    string Code,
    string? ParentCode,
    string NameId,
    string NameZh,
    string AccountTypeCode,
    bool IsHeader,
    FiscalCategory FiscalCategory,
    string? SptMappingCode,
    int SortOrder
);

public sealed record CoaTemplateDetailDto(
    Guid Id,
    string Code,
    string NameId,
    string NameZh,
    IndustryType IndustryType,
    string DescriptionId,
    string DescriptionZh,
    bool IsSystem,
    IReadOnlyList<CoaTemplateItemDto> Items
);

public sealed record SaveCoaTemplateItemInput(
    string Code,
    string? ParentCode,
    string NameId,
    string NameZh,
    string AccountTypeCode,
    bool IsHeader,
    FiscalCategory FiscalCategory,
    string? SptMappingCode,
    int SortOrder
);

public sealed record SaveCoaTemplateRequest(
    string Code,
    string NameId,
    string NameZh,
    IndustryType IndustryType,
    string DescriptionId,
    string DescriptionZh,
    IReadOnlyList<SaveCoaTemplateItemInput> Items
);
