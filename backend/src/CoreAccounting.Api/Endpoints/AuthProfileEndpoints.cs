using System.Text;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

internal static class AuthProfileEndpoints
{
    public static void MapAuthProfileEndpoints(this RouteGroupBuilder group)
    {
        group.MapPut("/language", async (
            ChangeLanguageRequest req,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            var lang = req.PreferredLanguage == "zh" ? "zh" : "id";
            tenantContext.SetBypassRls(true);
            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == currentUser.UserId && u.IsActive, ct);
            if (user is null) return Results.Unauthorized();

            user.PreferredLanguage = lang;
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { preferredLanguage = lang });
        }).RequireAuthorization();

        group.MapPut("/profile", async (
            UpdateMyProfileRequest req,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            IJwtTokenGenerator jwt,
            CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated) return Results.Unauthorized();
            var fullName = req.FullName.Trim();
            var email = req.Email.Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email))
            {
                return Results.BadRequest(new { message = "Nama lengkap dan email wajib diisi." });
            }

            tenantContext.SetBypassRls(true);
            var user = await db.Users
                .Include(u => u.CompanyAccesses)
                .ThenInclude(a => a.Company)
                .FirstOrDefaultAsync(u => u.Id == currentUser.UserId && u.IsActive, ct);
            if (user is null) return Results.Unauthorized();

            var duplicate = await db.Users.AnyAsync(u => u.Id != user.Id && u.Email.ToLower() == email, ct);
            if (duplicate)
            {
                return Results.Conflict(new { message = $"Email {email} sudah digunakan oleh akun lain." });
            }

            if (req.Username is not null)
            {
                if (!UsernameValidation.TryNormalize(req.Username, out var uname, out var uErr))
                {
                    return Results.BadRequest(new { message = uErr });
                }

                if (await db.Users.AnyAsync(u => u.Id != user.Id && u.Username.ToLower() == uname, ct))
                {
                    return Results.Conflict(new { message = $"Username {uname} sudah digunakan oleh akun lain." });
                }

                user.Username = uname;
            }
            else if (string.IsNullOrWhiteSpace(user.Username))
            {
                user.Username = UsernameValidation.DeriveFromEmail(email);
            }

            var oldName = user.FullName;
            if (req.UpdateAvatar)
            {
                if (!AvatarValidation.TryNormalize(req.AvatarDataUrl, out var normalizedAvatar, out var avatarErr))
                {
                    return Results.BadRequest(new { message = avatarErr });
                }

                user.AvatarDataUrl = normalizedAvatar;
            }

            user.FullName = fullName;
            user.Email = email;
            user.PreferredLanguage = req.PreferredLanguage == "zh" ? "zh" : "id";

            db.AuditLogs.Add(new Domain.Entities.AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = null,
                UserId = user.Id,
                ActorName = user.FullName,
                ActorOrigin = user.OriginType,
                Action = "USER_PROFILE_UPDATED",
                EntityName = "User",
                EntityId = user.Id.ToString(),
                Summary = $"Memperbarui profil akun @{user.Username} ({oldName} -> {user.FullName})",
                CreatedAt = DateTimeOffset.UtcNow
            });

            await db.SaveChangesAsync(ct);

            var companies = await AuthEndpoints.BuildAccessibleCompaniesAsync(db, user, ct);
            var token = jwt.GenerateToken(
                user.Id,
                user.Email,
                user.FullName,
                user.OriginType,
                user.SystemRole,
                user.TokenVersion);

            return Results.Ok(new AuthResponse(
                token,
                DateTimeOffset.UtcNow.AddHours(12),
                new UserProfileDto(
                    user.Id,
                    user.Email,
                    user.FullName,
                    user.OriginType,
                    user.SystemRole,
                    user.PreferredLanguage,
                    companies,
                    user.AvatarDataUrl,
                    user.Username)));
        }).RequireAuthorization();

        group.MapPut("/password", async (
            ChangeMyPasswordRequest req,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            IPasswordHasher hasher,
            IJwtTokenGenerator jwt,
            IUserSessionCache sessionCache,
            CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated) return Results.Unauthorized();
            if (!PasswordPolicyValidation.TryValidate(req.NewPassword, out var passwordErr))
            {
                return Results.BadRequest(new { message = passwordErr });
            }

            tenantContext.SetBypassRls(true);
            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == currentUser.UserId && u.IsActive, ct);
            if (user is null) return Results.Unauthorized();

            var currentPw = req.CurrentPassword ?? string.Empty;
            if (currentPw.Length == 0
                || Encoding.UTF8.GetByteCount(currentPw) > PasswordPolicyValidation.MaxUtf8Bytes
                || !hasher.Verify(currentPw, user.PasswordHash))
            {
                return Results.BadRequest(new { message = "Kata sandi saat ini tidak sesuai." });
            }

            if (string.Equals(currentPw, req.NewPassword, StringComparison.Ordinal))
            {
                return Results.BadRequest(new { message = "Kata sandi baru tidak boleh sama dengan kata sandi saat ini." });
            }

            user.PasswordHash = hasher.Hash(req.NewPassword);
            user.TokenVersion += 1;
            user.FailedLoginCount = 0;
            user.LockoutUntil = null;
            db.AuditLogs.Add(new Domain.Entities.AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = null,
                UserId = user.Id,
                ActorName = user.FullName,
                ActorOrigin = user.OriginType,
                Action = "USER_PASSWORD_CHANGED",
                EntityName = "User",
                EntityId = user.Id.ToString(),
                Summary = $"Mengubah kata sandi akun {user.Email}",
                CreatedAt = DateTimeOffset.UtcNow
            });

            await db.SaveChangesAsync(ct);
            sessionCache.Invalidate(user.Id);

            var newToken = jwt.GenerateToken(
                user.Id,
                user.Email,
                user.FullName,
                user.OriginType,
                user.SystemRole,
                user.TokenVersion);

            return Results.Ok(new
            {
                updated = true,
                accessToken = newToken,
                expiresAt = DateTimeOffset.UtcNow.AddHours(12)
            });
        }).RequireAuthorization();
    }
}
