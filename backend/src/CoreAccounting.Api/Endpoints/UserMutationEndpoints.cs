using System.Text.Json;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

public static class UserMutationEndpoints
{
    public static void MapUserMutationEndpoints(this RouteGroupBuilder group)
    {
        group.MapPut("/{id:guid}/company-access", async (
            Guid id,
            UpdateUserAccessRequest req,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();

            tenantContext.SetBypassRls(true);
            var user = await db.Users.Include(u => u.CompanyAccesses).FirstOrDefaultAsync(u => u.Id == id, ct);
            if (user is null) return Results.NotFound();

            if (user.Id == currentUser.UserId && !req.IsActive)
                return Results.BadRequest(new { message = "Anda tidak dapat menonaktifkan akun Anda sendiri." });

            var oldAccess = user.CompanyAccesses.Select(a => new { a.CompanyId, Role = a.CompanyRole.ToString() }).ToList();
            var oldActive = user.IsActive;

            user.IsActive = req.IsActive;
            db.UserCompanyAccesses.RemoveRange(user.CompanyAccesses);

            var now = DateTimeOffset.UtcNow;
            foreach (var access in req.CompanyAccesses)
            {
                if (user.OriginType == UserOriginType.ExternalClient
                    && access.CompanyRole is not (CompanyRole.ClientInput or CompanyRole.ClientViewer))
                {
                    return Results.BadRequest(new { message = "User eksternal klien hanya dapat diberi role ClientInput atau ClientViewer." });
                }

                db.UserCompanyAccesses.Add(new UserCompanyAccess
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    CompanyId = access.CompanyId,
                    CompanyRole = access.CompanyRole,
                    CreatedAt = now
                });
            }

            var newAccess = req.CompanyAccesses.Select(a => new { a.CompanyId, Role = a.CompanyRole.ToString() }).ToList();
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = req.CompanyAccesses.Count == 1 ? req.CompanyAccesses[0].CompanyId : null,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "USER_ACCESS_UPDATED",
                EntityName = "User",
                EntityId = user.Id.ToString(),
                Summary = $"Ubah hak akses PT pengguna {user.FullName} ({user.Email}) [Aktif: {user.IsActive}, PT: {req.CompanyAccesses.Count}]",
                DetailJson = JsonSerializer.Serialize(new
                {
                    before = new { isActive = oldActive, accesses = oldAccess },
                    after = new { isActive = user.IsActive, accesses = newAccess }
                }),
                CreatedAt = now
            });

            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        group.MapPut("/{id:guid}", async (
            Guid id,
            UpdateUserMasterRequest req,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            IPasswordHasher hasher,
            CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();
            if (string.IsNullOrWhiteSpace(req.FullName) || string.IsNullOrWhiteSpace(req.Email))
                return Results.BadRequest(new { message = "Nama lengkap dan email wajib diisi." });

            tenantContext.SetBypassRls(true);
            var user = await db.Users.Include(u => u.CompanyAccesses).FirstOrDefaultAsync(u => u.Id == id, ct);
            if (user is null) return Results.NotFound();

            var email = req.Email.Trim().ToLowerInvariant();
            if (await db.Users.AnyAsync(u => u.Id != id && u.Email.ToLower() == email, ct))
                return Results.Conflict(new { message = $"Email {email} sudah digunakan oleh akun lain." });

            if (!string.IsNullOrWhiteSpace(req.Username))
            {
                if (!UsernameValidation.TryNormalize(req.Username, out var uname, out var uErr))
                    return Results.BadRequest(new { message = uErr });
                if (await db.Users.AnyAsync(u => u.Id != id && u.Username.ToLower() == uname, ct))
                    return Results.Conflict(new { message = $"Username {uname} sudah digunakan oleh akun lain." });
                user.Username = uname;
            }

            if (!string.IsNullOrWhiteSpace(req.NewPassword))
            {
                if (req.NewPassword.Length < 6)
                    return Results.BadRequest(new { message = "Kata sandi baru minimal 6 karakter." });
                user.PasswordHash = hasher.Hash(req.NewPassword);
            }

            if (user.Id == currentUser.UserId && !req.IsActive)
                return Results.BadRequest(new { message = "Anda tidak dapat menonaktifkan akun Anda sendiri." });

            if (user.OriginType == UserOriginType.InternalFirm
                && user.SystemRole != SystemRole.FirmOwner
                && req.SystemRole is SystemRole.FirmStaff or SystemRole.FirmSupervisor)
            {
                if (user.Id == currentUser.UserId && req.SystemRole != SystemRole.FirmSupervisor)
                    return Results.BadRequest(new { message = "Anda tidak dapat menurunkan level Supervisor akun Anda sendiri." });
                user.SystemRole = req.SystemRole.Value;
            }

            if (req.UpdateAvatar)
            {
                if (!AvatarValidation.TryNormalize(req.AvatarDataUrl, out var normalizedAvatar, out var avatarErr))
                    return Results.BadRequest(new { message = avatarErr });
                user.AvatarDataUrl = normalizedAvatar;
            }

            user.FullName = req.FullName.Trim();
            user.Email = email;
            user.PreferredLanguage = req.PreferredLanguage == "zh" ? "zh" : "id";
            user.IsActive = req.IsActive;

            var isSuper = user.OriginType == UserOriginType.InternalFirm
                && user.SystemRole is SystemRole.FirmOwner or SystemRole.FirmSupervisor;

            if (isSuper)
            {
                db.UserCompanyAccesses.RemoveRange(user.CompanyAccesses);
            }
            else
            {
                db.UserCompanyAccesses.RemoveRange(user.CompanyAccesses);
                var now = DateTimeOffset.UtcNow;
                foreach (var access in req.CompanyAccesses)
                {
                    if (user.OriginType == UserOriginType.ExternalClient
                        && access.CompanyRole is not (CompanyRole.ClientInput or CompanyRole.ClientViewer))
                    {
                        return Results.BadRequest(new { message = "User eksternal klien hanya dapat diberi role ClientInput atau ClientViewer." });
                    }

                    db.UserCompanyAccesses.Add(new UserCompanyAccess
                    {
                        Id = Guid.NewGuid(),
                        UserId = user.Id,
                        CompanyId = access.CompanyId,
                        CompanyRole = access.CompanyRole,
                        CreatedAt = now
                    });
                }
            }

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = null,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "USER_MASTER_UPDATED",
                EntityName = "User",
                EntityId = user.Id.ToString(),
                Summary = $"Memperbarui data master @{user.Username} ({user.FullName} - {user.Email})",
                CreatedAt = DateTimeOffset.UtcNow
            });

            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });
    }
}
