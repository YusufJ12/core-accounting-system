using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

public static class WorksheetEndpoints
{
    public static void MapWorksheetEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/worksheets").RequireAuthorization();

        group.MapGet("/templates", async (CoreAccountingDbContext db, CancellationToken ct) =>
        {
            var templates = await db.WorksheetTemplates
                .Include(t => t.PrimaryAccount)
                .Include(t => t.Columns).ThenInclude(c => c.ContraAccount)
                .OrderBy(t => t.Code)
                .ToListAsync(ct);

            return Results.Ok(templates.Select(ToDto).ToList());
        });

        group.MapPost("/templates", async (
            SaveWorksheetTemplateRequest req,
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
                return Results.BadRequest(new { message = "Kode dan Nama Kertas Kerja wajib diisi." });

            if (await db.WorksheetTemplates.AnyAsync(t => t.Code == code, ct))
                return Results.Conflict(new { message = $"Kode kertas kerja {code} sudah terdaftar." });

            var allAccountIds = req.Columns.Select(c => c.ContraAccountId).Append(req.PrimaryAccountId);
            var fkErr = await JournalAccountingService.ValidateActiveLeafAccountsAndProjectAsync(db, allAccountIds, null, ct);
            if (fkErr != null) return Results.BadRequest(new { message = fkErr });

            var tplId = Guid.NewGuid();
            var tpl = new WorksheetTemplate
            {
                Id = tplId,
                CompanyId = companyId,
                Code = code,
                NameId = req.NameId.Trim(),
                NameZh = string.IsNullOrWhiteSpace(req.NameZh) ? req.NameId.Trim() : req.NameZh.Trim(),
                PrimaryAccountId = req.PrimaryAccountId,
                Description = req.Description?.Trim(),
                IsActive = req.IsActive,
                CreatedAt = DateTimeOffset.UtcNow,
                Columns = req.Columns.Select((c, i) => new WorksheetColumn
                {
                    Id = Guid.NewGuid(),
                    CompanyId = companyId,
                    TemplateId = tplId,
                    ColumnOrder = i + 1,
                    HeaderId = c.HeaderId.Trim(),
                    HeaderZh = string.IsNullOrWhiteSpace(c.HeaderZh) ? c.HeaderId.Trim() : c.HeaderZh.Trim(),
                    ContraAccountId = c.ContraAccountId,
                    Direction = c.Direction
                }).ToList()
            };

            db.WorksheetTemplates.Add(tpl);
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "WORKSHEET_TEMPLATE_CREATED",
                EntityName = "WorksheetTemplate",
                EntityId = tpl.Id.ToString(),
                Summary = $"Buat template kertas kerja {tpl.Code} - {tpl.NameId}",
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(ct);

            var loaded = await db.WorksheetTemplates
                .Include(t => t.PrimaryAccount)
                .Include(t => t.Columns).ThenInclude(c => c.ContraAccount)
                .FirstAsync(t => t.Id == tplId, ct);
            return Results.Created($"/api/worksheets/templates/{tplId}", ToDto(loaded));
        });

        group.MapPut("/templates/{id:guid}", async (
            Guid id,
            SaveWorksheetTemplateRequest req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct))
                return Results.Forbid();

            if (string.IsNullOrWhiteSpace(req.NameId))
                return Results.BadRequest(new { message = "Nama Kertas Kerja wajib diisi." });

            var tpl = await db.WorksheetTemplates.Include(t => t.Columns).FirstOrDefaultAsync(t => t.Id == id, ct);
            if (tpl is null) return Results.NotFound();

            var allAccountIds = req.Columns.Select(c => c.ContraAccountId).Append(req.PrimaryAccountId);
            var fkErr = await JournalAccountingService.ValidateActiveLeafAccountsAndProjectAsync(db, allAccountIds, null, ct);
            if (fkErr != null) return Results.BadRequest(new { message = fkErr });

            db.WorksheetColumns.RemoveRange(tpl.Columns);
            tpl.NameId = req.NameId.Trim();
            tpl.NameZh = string.IsNullOrWhiteSpace(req.NameZh) ? req.NameId.Trim() : req.NameZh.Trim();
            tpl.PrimaryAccountId = req.PrimaryAccountId;
            tpl.Description = req.Description?.Trim();
            tpl.IsActive = req.IsActive;

            var ord = 1;
            foreach (var c in req.Columns)
            {
                db.WorksheetColumns.Add(new WorksheetColumn
                {
                    Id = Guid.NewGuid(),
                    CompanyId = companyId,
                    TemplateId = tpl.Id,
                    ColumnOrder = ord++,
                    HeaderId = c.HeaderId.Trim(),
                    HeaderZh = string.IsNullOrWhiteSpace(c.HeaderZh) ? c.HeaderId.Trim() : c.HeaderZh.Trim(),
                    ContraAccountId = c.ContraAccountId,
                    Direction = c.Direction
                });
            }

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "WORKSHEET_TEMPLATE_UPDATED",
                EntityName = "WorksheetTemplate",
                EntityId = tpl.Id.ToString(),
                Summary = $"Perbarui template kertas kerja {tpl.Code} - {tpl.NameId} (Aktif: {tpl.IsActive})",
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(ct);
            var loaded = await db.WorksheetTemplates
                .Include(t => t.PrimaryAccount)
                .Include(t => t.Columns).ThenInclude(c => c.ContraAccount)
                .FirstAsync(t => t.Id == tpl.Id, ct);
            return Results.Ok(ToDto(loaded));
        });

        group.MapDelete("/templates/{id:guid}", async (
            Guid id,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct))
                return Results.Forbid();

            var tpl = await db.WorksheetTemplates.Include(t => t.Columns).FirstOrDefaultAsync(t => t.Id == id, ct);
            if (tpl is null) return Results.NotFound();

            db.WorksheetTemplates.Remove(tpl);
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "WORKSHEET_TEMPLATE_DELETED",
                EntityName = "WorksheetTemplate",
                EntityId = tpl.Id.ToString(),
                Summary = $"Hapus template kertas kerja {tpl.Code} - {tpl.NameId}",
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        group.MapWorksheetSubmitEndpoints();
    }

    private static WorksheetTemplateDto ToDto(WorksheetTemplate t) =>
        new(
            t.Id,
            t.CompanyId,
            t.Code,
            t.NameId,
            t.NameZh,
            t.PrimaryAccountId,
            t.PrimaryAccount?.Code ?? string.Empty,
            t.PrimaryAccount?.NameId ?? string.Empty,
            t.PrimaryAccount?.NameZh ?? string.Empty,
            t.Description,
            t.IsActive,
            t.Columns.OrderBy(c => c.ColumnOrder).Select(c => new WorksheetColumnDto(
                c.Id,
                c.ColumnOrder,
                c.HeaderId,
                c.HeaderZh,
                c.ContraAccountId,
                c.ContraAccount?.Code ?? string.Empty,
                c.ContraAccount?.NameId ?? string.Empty,
                c.ContraAccount?.NameZh ?? string.Empty,
                c.Direction)).ToList());
}
