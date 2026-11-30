using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Application.Common.Interfaces;

public interface ITenantContext
{
    Guid? CompanyId { get; }
    bool BypassRls { get; }
    void SetCompany(Guid companyId);
    void SetBypassRls(bool bypass);
}

public interface ICurrentUserService
{
    Guid UserId { get; }
    string Email { get; }
    string FullName { get; }
    UserOriginType OriginType { get; }
    SystemRole SystemRole { get; }
    int TokenVersion { get; }
    bool IsAuthenticated { get; }
    bool IsInternalSupervisor { get; }
}

public interface IJwtTokenGenerator
{
    string GenerateToken(
        Guid userId,
        string email,
        string fullName,
        UserOriginType originType,
        SystemRole systemRole,
        int tokenVersion = 1);
}

public interface IPasswordHasher
{
    string DummyHash { get; }
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}

public sealed record LiveUserSessionState(
    bool IsActive,
    UserOriginType OriginType,
    SystemRole SystemRole,
    int TokenVersion);

public interface IUserSessionCache
{
    bool TryGet(Guid userId, out LiveUserSessionState? state);
    void Set(Guid userId, LiveUserSessionState state);
    void Invalidate(Guid userId);
}
