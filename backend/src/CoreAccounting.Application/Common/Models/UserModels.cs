using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Application.Common.Models;

public sealed record UserCompanyAssignmentRequest(
    Guid CompanyId,
    CompanyRole CompanyRole
);

public sealed record UserSummaryDto(
    Guid Id,
    string Email,
    string FullName,
    UserOriginType OriginType,
    SystemRole SystemRole,
    string PreferredLanguage,
    bool IsActive,
    DateTimeOffset? LastLoginAt,
    IReadOnlyList<CompanyAccessDto> CompanyAccesses,
    string? AvatarDataUrl = null,
    string Username = "",
    bool HasAllCompaniesAccess = false
);

public sealed record CreateUserRequest(
    string Email,
    string FullName,
    string Password,
    UserOriginType OriginType,
    SystemRole SystemRole,
    string PreferredLanguage,
    IReadOnlyList<UserCompanyAssignmentRequest> CompanyAccesses,
    string? AvatarDataUrl = null,
    string? Username = null,
    bool HasAllCompaniesAccess = false
);

public sealed record UpdateUserAccessRequest(
    bool IsActive,
    IReadOnlyList<UserCompanyAssignmentRequest> CompanyAccesses,
    bool HasAllCompaniesAccess = false
);

public sealed record UpdateUserMasterRequest(
    string FullName,
    string Email,
    string PreferredLanguage,
    bool IsActive,
    string? NewPassword,
    IReadOnlyList<UserCompanyAssignmentRequest> CompanyAccesses,
    string? AvatarDataUrl = null,
    bool UpdateAvatar = false,
    string? Username = null,
    SystemRole? SystemRole = null,
    bool HasAllCompaniesAccess = false
);
