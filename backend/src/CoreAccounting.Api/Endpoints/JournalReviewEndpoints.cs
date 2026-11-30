using System.Text.Json;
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
            var companyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct))
                return Results.Forbid();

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
                Id = Guid.NewGuid(), CompanyId = entry.CompanyId, UserId = currentUser.UserId,
                ActorName = currentUser.FullName, ActorOrigin = currentUser.OriginType,
                Action = "JOURNAL_APPROVED", EntityName = "JournalEntry", EntityId = entry.Id.ToString(),
                Summary = $"Konsultan menyetujui & posting jurnal {entry.JournalNumber} (Rp {entry.TotalDebit:N2})", CreatedAt = now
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
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct))
                return Results.Forbid();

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

        group.MapPost("/{id:guid}/reverse", async (
            Guid id,
            ReverseJournalRequest req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct))
                return Results.Forbid();

            var entry = await db.JournalEntries
                .Include(j => j.Lines)
                .FirstOrDefaultAsync(j => j.Id == id, ct);
            if (entry is null) return Results.NotFound();
            if (entry.Status != JournalStatus.Posted)
                return Results.BadRequest(new { message = "Hanya jurnal berstatus Posted yang dapat dibalik (reverse)." });

            var sourceErr = JournalAccountingService.CheckManualJournalMutationAllowed(entry.SourceType);
            if (sourceErr != null) return Results.BadRequest(new { message = sourceErr });

            var periodErr = await JournalAccountingService.CheckPeriodOpenAsync(db, companyId, req.ReversalDate, ct);
            if (periodErr != null) return Results.BadRequest(new { message = periodErr });

            if (entry.Lines.Count == 0 || entry.TotalDebit <= 0m || entry.TotalDebit != entry.TotalCredit)
                return Results.BadRequest(new { message = "Jurnal asal tidak valid atau tidak seimbang untuk dibalik." });

            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var now = DateTimeOffset.UtcNow;
            var revId = Guid.NewGuid();
            var revNumber = await JournalAccountingService.NextJournalNumberAsync(
                db, "REV", req.ReversalDate.Year, req.ReversalDate.Month, ct, companyId);

            var flippedLines = entry.Lines
                .OrderBy(l => l.LineNo)
                .Select((l, idx) => new JournalLine
                {
                    Id = Guid.NewGuid(),
                    CompanyId = companyId,
                    JournalEntryId = revId,
                    LineNo = idx + 1,
                    AccountId = l.AccountId,
                    ProjectId = l.ProjectId,
                    Description = l.Description,
                    Debit = l.Credit,
                    Credit = l.Debit,
                    FiscalOverrideCategory = l.FiscalOverrideCategory
                })
                .ToList();

            var reversal = new JournalEntry
            {
                Id = revId,
                CompanyId = companyId,
                JournalNumber = revNumber,
                EntryDate = req.ReversalDate,
                Year = req.ReversalDate.Year,
                Month = req.ReversalDate.Month,
                ReferenceNo = $"REV-{entry.JournalNumber}",
                SourceType = JournalSourceType.GeneralJournal,
                Status = JournalStatus.Posted,
                Description = string.IsNullOrWhiteSpace(req.Description)
                    ? $"Jurnal Pembalik {entry.JournalNumber}: {entry.Description}"
                    : req.Description.Trim(),
                TotalDebit = flippedLines.Sum(l => l.Debit),
                TotalCredit = flippedLines.Sum(l => l.Credit),
                CreatedByUserId = currentUser.UserId,
                CreatedByName = currentUser.FullName,
                CreatedByOrigin = currentUser.OriginType,
                ReviewedByUserId = currentUser.UserId,
                ReviewedByName = currentUser.FullName,
                ReviewedAt = now,
                CreatedAt = now,
                UpdatedAt = now,
                Lines = flippedLines
            };

            db.JournalEntries.Add(reversal);
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "JOURNAL_REVERSED",
                EntityName = "JournalEntry",
                EntityId = reversal.Id.ToString(),
                Summary = $"Balik jurnal {entry.JournalNumber} -> {revNumber} tanggal {req.ReversalDate:yyyy-MM-dd} (Rp {reversal.TotalDebit:N2})",
                DetailJson = JsonSerializer.Serialize(new
                {
                    originalJournalId = entry.Id,
                    originalJournalNumber = entry.JournalNumber,
                    reversalJournalId = reversal.Id,
                    reversalJournalNumber = revNumber,
                    reversalDate = req.ReversalDate,
                    amount = reversal.TotalDebit
                }),
                CreatedAt = now
            });

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var saved = await db.JournalEntries
                .Include(j => j.Lines).ThenInclude(l => l.Account)
                .Include(j => j.Lines).ThenInclude(l => l.Project)
                .FirstAsync(j => j.Id == revId, ct);
            return Results.Created($"/api/journals/{revId}", JournalAccountingService.ToDto(saved));
        });

        group.MapDelete("/{id:guid}", async (
            Guid id,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            var isInternalMutator = await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct);
            var role = isInternalMutator
                ? CompanyRole.FirmAccountant
                : await JournalAccountingService.GetEffectiveCompanyRoleAsync(db, currentUser.UserId, currentUser.IsInternalSupervisor, companyId, ct);
            if (!isInternalMutator && role != CompanyRole.ClientInput)
                return Results.Forbid();

            var entry = await db.JournalEntries.FirstOrDefaultAsync(j => j.Id == id, ct);
            if (entry is null) return Results.NotFound();

            if (!isInternalMutator && (entry.CreatedByUserId != currentUser.UserId || entry.Status is not (JournalStatus.Draft or JournalStatus.Rejected)))
                return Results.Forbid();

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
                DetailJson = JsonSerializer.Serialize(new
                {
                    journalNumber = entry.JournalNumber,
                    entryDate = entry.EntryDate,
                    status = entry.Status.ToString(),
                    totalDebit = entry.TotalDebit,
                    description = entry.Description
                }),
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });
    }
}
