using System.Text.RegularExpressions;
using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Application.Common.Models;

public static partial class UsernameValidation
{
    [GeneratedRegex(@"^[a-z0-9][a-z0-9._-]{2,63}$", RegexOptions.CultureInvariant)]
    private static partial Regex UsernameRegex();

    [GeneratedRegex(@"[^a-z0-9._-]+", RegexOptions.CultureInvariant)]
    private static partial Regex InvalidCharsRegex();

    public static string DeriveFromEmail(string email)
    {
        var local = email.Split('@')[0].Trim().ToLowerInvariant();
        var cleaned = InvalidCharsRegex().Replace(local, "_").Trim('.', '_', '-');
        if (string.IsNullOrEmpty(cleaned)) cleaned = "user";
        if (cleaned.Length < 3) cleaned += "_usr";
        return cleaned.Length > 56 ? cleaned[..56] : cleaned;
    }

    public static bool TryNormalize(string? raw, out string normalized, out string? error)
    {
        normalized = (raw ?? string.Empty).Trim().ToLowerInvariant();
        if (!UsernameRegex().IsMatch(normalized))
        {
            error = "Username harus 3-64 karakter (huruf kecil, angka, titik, garis bawah, atau tanda hubung, tanpa spasi atau @).";
            return false;
        }
        error = null;
        return true;
    }
}

public static class AvatarValidation
{
    private const int MaxAvatarDataUrlLength = 260_000;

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

public sealed record LoginRequest(string Email, string Password, string? Identifier = null);

public sealed record ChangeLanguageRequest(string PreferredLanguage);

public sealed record UpdateMyProfileRequest(
    string FullName,
    string Email,
    string PreferredLanguage,
    string? AvatarDataUrl = null,
    bool UpdateAvatar = false,
    string? Username = null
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
    string? AvatarDataUrl = null,
    string Username = ""
);

public sealed record AuthResponse(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    UserProfileDto User
);
