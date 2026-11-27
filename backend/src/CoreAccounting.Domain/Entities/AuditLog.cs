using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Domain.Entities;

public sealed class AuditLog
{
    public Guid Id { get; set; }
    public Guid? CompanyId { get; set; }
    public Guid? UserId { get; set; }
    public string ActorName { get; set; } = string.Empty;
    public UserOriginType ActorOrigin { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string? DetailJson { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
