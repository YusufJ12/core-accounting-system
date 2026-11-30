using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

public static class ProjectEndpoints
{
    public static void MapProjectEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/projects").RequireAuthorization();

        group.MapGet("/", async (CoreAccountingDbContext db, CancellationToken ct) =>
        {
            var list = await db.CompanyProjects
                .OrderBy(p => p.Code)
                .Select(p => new CompanyProjectDto(
                    p.Id, p.CompanyId, p.Code, p.NameId, p.NameZh, p.Category, p.IsActive))
                .ToListAsync(ct);
            return Results.Ok(list);
        });

        group.MapPost("/", async (
            CreateProjectRequest req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct))
                return Results.Forbid();
            var code = req.Code.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(req.NameId))
                return Results.BadRequest(new { message = "Kode dan Nama Proyek/Unit wajib diisi." });

            if (await db.CompanyProjects.AnyAsync(p => p.Code == code, ct))
                return Results.Conflict(new { message = $"Kode proyek {code} sudah ada." });

            var now = DateTimeOffset.UtcNow;
            var project = new CompanyProject
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                Code = code,
                NameId = req.NameId.Trim(),
                NameZh = string.IsNullOrWhiteSpace(req.NameZh) ? null : req.NameZh.Trim(),
                Category = string.IsNullOrWhiteSpace(req.Category) ? "Umum" : req.Category.Trim(),
                IsActive = true,
                CreatedAt = now
            };

            db.CompanyProjects.Add(project);
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "PROJECT_CREATED",
                EntityName = "CompanyProject",
                EntityId = project.Id.ToString(),
                Summary = $"Menambahkan proyek/unit {project.Code} - {project.NameId}",
                CreatedAt = now
            });

            await db.SaveChangesAsync(ct);

            return Results.Created($"/api/projects/{project.Id}", new CompanyProjectDto(
                project.Id, project.CompanyId, project.Code, project.NameId,
                project.NameZh, project.Category, project.IsActive));
        });

        group.MapPut("/{id:guid}", async (
            Guid id,
            UpdateProjectRequest req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct))
                return Results.Forbid();

            var project = await db.CompanyProjects.FirstOrDefaultAsync(p => p.Id == id, ct);
            if (project is null) return Results.NotFound();

            project.NameId = req.NameId.Trim();
            project.NameZh = string.IsNullOrWhiteSpace(req.NameZh) ? null : req.NameZh.Trim();
            project.Category = string.IsNullOrWhiteSpace(req.Category) ? "Umum" : req.Category.Trim();
            project.IsActive = req.IsActive;

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = tenantContext.CompanyId!.Value,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "PROJECT_UPDATED",
                EntityName = "CompanyProject",
                EntityId = project.Id.ToString(),
                Summary = $"Memperbarui proyek/unit {project.Code} - {project.NameId}",
                CreatedAt = DateTimeOffset.UtcNow
            });

            await db.SaveChangesAsync(ct);

            return Results.Ok(new CompanyProjectDto(
                project.Id, project.CompanyId, project.Code, project.NameId,
                project.NameZh, project.Category, project.IsActive));
        });

        group.MapDelete("/{id:guid}", async (
            Guid id,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct))
                return Results.Forbid();

            var project = await db.CompanyProjects.FirstOrDefaultAsync(p => p.Id == id, ct);
            if (project is null) return Results.NotFound();

            if (await db.JournalLines.AnyAsync(l => l.ProjectId == id, ct)
                || await db.FixedAssets.AnyAsync(f => f.ProjectId == id, ct))
                return Results.BadRequest(new { message = "Proyek/unit tidak dapat dihapus karena sudah dipakai pada jurnal atau aset tetap." });

            db.CompanyProjects.Remove(project);
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "PROJECT_DELETED",
                EntityName = "CompanyProject",
                EntityId = project.Id.ToString(),
                Summary = $"Hapus proyek/unit {project.Code} - {project.NameId}",
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });
    }
}
