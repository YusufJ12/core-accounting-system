using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Application.Common.Models;

public sealed record AccountDto(
    Guid Id,
    Guid CompanyId,
    string Code,
    Guid? ParentId,
    string? ParentCode,
    string NameId,
    string NameZh,
    Guid AccountTypeId,
    string AccountTypeCode,
    string AccountTypeNameId,
    string AccountTypeNameZh,
    NormalBalance NormalBalance,
    ReportPosition ReportPosition,
    ReportSection ReportSection,
    bool IsHeader,
    FiscalCategory FiscalCategory,
    Guid? SptMappingId,
    string? SptMappingCode,
    bool IsActive
);

public sealed record CreateAccountRequest(
    string Code,
    Guid? ParentId,
    string NameId,
    string NameZh,
    Guid AccountTypeId,
    NormalBalance NormalBalance,
    bool IsHeader,
    FiscalCategory FiscalCategory,
    Guid? SptMappingId
);

public sealed record UpdateAccountRequest(
    Guid? ParentId,
    string NameId,
    string NameZh,
    Guid AccountTypeId,
    NormalBalance NormalBalance,
    bool IsHeader,
    FiscalCategory FiscalCategory,
    Guid? SptMappingId,
    bool IsActive
);

public sealed record ApplyCoaTemplateRequest(Guid TemplateId);

public sealed record CopyCoaFromCompanyRequest(Guid SourceCompanyId);

public sealed record CoaBulkResultDto(int AddedCount, int SkippedCount);

public sealed record SuggestAccountNameZhRequest(string NameId, Guid? AccountTypeId);

public sealed record SuggestAccountNameZhResponse(string NameZh, string Source);

public sealed record CompanyProjectDto(
    Guid Id,
    Guid CompanyId,
    string Code,
    string NameId,
    string? NameZh,
    string Category,
    bool IsActive
);

public sealed record CreateProjectRequest(
    string Code,
    string NameId,
    string? NameZh,
    string Category
);

public sealed record UpdateProjectRequest(
    string NameId,
    string? NameZh,
    string Category,
    bool IsActive
);
