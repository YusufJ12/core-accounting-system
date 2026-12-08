using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Domain.Entities;

public sealed class User
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserOriginType OriginType { get; set; }
    public SystemRole SystemRole { get; set; }
    public string PreferredLanguage { get; set; } = "id";
    public string? AvatarDataUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public bool HasAllCompaniesAccess { get; set; }
    public int TokenVersion { get; set; } = 1;
    public int FailedLoginCount { get; set; }
    public DateTimeOffset? LockoutUntil { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? LastLoginAt { get; set; }

    public ICollection<UserCompanyAccess> CompanyAccesses { get; set; } = new List<UserCompanyAccess>();
}
