using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Application.Common.Models;

public static class AvatarValidation
{
    private const int MaxAvatarDataUrlLength = 200_000;

    public static bool TryNormalize(string? raw, out string? normalized, out string? error)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            normalized = null;
            error = null;
            return true;
        }

        var trimmed = raw.Trim();
        var validPrefix = trimmed.StartsWith("data:image/png;base64,", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("data:image/jpeg;base64,", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("data:image/webp;base64,", StringComparison.OrdinalIgnoreCase);

        if (!validPrefix || trimmed.Length > MaxAvatarDataUrlLength)
        {
            normalized = null;
            error = "Format foto harus PNG, JPG, atau WebP (maksimal 150 KB).";
            return false;
        }

        normalized = trimmed;
        error = null;
        return true;
    }
}

public sealed record LoginRequest(string Email, string Password);

public sealed record ChangeLanguageRequest(string PreferredLanguage);

public sealed record UpdateMyProfileRequest(
    string FullName,
    string Email,
    string PreferredLanguage,
    string? AvatarDataUrl = null,
    bool UpdateAvatar = false
);

public sealed record ChangeMyPasswordRequest(
    string CurrentPassword,
    string NewPassword
);

public sealed record CompanyAccessDto(
    Guid CompanyId,
    string CompanyCode,
    string CompanyName,
    string? CompanyNameZh,
    CompanyRole CompanyRole
);

public sealed record UserProfileDto(
    Guid Id,
    string Email,
    string FullName,
    UserOriginType OriginType,
    SystemRole SystemRole,
    string PreferredLanguage,
    IReadOnlyList<CompanyAccessDto> Companies,
    string? AvatarDataUrl = null
);

public sealed record AuthResponse(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    UserProfileDto User
);
