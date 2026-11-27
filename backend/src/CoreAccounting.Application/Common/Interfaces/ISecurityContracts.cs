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
    bool IsAuthenticated { get; }
    bool IsInternalSupervisor { get; }
}

public interface IJwtTokenGenerator
{
    string GenerateToken(Guid userId, string email, string fullName, UserOriginType originType, SystemRole systemRole);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}
