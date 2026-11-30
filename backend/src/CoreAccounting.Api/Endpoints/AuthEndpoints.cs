using System.Text;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

public static class AuthEndpoints
{
    private const int MaxFailedLoginAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth");

        group.MapPost("/login", async (
            LoginRequest req,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            IPasswordHasher hasher,
            IJwtTokenGenerator jwt,
            IUserSessionCache sessionCache,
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

            var now = DateTimeOffset.UtcNow;
            var user = await db.Users
                .Include(u => u.CompanyAccesses)
                .ThenInclude(a => a.Company)
                .FirstOrDefaultAsync(u => u.Email.ToLower() == identifier || u.Username.ToLower() == identifier, ct);

            if (user is { IsActive: true, LockoutUntil: var lockedUntil } && lockedUntil > now)
            {
                return Results.Json(
                    new { message = "Akun terkunci sementara karena terlalu banyak percobaan login gagal. Coba lagi dalam beberapa menit." },
                    statusCode: StatusCodes.Status429TooManyRequests);
            }

            var rawPassword = req.Password ?? string.Empty;
            var passwordWithinLimit = rawPassword.Length > 0
                && Encoding.UTF8.GetByteCount(rawPassword) <= PasswordPolicyValidation.MaxUtf8Bytes;
            var hashToVerify = user is { IsActive: true } ? user.PasswordHash : hasher.DummyHash;
            var candidateForBcrypt = passwordWithinLimit ? rawPassword : "invalid-password-length-guard";
            var passwordOk = hasher.Verify(candidateForBcrypt, hashToVerify) && passwordWithinLimit;

            if (user is null || !user.IsActive || !passwordOk)
            {
                if (user is { IsActive: true })
                {
                    user.FailedLoginCount += 1;
                    var lockedNow = user.FailedLoginCount >= MaxFailedLoginAttempts;
                    if (lockedNow)
                    {
                        user.LockoutUntil = now.Add(LockoutDuration);
                        user.FailedLoginCount = 0;
                    }

                    db.AuditLogs.Add(new Domain.Entities.AuditLog
                    {
                        Id = Guid.NewGuid(),
                        CompanyId = null,
                        UserId = user.Id,
                        ActorName = user.FullName,
                        ActorOrigin = user.OriginType,
                        Action = lockedNow ? "LOGIN_LOCKED" : "LOGIN_FAILED",
                        EntityName = "User",
                        EntityId = user.Id.ToString(),
                        Summary = lockedNow
                            ? $"Akun {user.Email} terkunci selama 15 menit setelah {MaxFailedLoginAttempts} kali gagal login."
                            : $"Percobaan login gagal ke-{user.FailedLoginCount} untuk akun {user.Email}.",
                        CreatedAt = now
                    });
                    await db.SaveChangesAsync(ct);
                }

                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(user.Username))
            {
                user.Username = UsernameValidation.DeriveFromEmail(user.Email);
            }

            user.FailedLoginCount = 0;
            user.LockoutUntil = null;
            user.LastLoginAt = now;
            await db.SaveChangesAsync(ct);

            sessionCache.Set(
                user.Id,
                new LiveUserSessionState(user.IsActive, user.OriginType, user.SystemRole, user.TokenVersion));

            var companies = await BuildAccessibleCompaniesAsync(db, user, ct);
            var token = jwt.GenerateToken(
                user.Id,
                user.Email,
                user.FullName,
                user.OriginType,
                user.SystemRole,
                user.TokenVersion);

            return Results.Ok(new AuthResponse(
                token,
                now.AddHours(12),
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
        }).RequireRateLimiting("auth-login");

        group.MapPost("/logout", async (
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            IUserSessionCache sessionCache,
            CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated) return Results.Unauthorized();

            tenantContext.SetBypassRls(true);
            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == currentUser.UserId && u.IsActive, ct);
            if (user is null) return Results.Unauthorized();

            user.TokenVersion += 1;
            db.AuditLogs.Add(new Domain.Entities.AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = null,
                UserId = user.Id,
                ActorName = user.FullName,
                ActorOrigin = user.OriginType,
                Action = "USER_LOGOUT",
                EntityName = "User",
                EntityId = user.Id.ToString(),
                Summary = $"Logout sesi aktif akun {user.Email}",
                CreatedAt = DateTimeOffset.UtcNow
            });

            await db.SaveChangesAsync(ct);
            sessionCache.Invalidate(user.Id);
            return Results.NoContent();
        }).RequireAuthorization();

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

        group.MapAuthProfileEndpoints();
    }

    internal static async Task<IReadOnlyList<CompanyAccessDto>> BuildAccessibleCompaniesAsync(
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
