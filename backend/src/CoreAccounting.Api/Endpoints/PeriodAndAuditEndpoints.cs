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
            var targetYear = year ?? DateTime.UtcNow.Year;
            var rows = await db.FiscalPeriods
                .Where(p => p.Year == targetYear)
                .OrderBy(p => p.Month)
                .Select(p => new FiscalPeriodDto(p.Id, p.CompanyId, p.Year, p.Month, p.Status, p.LockedAt, p.LockedByUserId))
                .ToListAsync(ct);

            return Results.Ok(rows);
        });

        periods.MapGet("/annual-status", async (int? year, CoreAccountingDbContext db, CancellationToken ct) =>
        {
            var y = year ?? DateTime.UtcNow.Year;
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
            var companyId = tenantContext.CompanyId!.Value;
            var y = year ?? DateTime.UtcNow.Year;

            var pendingCount = await db.JournalEntries.CountAsync(j => j.Year == y && j.Status == JournalStatus.PendingReview, ct);
            if (pendingCount > 0)
                return Results.BadRequest(new { message = $"Masih terdapat {pendingCount} jurnal berstatus PendingReview pada tahun {y}." });

            var tax = await CorporateTaxCalculationService.ComputeAsync(db, tenantContext, companyId, y, ct);
            var ws10 = await FinancialReportEngine.BuildWorksheet10Async(db, y, 1, 12, ct);
            var pl = await FinancialStatementCalculator.BuildIncomeStatementAsync(db, y, 1, 12, null, ct);
            var bs = await FinancialStatementCalculator.BuildBalanceSheetAsync(db, y, 12, ct);

            await JournalAccountingService.EnsureYearPeriodsExistAsync(db, companyId, y, ct);
            var yearPeriods = await db.FiscalPeriods.Where(p => p.Year == y).ToListAsync(ct);
            var now = DateTimeOffset.UtcNow;
            foreach (var p in yearPeriods)
            {
                p.Status = FiscalPeriodStatus.Locked;
                p.LockedAt ??= now;
                p.LockedByUserId ??= currentUser.UserId;
            }

            var snapshot = new AnnualClosingSnapshotDto(y, now, currentUser.FullName, ws10, pl, bs, tax);
            var snapJson = JsonSerializer.Serialize(snapshot);

            var ws = await db.AnnualTaxWorksheets.FirstOrDefaultAsync(w => w.TaxYear == y, ct);
            if (ws is null)
            {
                ws = new AnnualTaxWorksheet
                {
                    Id = Guid.NewGuid(),
                    CompanyId = companyId,
                    TaxYear = y,
                    ManualAdjustmentsJson = "[]",
                    CreditPph22 = tax.CreditPph22,
                    CreditPph23 = tax.CreditPph23,
                    CreditPph24 = tax.CreditPph24,
                    CreditPph25 = tax.CreditPph25,
                    IsLocked = true,
                    SnapshotJson = snapJson,
                    UpdatedByName = currentUser.FullName,
                    UpdatedAt = now
                };
                db.AnnualTaxWorksheets.Add(ws);
            }
            else
            {
                ws.IsLocked = true;
                ws.SnapshotJson = snapJson;
                ws.UpdatedByName = currentUser.FullName;
                ws.UpdatedAt = now;
            }

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "ANNUAL_CLOSING_LOCKED",
                EntityName = "AnnualTaxWorksheet",
                EntityId = ws.Id.ToString(),
                Summary = $"Tutup buku tahunan {y} & membekukan snapshot laporan serta SPT Badan",
                CreatedAt = now
            });
            await db.SaveChangesAsync(ct);

            return Results.Ok(new AnnualClosingStatusDto(
                y, true, now, currentUser.FullName, pl.NetProfit, tax.CorporateTaxPayable, 0, yearPeriods.Count, 0));
        });

        periods.MapPost("/reopen-year", async (
            int? year,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();
            var y = year ?? DateTime.UtcNow.Year;
            var ws = await db.AnnualTaxWorksheets.FirstOrDefaultAsync(w => w.TaxYear == y, ct);
            if (ws != null)
            {
                ws.IsLocked = false;
                ws.UpdatedByName = currentUser.FullName;
                ws.UpdatedAt = DateTimeOffset.UtcNow;
                db.AuditLogs.Add(new AuditLog
                {
                    Id = Guid.NewGuid(),
                    CompanyId = tenantContext.CompanyId!.Value,
                    UserId = currentUser.UserId,
                    ActorName = currentUser.FullName,
                    ActorOrigin = currentUser.OriginType,
                    Action = "ANNUAL_CLOSING_REOPENED",
                    EntityName = "AnnualTaxWorksheet",
                    EntityId = ws.Id.ToString(),
                    Summary = $"Membuka kembali kunci tutup buku tahunan {y}",
                    CreatedAt = DateTimeOffset.UtcNow
                });
                await db.SaveChangesAsync(ct);
            }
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

            var annualLocked = await db.AnnualTaxWorksheets
                .AsNoTracking()
                .AnyAsync(w => w.TaxYear == period.Year && w.IsLocked, ct);
            if (annualLocked)
            {
                return Results.BadRequest(new
                {
                    message = $"Tahun buku {period.Year} masih dikunci Tutup Buku Tahunan (Snapshot). Buka kunci tahunan terlebih dahulu."
                });
            }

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
        audit.MapGet("/", async (int? limit, ICurrentUserService currentUser, ITenantContext tenantContext, CoreAccountingDbContext db, CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();
            var companyId = tenantContext.CompanyId;
            if (currentUser.IsInternalSupervisor)
            {
                tenantContext.SetBypassRls(true);
            }
            var take = Math.Clamp(limit ?? 50, 1, 200);
            var rows = await db.AuditLogs
                .Where(x => x.CompanyId == companyId || (currentUser.IsInternalSupervisor && x.CompanyId == null))
                .OrderByDescending(x => x.CreatedAt)
                .Take(take)
                .Select(x => new AuditLogDto(
                    x.Id, x.CompanyId, x.UserId, x.ActorName, x.ActorOrigin,
                    x.Action, x.EntityName, x.EntityId, x.Summary, x.DetailJson, x.CreatedAt))
                .ToListAsync(ct);
            return Results.Ok(rows);
        });
    }
}
