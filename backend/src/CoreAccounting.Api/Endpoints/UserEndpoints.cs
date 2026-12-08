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
                string.IsNullOrWhiteSpace(u.Username) ? UsernameValidation.DeriveFromEmail(u.Email) : u.Username,
                u.HasAllCompaniesAccess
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

            if (req.SystemRole == SystemRole.FirmOwner && currentUser.SystemRole != SystemRole.FirmOwner)
                return Results.Forbid();

            tenantContext.SetBypassRls(true);
            var email = req.Email.Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(req.FullName))
                return Results.BadRequest(new { message = "Nama lengkap dan email valid wajib diisi." });

            if (!PasswordPolicyValidation.TryValidate(req.Password, out var passwordErr))
                return Results.BadRequest(new { message = passwordErr });

            if (await db.Users.AnyAsync(u => u.Email.ToLower() == email, ct))
                return Results.Conflict(new { message = $"Email {email} sudah terdaftar." });

            string username;
            if (!string.IsNullOrWhiteSpace(req.Username))
            {
                if (!UsernameValidation.TryNormalize(req.Username, out username, out var uErr))
                    return Results.BadRequest(new { message = uErr });

                if (await db.Users.AnyAsync(u => u.Username.ToLower() == username, ct))
                    return Results.Conflict(new { message = $"Username {username} sudah terdaftar." });
            }
            else
            {
                var baseUname = UsernameValidation.DeriveFromEmail(email);
                username = await db.Users.AnyAsync(u => u.Username.ToLower() == baseUname, ct)
                    ? $"{baseUname}_{Guid.NewGuid().ToString("N")[..4]}"
                    : baseUname;
            }

            if (req.OriginType == UserOriginType.ExternalClient && req.SystemRole != SystemRole.ClientUser)
                return Results.BadRequest(new { message = "User eksternal klien wajib memakai SystemRole ClientUser." });

            if (req.OriginType == UserOriginType.InternalFirm && req.SystemRole == SystemRole.ClientUser)
                return Results.BadRequest(new { message = "User internal KKP tidak boleh memakai SystemRole ClientUser." });

            if (req.OriginType == UserOriginType.ExternalClient && req.HasAllCompaniesAccess)
                return Results.BadRequest(new { message = "User eksternal klien tidak boleh memiliki akses semua perusahaan." });

            if (!AvatarValidation.TryNormalize(req.AvatarDataUrl, out var normalizedAvatar, out var avatarErr))
                return Results.BadRequest(new { message = avatarErr });

            var allCompanies = req.OriginType == UserOriginType.InternalFirm
                && req.SystemRole == SystemRole.FirmStaff
                && req.HasAllCompaniesAccess;

            if (!allCompanies)
            {
                var accessErr = await ValidateCompanyAccessesAsync(db, req.OriginType, req.CompanyAccesses, ct);
                if (accessErr != null)
                    return Results.BadRequest(new { message = accessErr });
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
                HasAllCompaniesAccess = allCompanies,
                TokenVersion = 1,
                CreatedAt = now
            };

            if (!allCompanies)
            {
                foreach (var access in req.CompanyAccesses)
                {
                    user.CompanyAccesses.Add(new UserCompanyAccess
                    {
                        Id = Guid.NewGuid(),
                        UserId = user.Id,
                        CompanyId = access.CompanyId,
                        CompanyRole = access.CompanyRole,
                        CreatedAt = now
                    });
                }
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
                user.PreferredLanguage, user.IsActive, user.LastLoginAt, savedAccesses, user.AvatarDataUrl, user.Username, user.HasAllCompaniesAccess));
        });

        group.MapUserMutationEndpoints();
    }

    internal static async Task<string?> ValidateCompanyAccessesAsync(
        CoreAccountingDbContext db,
        UserOriginType originType,
        IReadOnlyList<UserCompanyAssignmentRequest> accesses,
        CancellationToken ct)
    {
        if (accesses.Count == 0) return null;

        var companyIds = accesses.Select(a => a.CompanyId).Distinct().ToList();
        if (companyIds.Count != accesses.Count)
            return "Daftar hak akses perusahaan mengandung entitas duplikat.";

        foreach (var access in accesses)
        {
            if (originType == UserOriginType.ExternalClient
                && access.CompanyRole is not (CompanyRole.ClientInput or CompanyRole.ClientViewer))
            {
                return "User eksternal klien hanya dapat diberi role ClientInput atau ClientViewer.";
            }

            if (originType == UserOriginType.InternalFirm
                && access.CompanyRole is not (CompanyRole.FirmSupervisor or CompanyRole.FirmAccountant))
            {
                return "User internal KKP hanya dapat diberi role FirmSupervisor atau FirmAccountant.";
            }
        }

        var existingCount = await db.Companies.AsNoTracking().CountAsync(c => companyIds.Contains(c.Id), ct);
        if (existingCount != companyIds.Count)
            return "Satu atau lebih perusahaan pada daftar hak akses tidak ditemukan.";

        return null;
    }
}
