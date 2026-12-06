using System.Text.Json;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

public static class JournalEndpoints
{
    public static void MapJournalEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/journals").RequireAuthorization();

        group.MapGet("/", async (
            int? year,
            int? month,
            JournalStatus? status,
            JournalSourceType? sourceType,
            string? search,
            int? page,
            int? pageSize,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var baseQuery = db.JournalEntries.AsQueryable();
            if (year.HasValue) baseQuery = baseQuery.Where(j => j.Year == year.Value);
            if (month.HasValue) baseQuery = baseQuery.Where(j => j.Month == month.Value);

            var allPeriodMeta = await baseQuery
                .Select(j => new { j.Status, j.TotalDebit, j.TotalCredit })
                .ToListAsync(ct);

            var filteredQuery = baseQuery.AsQueryable();
            if (status.HasValue) filteredQuery = filteredQuery.Where(j => j.Status == status.Value);
            if (sourceType.HasValue) filteredQuery = filteredQuery.Where(j => j.SourceType == sourceType.Value);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var q = search.Trim().ToLowerInvariant();
                filteredQuery = filteredQuery.Where(j =>
                    j.JournalNumber.ToLower().Contains(q) ||
                    j.ReferenceNo.ToLower().Contains(q) ||
                    j.Description.ToLower().Contains(q));
            }

            var filteredCount = await filteredQuery.CountAsync(ct);
            var safePageSize = Math.Clamp(pageSize ?? 100, 1, 500);
            var safePage = Math.Max(1, page ?? 1);
            var skip = (safePage - 1) * safePageSize;

            var items = await filteredQuery
                .Include(j => j.Lines).ThenInclude(l => l.Account)
                .Include(j => j.Lines).ThenInclude(l => l.Project)
                .OrderByDescending(j => j.EntryDate)
                .ThenByDescending(j => j.CreatedAt)
                .Skip(skip)
                .Take(safePageSize)
                .ToListAsync(ct);

            var isExternal = currentUser.OriginType == UserOriginType.ExternalClient;
            var posted = allPeriodMeta.Where(x => x.Status == JournalStatus.Posted).ToList();
            return Results.Ok(new JournalListSummaryDto(
                items.Select(x => isExternal ? JournalAccountingService.StripLineNotes(JournalAccountingService.ToDto(x)) : JournalAccountingService.ToDto(x)).ToList(),
                allPeriodMeta.Count, posted.Count,
                allPeriodMeta.Count(x => x.Status == JournalStatus.PendingReview),
                allPeriodMeta.Count(x => x.Status == JournalStatus.Draft),
                posted.Sum(x => x.TotalDebit), posted.Sum(x => x.TotalCredit),
                filteredCount, safePage, safePageSize));
        });

        group.MapGet("/{id:guid}", async (Guid id, ICurrentUserService currentUser, CoreAccountingDbContext db, CancellationToken ct) =>
        {
            var item = await db.JournalEntries
                .Include(j => j.Lines).ThenInclude(l => l.Account)
                .Include(j => j.Lines).ThenInclude(l => l.Project)
                .FirstOrDefaultAsync(j => j.Id == id, ct);

            if (item is null) return Results.NotFound();
            var dto = JournalAccountingService.ToDto(item);
            return Results.Ok(currentUser.OriginType == UserOriginType.ExternalClient
                ? JournalAccountingService.StripLineNotes(dto)
                : dto);
        });

        group.MapPost("/", async (
            SaveJournalEntryRequest req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            var role = await JournalAccountingService.GetEffectiveCompanyRoleAsync(
                db, currentUser.UserId, currentUser.IsInternalSupervisor, companyId, ct);
            if (!JournalAccountingService.CanMutateTransactions(role)) return Results.Forbid();

            var periodErr = await JournalAccountingService.CheckPeriodOpenAsync(db, companyId, req.EntryDate, ct);
            if (periodErr != null) return Results.BadRequest(new { message = periodErr });

            var company = await db.Companies.AsNoTracking().FirstAsync(c => c.Id == companyId, ct);

            var entryId = Guid.NewGuid();
            var allowOverride = currentUser.OriginType == UserOriginType.InternalFirm;
            var (err, lines, totalDebit, totalCredit) = await JournalAccountingService.BuildValidatedLinesAsync(
                db, companyId, entryId, req.Lines, requireBalanced: req.SubmitForPosting, ct, allowOverride);
            if (err != null) return Results.BadRequest(new { message = err });

            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var jnum = await JournalAccountingService.NextJournalNumberAsync(db, "JV", req.EntryDate.Year, req.EntryDate.Month, ct, companyId);
            var status = req.SubmitForPosting
                ? JournalAccountingService.ResolveSubmittedStatus(currentUser.OriginType, company.RequireClientReview)
                : JournalStatus.Draft;

            var now = DateTimeOffset.UtcNow;
            var entry = new JournalEntry
            {
                Id = entryId,
                CompanyId = companyId,
                JournalNumber = jnum,
                EntryDate = req.EntryDate,
                Year = req.EntryDate.Year,
                Month = req.EntryDate.Month,
                ReferenceNo = string.IsNullOrWhiteSpace(req.ReferenceNo) ? jnum : req.ReferenceNo.Trim(),
                SourceType = JournalSourceType.GeneralJournal,
                Status = status,
                Description = (req.Description ?? string.Empty).Trim(),
                TotalDebit = totalDebit,
                TotalCredit = totalCredit,
                CreatedByUserId = currentUser.UserId,
                CreatedByName = currentUser.FullName,
                CreatedByOrigin = currentUser.OriginType,
                ReviewedByUserId = status == JournalStatus.Posted ? currentUser.UserId : null,
                ReviewedByName = status == JournalStatus.Posted ? currentUser.FullName : null,
                ReviewedAt = status == JournalStatus.Posted ? now : null,
                CreatedAt = now,
                UpdatedAt = now,
                Lines = lines
            };

            db.JournalEntries.Add(entry);
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = $"JOURNAL_{status.ToString().ToUpperInvariant()}",
                EntityName = "JournalEntry",
                EntityId = entry.Id.ToString(),
                Summary = $"Jurnal {entry.JournalNumber} ({entry.EntryDate:yyyy-MM-dd}) Rp {entry.TotalDebit:N2} [{status}]",
                CreatedAt = now
            });
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var saved = await db.JournalEntries
                .Include(j => j.Lines).ThenInclude(l => l.Account)
                .Include(j => j.Lines).ThenInclude(l => l.Project)
                .FirstAsync(j => j.Id == entry.Id, ct);

            return Results.Created($"/api/journals/{entry.Id}", JournalAccountingService.ToDto(saved));
        });

        group.MapPut("/{id:guid}", async (
            Guid id,
            SaveJournalEntryRequest req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            var role = await JournalAccountingService.GetEffectiveCompanyRoleAsync(
                db, currentUser.UserId, currentUser.IsInternalSupervisor, companyId, ct);
            if (!JournalAccountingService.CanMutateTransactions(role)) return Results.Forbid();

            var entry = await db.JournalEntries.Include(j => j.Lines).FirstOrDefaultAsync(j => j.Id == id, ct);
            if (entry is null) return Results.NotFound();

            if (currentUser.OriginType == UserOriginType.ExternalClient && entry.Status == JournalStatus.Posted)
                return Results.Forbid();

            var sourceErr = JournalAccountingService.CheckManualJournalMutationAllowed(entry.SourceType);
            if (sourceErr != null) return Results.BadRequest(new { message = sourceErr });

            var origPeriodErr = await JournalAccountingService.CheckPeriodOpenAsync(db, entry.CompanyId, entry.EntryDate, ct);
            if (origPeriodErr != null) return Results.BadRequest(new { message = origPeriodErr });

            if (req.EntryDate != entry.EntryDate)
            {
                var newPeriodErr = await JournalAccountingService.CheckPeriodOpenAsync(db, companyId, req.EntryDate, ct);
                if (newPeriodErr != null) return Results.BadRequest(new { message = newPeriodErr });
            }

            var company = await db.Companies.AsNoTracking().FirstAsync(c => c.Id == companyId, ct);
            var allowOverride = currentUser.OriginType == UserOriginType.InternalFirm;
            var (err, lines, totalDebit, totalCredit) = await JournalAccountingService.BuildValidatedLinesAsync(
                db, companyId, entry.Id, req.Lines, requireBalanced: req.SubmitForPosting, ct, allowOverride);
            if (err != null) return Results.BadRequest(new { message = err });

            var oldSnapshot = new
            {
                entry.EntryDate,
                entry.ReferenceNo,
                entry.Description,
                Status = entry.Status.ToString(),
                entry.TotalDebit,
                entry.TotalCredit,
                LineCount = entry.Lines.Count
            };

            var status = req.SubmitForPosting
                ? JournalAccountingService.ResolveSubmittedStatus(currentUser.OriginType, company.RequireClientReview)
                : JournalStatus.Draft;

            var now = DateTimeOffset.UtcNow;
            db.JournalLines.RemoveRange(entry.Lines);
            entry.EntryDate = req.EntryDate;
            entry.Year = req.EntryDate.Year;
            entry.Month = req.EntryDate.Month;
            entry.ReferenceNo = string.IsNullOrWhiteSpace(req.ReferenceNo) ? entry.JournalNumber : req.ReferenceNo.Trim();
            entry.Description = (req.Description ?? string.Empty).Trim();
            entry.Status = status;
            entry.TotalDebit = totalDebit;
            entry.TotalCredit = totalCredit;
            entry.ReviewNote = null;
            entry.UpdatedAt = now;
            if (status == JournalStatus.Posted)
            {
                entry.ReviewedByUserId = currentUser.UserId;
                entry.ReviewedByName = currentUser.FullName;
                entry.ReviewedAt = now;
            }
            foreach (var l in lines) db.JournalLines.Add(l);

            var newSnapshot = new
            {
                entry.EntryDate,
                entry.ReferenceNo,
                entry.Description,
                Status = entry.Status.ToString(),
                entry.TotalDebit,
                entry.TotalCredit,
                LineCount = lines.Count
            };

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "JOURNAL_UPDATED",
                EntityName = "JournalEntry",
                EntityId = entry.Id.ToString(),
                Summary = $"Ubah jurnal {entry.JournalNumber}: {oldSnapshot.EntryDate:yyyy-MM-dd} Rp {oldSnapshot.TotalDebit:N2} [{oldSnapshot.Status}] -> {entry.EntryDate:yyyy-MM-dd} Rp {entry.TotalDebit:N2} [{entry.Status}]",
                DetailJson = JsonSerializer.Serialize(new { before = oldSnapshot, after = newSnapshot }),
                CreatedAt = now
            });

            await db.SaveChangesAsync(ct);
            var saved = await db.JournalEntries
                .Include(j => j.Lines).ThenInclude(l => l.Account)
                .Include(j => j.Lines).ThenInclude(l => l.Project)
                .FirstAsync(j => j.Id == entry.Id, ct);
            return Results.Ok(JournalAccountingService.ToDto(saved));
        });

        JournalReviewEndpoints.MapReviewAndDelete(group);
    }
}
