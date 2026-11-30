using System.Text;
using System.Text.RegularExpressions;
using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Application.Common.Models;

public static class PasswordPolicyValidation
{
    public const int MinLength = 8;
    public const int MaxUtf8Bytes = 72;

    public static bool TryValidate(string? password, out string? error)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < MinLength)
        {
            error = $"Kata sandi minimal {MinLength} karakter.";
            return false;
        }

        if (Encoding.UTF8.GetByteCount(password) > MaxUtf8Bytes)
        {
            error = $"Kata sandi maksimal {MaxUtf8Bytes} byte UTF-8.";
            return false;
        }

        error = null;
        return true;
    }
}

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
    private const int MaxDecodedBytes = 195_000;

    public static bool TryNormalize(string? raw, out string? normalized, out string? error)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            normalized = null;
            error = null;
            return true;
        }

        var trimmed = raw.Trim();
        string? expectedKind = null;
        string? b64 = null;

        if (trimmed.StartsWith("data:image/png;base64,", StringComparison.OrdinalIgnoreCase))
        {
            expectedKind = "png";
            b64 = trimmed["data:image/png;base64,".Length..];
        }
        else if (trimmed.StartsWith("data:image/jpeg;base64,", StringComparison.OrdinalIgnoreCase))
        {
            expectedKind = "jpeg";
            b64 = trimmed["data:image/jpeg;base64,".Length..];
        }
        else if (trimmed.StartsWith("data:image/webp;base64,", StringComparison.OrdinalIgnoreCase))
        {
            expectedKind = "webp";
            b64 = trimmed["data:image/webp;base64,".Length..];
        }

        if (expectedKind is null || string.IsNullOrWhiteSpace(b64) || trimmed.Length > MaxAvatarDataUrlLength)
        {
            normalized = null;
            error = "Format foto harus PNG, JPG, atau WebP (maksimal 150 KB).";
            return false;
        }

        byte[] decoded;
        try
        {
            decoded = Convert.FromBase64String(b64);
        }
        catch (FormatException)
        {
            normalized = null;
            error = "Data gambar Base64 tidak valid.";
            return false;
        }

        if (decoded.Length < 12 || decoded.Length > MaxDecodedBytes || !MatchesMagicBytes(decoded, expectedKind))
        {
            normalized = null;
            error = "Isi berkas gambar tidak cocok dengan format PNG, JPG, atau WebP yang valid.";
            return false;
        }

        normalized = trimmed;
        error = null;
        return true;
    }

    private static bool MatchesMagicBytes(ReadOnlySpan<byte> bytes, string kind) => kind switch
    {
        "png" => bytes.Length >= 8
            && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47
            && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A,
        "jpeg" => bytes.Length >= 3
            && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF,
        "webp" => bytes.Length >= 12
            && bytes[0] == (byte)'R' && bytes[1] == (byte)'I' && bytes[2] == (byte)'F' && bytes[3] == (byte)'F'
            && bytes[8] == (byte)'W' && bytes[9] == (byte)'E' && bytes[10] == (byte)'B' && bytes[11] == (byte)'P',
        _ => false
    };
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
