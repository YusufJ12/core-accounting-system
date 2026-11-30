using System.Text.Json;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

public static class PeriodAndAuditEndpoints
{
    public static void MapPeriodAndAuditEndpoints(this IEndpointRouteBuilder app)
    {
        var periods = app.MapGroup("/api/periods").RequireAuthorization();

        periods.MapGet("/", async (int? year, ITenantContext tenantContext, CoreAccountingDbContext db, CancellationToken ct) =>
        {
            var targetYear = Math.Clamp(year ?? DateTime.UtcNow.Year, 2000, 2100);
            if (tenantContext.CompanyId.HasValue)
                await JournalAccountingService.EnsureYearPeriodsExistAsync(db, tenantContext.CompanyId.Value, targetYear, ct);

            var rows = await db.FiscalPeriods
                .Where(p => p.Year == targetYear)
                .OrderBy(p => p.Month)
                .Select(p => new FiscalPeriodDto(p.Id, p.CompanyId, p.Year, p.Month, p.Status, p.LockedAt, p.LockedByUserId))
                .ToListAsync(ct);

            return Results.Ok(rows);
        });

        periods.MapGet("/annual-status", async (int? year, ITenantContext tenantContext, CoreAccountingDbContext db, CancellationToken ct) =>
        {
            var y = Math.Clamp(year ?? DateTime.UtcNow.Year, 2000, 2100);
            if (tenantContext.CompanyId.HasValue)
                await JournalAccountingService.EnsureYearPeriodsExistAsync(db, tenantContext.CompanyId.Value, y, ct);

            var pRows = await db.FiscalPeriods.Where(p => p.Year == y).AsNoTracking().ToListAsync(ct);
            var ws = await db.AnnualTaxWorksheets.AsNoTracking().FirstOrDefaultAsync(w => w.TaxYear == y, ct);
            var pending = await db.JournalEntries.CountAsync(j => j.Year == y && j.Status == JournalStatus.PendingReview, ct);

            decimal? frozenProfit = null;
            decimal? frozenTax = null;
            DateTimeOffset? lockedAt = null;
            string? lockedBy = null;
            if (ws is { IsLocked: true } && !string.IsNullOrWhiteSpace(ws.SnapshotJson))
            {
                var snap = JsonSerializer.Deserialize<AnnualClosingSnapshotDto>(ws.SnapshotJson);
                if (snap != null)
                {
                    frozenProfit = snap.IncomeStatement.NetProfit;
                    frozenTax = snap.TaxComputation.CorporateTaxPayable;
                    lockedAt = snap.ClosedAt;
                    lockedBy = snap.ClosedByName;
                }
            }

            return Results.Ok(new AnnualClosingStatusDto(
                y,
                ws?.IsLocked ?? false,
                lockedAt ?? ws?.UpdatedAt,
                lockedBy ?? ws?.UpdatedByName,
                frozenProfit,
                frozenTax,
                pRows.Count(p => p.Status == FiscalPeriodStatus.Open),
                pRows.Count(p => p.Status == FiscalPeriodStatus.Locked),
                pending));
        });

        periods.MapPost("/close-year", async (
            int? year,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();
            var y = Math.Clamp(year ?? DateTime.UtcNow.Year, 2000, 2100);
            var (err, result) = await AnnualClosingService.CloseYearAsync(db, tenantContext, currentUser, tenantContext.CompanyId!.Value, y, ct);
            return err != null ? Results.BadRequest(new { message = err }) : Results.Ok(result);
        });

        periods.MapPost("/reopen-year", async (
            int? year,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();
            var y = Math.Clamp(year ?? DateTime.UtcNow.Year, 2000, 2100);
            await AnnualClosingService.ReopenYearAsync(db, currentUser, tenantContext.CompanyId!.Value, y, ct);
            return Results.Ok(new { year = y, isLocked = false });
        });

        periods.MapPost("/{periodId:guid}/lock", async (
            Guid periodId,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();
            var period = await db.FiscalPeriods.FirstOrDefaultAsync(p => p.Id == periodId, ct);
            if (period is null) return Results.NotFound();
            if (period.Status == FiscalPeriodStatus.Locked)
                return Results.Ok(new FiscalPeriodDto(period.Id, period.CompanyId, period.Year, period.Month, period.Status, period.LockedAt, period.LockedByUserId));

            var now = DateTimeOffset.UtcNow;
            period.Status = FiscalPeriodStatus.Locked;
            period.LockedAt = now;
            period.LockedByUserId = currentUser.UserId;
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(), CompanyId = period.CompanyId, UserId = currentUser.UserId,
                ActorName = currentUser.FullName, ActorOrigin = currentUser.OriginType,
                Action = "PERIOD_LOCKED", EntityName = "FiscalPeriod", EntityId = period.Id.ToString(),
                Summary = $"Tutup buku periode {period.Month:00}/{period.Year}", CreatedAt = now
            });
            await db.SaveChangesAsync(ct);
            return Results.Ok(new FiscalPeriodDto(period.Id, period.CompanyId, period.Year, period.Month, period.Status, period.LockedAt, period.LockedByUserId));
        });

        periods.MapPost("/{periodId:guid}/unlock", async (
            Guid periodId,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();
            var period = await db.FiscalPeriods.FirstOrDefaultAsync(p => p.Id == periodId, ct);
            if (period is null) return Results.NotFound();

            var annualLocked = await db.AnnualTaxWorksheets.AsNoTracking().AnyAsync(w => w.TaxYear == period.Year && w.IsLocked, ct);
            if (annualLocked)
                return Results.BadRequest(new { message = $"Tahun buku {period.Year} masih dikunci Tutup Buku Tahunan (Snapshot). Buka kunci tahunan terlebih dahulu." });

            period.Status = FiscalPeriodStatus.Open;
            period.LockedAt = null;
            period.LockedByUserId = null;
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(), CompanyId = period.CompanyId, UserId = currentUser.UserId,
                ActorName = currentUser.FullName, ActorOrigin = currentUser.OriginType,
                Action = "PERIOD_UNLOCKED", EntityName = "FiscalPeriod", EntityId = period.Id.ToString(),
                Summary = $"Buka kunci periode {period.Month:00}/{period.Year}", CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(ct);
            return Results.Ok(new FiscalPeriodDto(period.Id, period.CompanyId, period.Year, period.Month, period.Status, period.LockedAt, period.LockedByUserId));
        });

        var audit = app.MapGroup("/api/audit-logs").RequireAuthorization();
        audit.MapGet("/", async (
            int? limit,
            DateOnly? fromDate,
            DateOnly? toDate,
            string? action,
            string? search,
            int? tzOffsetMinutes,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();
            var rows = await QueryAuditLogsAsync(
                db, currentUser, tenantContext, fromDate, toDate, action, search, tzOffsetMinutes,
                page: 1, pageSize: Math.Clamp(limit ?? 50, 1, 200), ct);
            return Results.Ok(rows.Items);
        });

        audit.MapGet("/paged", async (
            int? page,
            int? pageSize,
            DateOnly? fromDate,
            DateOnly? toDate,
            string? action,
            string? search,
            int? tzOffsetMinutes,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();
            var p = Math.Max(1, page ?? 1);
            var ps = Math.Clamp(pageSize ?? 50, 10, 200);
            var res = await QueryAuditLogsAsync(
                db, currentUser, tenantContext, fromDate, toDate, action, search, tzOffsetMinutes, p, ps, ct);
            return Results.Ok(res);
        });
    }

    internal static async Task<AuditLogPageDto> QueryAuditLogsAsync(
        CoreAccountingDbContext db,
        ICurrentUserService currentUser,
        ITenantContext tenantContext,
        DateOnly? fromDate,
        DateOnly? toDate,
        string? action,
        string? search,
        int? tzOffsetMinutes,
        int page,
        int pageSize,
        CancellationToken ct,
        bool includeActions = true)
    {
        var companyId = tenantContext.CompanyId;
        var bypassed = false;
        if (currentUser.IsInternalSupervisor)
        {
            tenantContext.SetBypassRls(true);
            await db.Database.CloseConnectionAsync();
            bypassed = true;
        }
        try
        {
            var baseQuery = db.AuditLogs
                .AsNoTracking()
                .Where(x => x.CompanyId == companyId || (currentUser.IsInternalSupervisor && x.CompanyId == null));

            var actions = includeActions
                ? await baseQuery.Select(x => x.Action).Distinct().OrderBy(x => x).ToListAsync(ct)
                : [];

            var offset = TimeSpan.FromMinutes(Math.Clamp(tzOffsetMinutes ?? 0, -720, 840));
            var query = baseQuery;
            if (fromDate.HasValue)
            {
                var startUtc = new DateTimeOffset(fromDate.Value.ToDateTime(TimeOnly.MinValue), offset).ToUniversalTime();
                query = query.Where(x => x.CreatedAt >= startUtc);
            }
            if (toDate.HasValue)
            {
                var endUtc = new DateTimeOffset(toDate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue), offset).ToUniversalTime();
                query = query.Where(x => x.CreatedAt < endUtc);
            }
            if (!string.IsNullOrWhiteSpace(action))
            {
                var act = action.Trim();
                query = query.Where(x => x.Action == act);
            }
            if (!string.IsNullOrWhiteSpace(search))
            {
                var sq = search.Trim().ToLowerInvariant();
                query = query.Where(x =>
                    x.ActorName.ToLower().Contains(sq)
                    || x.Action.ToLower().Contains(sq)
                    || x.EntityName.ToLower().Contains(sq)
                    || x.Summary.ToLower().Contains(sq)
                    || (x.EntityId != null && x.EntityId.ToLower().Contains(sq)));
            }

            var totalCount = await query.CountAsync(ct);
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new AuditLogDto(
                    x.Id, x.CompanyId, x.UserId, x.ActorName, x.ActorOrigin,
                    x.Action, x.EntityName, x.EntityId, x.Summary, x.DetailJson, x.CreatedAt))
                .ToListAsync(ct);

            return new AuditLogPageDto(items, totalCount, page, pageSize, actions);
        }
        finally
        {
            if (bypassed)
            {
                tenantContext.SetBypassRls(false);
                await db.Database.CloseConnectionAsync();
            }
        }
    }
}
