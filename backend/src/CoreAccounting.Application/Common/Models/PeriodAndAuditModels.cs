using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Application.Common.Models;

public sealed record FiscalPeriodDto(
    Guid Id,
    Guid CompanyId,
    int Year,
    int Month,
    FiscalPeriodStatus Status,
    DateTimeOffset? LockedAt,
    Guid? LockedByUserId
);

public sealed record AuditLogDto(
    Guid Id,
    Guid? CompanyId,
    Guid? UserId,
    string ActorName,
    UserOriginType ActorOrigin,
    string Action,
    string EntityName,
    string? EntityId,
    string Summary,
    string? DetailJson,
    DateTimeOffset CreatedAt
);

public sealed record AuditLogPageDto(
    IReadOnlyList<AuditLogDto> Items,
    int TotalCount,
    int Page,
    int PageSize,
    IReadOnlyList<string> AvailableActions
);
