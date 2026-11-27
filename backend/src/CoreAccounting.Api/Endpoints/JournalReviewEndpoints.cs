using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

internal static class JournalReviewEndpoints
{
    public static void MapReviewAndDelete(RouteGroupBuilder group)
    {
        group.MapPost("/{id:guid}/approve", async (
            Guid id,
            ReviewJournalRequest? req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();

            var entry = await db.JournalEntries.Include(j => j.Lines).FirstOrDefaultAsync(j => j.Id == id, ct);
            if (entry is null) return Results.NotFound();
            if (entry.Status != JournalStatus.PendingReview && entry.Status != JournalStatus.Draft)
                return Results.BadRequest(new { message = "Hanya jurnal berstatus PendingReview atau Draft yang dapat disetujui." });

            var periodErr = await JournalAccountingService.CheckPeriodOpenAsync(db, tenantContext.CompanyId!.Value, entry.EntryDate, ct);
            if (periodErr != null) return Results.BadRequest(new { message = periodErr });
            if (entry.TotalDebit <= 0m || entry.TotalDebit != entry.TotalCredit)
                return Results.BadRequest(new { message = "Jurnal tidak seimbang untuk diposting." });

            var now = DateTimeOffset.UtcNow;
            entry.Status = JournalStatus.Posted;
            entry.ReviewedByUserId = currentUser.UserId;
            entry.ReviewedByName = currentUser.FullName;
            entry.ReviewedAt = now;
            entry.ReviewNote = req?.ReviewNote?.Trim();
            entry.UpdatedAt = now;

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = entry.CompanyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "JOURNAL_APPROVED",
                EntityName = "JournalEntry",
                EntityId = entry.Id.ToString(),
                Summary = $"Konsultan menyetujui & posting jurnal {entry.JournalNumber} (Rp {entry.TotalDebit:N2})",
                CreatedAt = now
            });
            await db.SaveChangesAsync(ct);

            var saved = await db.JournalEntries
                .Include(j => j.Lines).ThenInclude(l => l.Account)
                .Include(j => j.Lines).ThenInclude(l => l.Project)
                .FirstAsync(j => j.Id == entry.Id, ct);
            return Results.Ok(JournalAccountingService.ToDto(saved));
        });

        group.MapPost("/{id:guid}/reject", async (
            Guid id,
            ReviewJournalRequest req,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();

            var entry = await db.JournalEntries.FirstOrDefaultAsync(j => j.Id == id, ct);
            if (entry is null) return Results.NotFound();
            if (entry.Status != JournalStatus.PendingReview)
                return Results.BadRequest(new { message = "Hanya jurnal berstatus PendingReview yang dapat ditolak." });

            var now = DateTimeOffset.UtcNow;
            entry.Status = JournalStatus.Rejected;
            entry.ReviewedByUserId = currentUser.UserId;
            entry.ReviewedByName = currentUser.FullName;
            entry.ReviewedAt = now;
            entry.ReviewNote = string.IsNullOrWhiteSpace(req.ReviewNote) ? "Perlu revisi oleh admin klien." : req.ReviewNote.Trim();
            entry.UpdatedAt = now;

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = entry.CompanyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "JOURNAL_REJECTED",
                EntityName = "JournalEntry",
                EntityId = entry.Id.ToString(),
                Summary = $"Konsultan menolak jurnal {entry.JournalNumber}: {entry.ReviewNote}",
                CreatedAt = now
            });
            await db.SaveChangesAsync(ct);

            var saved = await db.JournalEntries
                .Include(j => j.Lines).ThenInclude(l => l.Account)
                .Include(j => j.Lines).ThenInclude(l => l.Project)
                .FirstAsync(j => j.Id == entry.Id, ct);
            return Results.Ok(JournalAccountingService.ToDto(saved));
        });

        group.MapDelete("/{id:guid}", async (Guid id, ICurrentUserService currentUser, CoreAccountingDbContext db, CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();
            var entry = await db.JournalEntries.FirstOrDefaultAsync(j => j.Id == id, ct);
            if (entry is null) return Results.NotFound();

            var sourceErr = JournalAccountingService.CheckManualJournalMutationAllowed(entry.SourceType);
            if (sourceErr != null) return Results.BadRequest(new { message = sourceErr });

            var periodErr = await JournalAccountingService.CheckPeriodOpenAsync(db, entry.CompanyId, entry.EntryDate, ct);
            if (periodErr != null) return Results.BadRequest(new { message = periodErr });

            db.JournalEntries.Remove(entry);
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = entry.CompanyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "JOURNAL_DELETED",
                EntityName = "JournalEntry",
                EntityId = entry.Id.ToString(),
                Summary = $"Hapus jurnal {entry.JournalNumber} (Rp {entry.TotalDebit:N2})",
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });
    }
}
