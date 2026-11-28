using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth");

        group.MapPost("/login", async (
            LoginRequest req,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            IPasswordHasher hasher,
            IJwtTokenGenerator jwt,
            CancellationToken ct) =>
        {
            tenantContext.SetBypassRls(true);
            var identifier = (string.IsNullOrWhiteSpace(req.Identifier) ? req.Email : req.Identifier)
                .Trim()
                .ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(identifier))
            {
                return Results.Unauthorized();
            }

            var user = await db.Users
                .Include(u => u.CompanyAccesses)
                .ThenInclude(a => a.Company)
                .FirstOrDefaultAsync(u => u.Email.ToLower() == identifier || u.Username.ToLower() == identifier, ct);

            if (user is null || !user.IsActive || !hasher.Verify(req.Password, user.PasswordHash))
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(user.Username))
            {
                user.Username = UsernameValidation.DeriveFromEmail(user.Email);
            }
            user.LastLoginAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);

            var companies = await BuildAccessibleCompaniesAsync(db, user, ct);
            var token = jwt.GenerateToken(user.Id, user.Email, user.FullName, user.OriginType, user.SystemRole);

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
                    user.Username
                )));
        });

        group.MapGet("/me", async (
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated) return Results.Unauthorized();

            tenantContext.SetBypassRls(true);
            var user = await db.Users
                .Include(u => u.CompanyAccesses)
                .ThenInclude(a => a.Company)
                .FirstOrDefaultAsync(u => u.Id == currentUser.UserId && u.IsActive, ct);

            if (user is null) return Results.Unauthorized();

            if (string.IsNullOrWhiteSpace(user.Username))
            {
                user.Username = UsernameValidation.DeriveFromEmail(user.Email);
                await db.SaveChangesAsync(ct);
            }

            var companies = await BuildAccessibleCompaniesAsync(db, user, ct);
            return Results.Ok(new UserProfileDto(
                user.Id,
                user.Email,
                user.FullName,
                user.OriginType,
                user.SystemRole,
                user.PreferredLanguage,
                companies,
                user.AvatarDataUrl,
                user.Username));
        }).RequireAuthorization();

        group.MapPut("/language", async (
            ChangeLanguageRequest req,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            var lang = req.PreferredLanguage == "zh" ? "zh" : "id";
            tenantContext.SetBypassRls(true);
            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == currentUser.UserId, ct);
            if (user is null) return Results.NotFound();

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

            var companies = await BuildAccessibleCompaniesAsync(db, user, ct);
            var token = jwt.GenerateToken(user.Id, user.Email, user.FullName, user.OriginType, user.SystemRole);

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
            CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated) return Results.Unauthorized();
            if (string.IsNullOrWhiteSpace(req.NewPassword) || req.NewPassword.Length < 6)
            {
                return Results.BadRequest(new { message = "Kata sandi baru minimal 6 karakter." });
            }

            tenantContext.SetBypassRls(true);
            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == currentUser.UserId && u.IsActive, ct);
            if (user is null) return Results.Unauthorized();

            if (!hasher.Verify(req.CurrentPassword, user.PasswordHash))
            {
                return Results.BadRequest(new { message = "Kata sandi saat ini tidak sesuai." });
            }

            user.PasswordHash = hasher.Hash(req.NewPassword);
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
            return Results.Ok(new { updated = true });
        }).RequireAuthorization();
    }

    private static async Task<IReadOnlyList<CompanyAccessDto>> BuildAccessibleCompaniesAsync(
        CoreAccountingDbContext db,
        Domain.Entities.User user,
        CancellationToken ct)
    {
        if (user.OriginType == UserOriginType.InternalFirm
            && (user.SystemRole == SystemRole.FirmOwner || user.SystemRole == SystemRole.FirmSupervisor))
        {
            return await db.Companies
                .Where(c => c.IsActive)
                .OrderBy(c => c.Code)
                .Select(c => new CompanyAccessDto(c.Id, c.Code, c.Name, c.NameZh, CompanyRole.FirmSupervisor))
                .ToListAsync(ct);
        }

        return user.CompanyAccesses
            .Where(a => a.Company != null && a.Company.IsActive)
            .OrderBy(a => a.Company!.Code)
            .Select(a => new CompanyAccessDto(
                a.CompanyId,
                a.Company!.Code,
                a.Company.Name,
                a.Company.NameZh,
                a.CompanyRole))
            .ToList();
    }
}
