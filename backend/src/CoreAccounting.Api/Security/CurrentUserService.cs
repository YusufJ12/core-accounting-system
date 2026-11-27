using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Api.Security;

public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid UserId
    {
        get
        {
            var raw = Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);
            return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
        }
    }

    public string Email =>
        Principal?.FindFirstValue(ClaimTypes.Email)
        ?? Principal?.FindFirstValue(JwtRegisteredClaimNames.Email)
        ?? string.Empty;

    public string FullName =>
        Principal?.FindFirstValue("full_name") ?? Email;

    public UserOriginType OriginType
    {
        get
        {
            var raw = Principal?.FindFirstValue("origin_type");
            return Enum.TryParse<UserOriginType>(raw, out var val) ? val : UserOriginType.ExternalClient;
        }
    }

    public SystemRole SystemRole
    {
        get
        {
            var raw = Principal?.FindFirstValue(ClaimTypes.Role);
            return Enum.TryParse<SystemRole>(raw, out var val) ? val : SystemRole.ClientUser;
        }
    }

    public bool IsInternalSupervisor =>
        OriginType == UserOriginType.InternalFirm
        && (SystemRole == SystemRole.FirmOwner || SystemRole == SystemRole.FirmSupervisor);
}
