using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/users").RequireAuthorization();

        group.MapGet("/", async (
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();

            tenantContext.SetBypassRls(true);
            var users = await db.Users
                .Include(u => u.CompanyAccesses)
                .ThenInclude(a => a.Company)
                .OrderBy(u => u.OriginType)
                .ThenBy(u => u.FullName)
                .ToListAsync(ct);

            var result = users.Select(u => new UserSummaryDto(
                u.Id,
                u.Email,
                u.FullName,
                u.OriginType,
                u.SystemRole,
                u.PreferredLanguage,
                u.IsActive,
                u.LastLoginAt,
                u.CompanyAccesses
                    .Where(a => a.Company != null)
                    .OrderBy(a => a.Company!.Code)
                    .Select(a => new CompanyAccessDto(
                        a.CompanyId,
                        a.Company!.Code,
                        a.Company.Name,
                        a.Company.NameZh,
                        a.CompanyRole))
                    .ToList(),
                u.AvatarDataUrl,
                string.IsNullOrWhiteSpace(u.Username) ? UsernameValidation.DeriveFromEmail(u.Email) : u.Username
            )).ToList();

            return Results.Ok(result);
        });

        group.MapPost("/", async (
            CreateUserRequest req,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            IPasswordHasher hasher,
            CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();

            tenantContext.SetBypassRls(true);
            var email = req.Email.Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(req.Password) || req.Password.Length < 6)
            {
                return Results.BadRequest(new { message = "Email valid dan password minimal 6 karakter wajib diisi." });
            }

            if (await db.Users.AnyAsync(u => u.Email.ToLower() == email, ct))
            {
                return Results.Conflict(new { message = $"Email {email} sudah terdaftar." });
            }

            string username;
            if (!string.IsNullOrWhiteSpace(req.Username))
            {
                if (!UsernameValidation.TryNormalize(req.Username, out username, out var uErr))
                {
                    return Results.BadRequest(new { message = uErr });
                }
                if (await db.Users.AnyAsync(u => u.Username.ToLower() == username, ct))
                {
                    return Results.Conflict(new { message = $"Username {username} sudah terdaftar." });
                }
            }
            else
            {
                var baseUname = UsernameValidation.DeriveFromEmail(email);
                username = await db.Users.AnyAsync(u => u.Username.ToLower() == baseUname, ct)
                    ? $"{baseUname}_{Guid.NewGuid().ToString("N")[..4]}"
                    : baseUname;
            }

            if (req.OriginType == UserOriginType.ExternalClient && req.SystemRole != SystemRole.ClientUser)
            {
                return Results.BadRequest(new { message = "User eksternal klien wajib memakai SystemRole ClientUser." });
            }

            if (!AvatarValidation.TryNormalize(req.AvatarDataUrl, out var normalizedAvatar, out var avatarErr))
            {
                return Results.BadRequest(new { message = avatarErr });
            }

            var now = DateTimeOffset.UtcNow;
            var user = new User
            {
                Id = Guid.NewGuid(),
                Username = username,
                Email = email,
                FullName = req.FullName.Trim(),
                PasswordHash = hasher.Hash(req.Password),
                OriginType = req.OriginType,
                SystemRole = req.SystemRole,
                PreferredLanguage = req.PreferredLanguage == "zh" ? "zh" : "id",
                AvatarDataUrl = normalizedAvatar,
                IsActive = true,
                CreatedAt = now
            };

            foreach (var access in req.CompanyAccesses)
            {
                if (req.OriginType == UserOriginType.ExternalClient
                    && access.CompanyRole is not (CompanyRole.ClientInput or CompanyRole.ClientViewer))
                {
                    return Results.BadRequest(new { message = "User eksternal klien hanya dapat diberi role ClientInput atau ClientViewer." });
                }

                user.CompanyAccesses.Add(new UserCompanyAccess
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    CompanyId = access.CompanyId,
                    CompanyRole = access.CompanyRole,
                    CreatedAt = now
                });
            }

            db.Users.Add(user);
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = req.CompanyAccesses.Count == 1 ? req.CompanyAccesses[0].CompanyId : null,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "USER_CREATED",
                EntityName = "User",
                EntityId = user.Id.ToString(),
                Summary = $"Menambahkan akun @{user.Username} ({user.Email} - {user.OriginType})",
                CreatedAt = now
            });

            await db.SaveChangesAsync(ct);

            var savedAccesses = await db.UserCompanyAccesses
                .Where(a => a.UserId == user.Id)
                .Include(a => a.Company)
                .Select(a => new CompanyAccessDto(a.CompanyId, a.Company!.Code, a.Company.Name, a.Company.NameZh, a.CompanyRole))
                .ToListAsync(ct);

            return Results.Created($"/api/users/{user.Id}", new UserSummaryDto(
                user.Id, user.Email, user.FullName, user.OriginType, user.SystemRole,
                user.PreferredLanguage, user.IsActive, user.LastLoginAt, savedAccesses, user.AvatarDataUrl, user.Username));
        });

        group.MapUserMutationEndpoints();
    }
}
