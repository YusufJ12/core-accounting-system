using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

public static class FirmDashboardEndpoints
{
    public static void MapFirmDashboardEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/firm-dashboard").RequireAuthorization();

        group.MapGet("/", async (
            int? year,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient)
                return Results.Forbid();

            var y = year ?? DateTime.UtcNow.Year;
            tenantContext.SetBypassRls(true);
            await db.Database.CloseConnectionAsync();

            var companiesQuery = db.Companies.Where(c => c.IsActive).Include(c => c.FiscalPeriods).AsNoTracking();
            if (!currentUser.IsInternalSupervisor)
            {
                var hasAll = await JournalAccountingService.HasAllCompaniesAccessAsync(db, currentUser.UserId, ct);
                if (!hasAll)
                {
                    var allowedIds = await db.UserCompanyAccesses
                        .Where(a => a.UserId == currentUser.UserId)
                        .Select(a => a.CompanyId)
                        .ToListAsync(ct);
                    companiesQuery = companiesQuery.Where(c => allowedIds.Contains(c.Id));
                }
            }

            var companies = await companiesQuery.OrderBy(c => c.Code).ToListAsync(ct);
            var companyIds = companies.Select(c => c.Id).ToList();

            var accCounts = await db.Accounts
                .Where(a => companyIds.Contains(a.CompanyId) && a.IsActive)
                .GroupBy(a => a.CompanyId)
                .Select(g => new { CompanyId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.CompanyId, x => x.Count, ct);

            var jvStats = await db.JournalEntries
                .Where(j => companyIds.Contains(j.CompanyId) && j.Year == y)
                .GroupBy(j => j.CompanyId)
                .Select(g => new
                {
                    CompanyId = g.Key,
                    Posted = g.Count(x => x.Status == JournalStatus.Posted),
                    Pending = g.Count(x => x.Status == JournalStatus.PendingReview),
                    Draft = g.Count(x => x.Status == JournalStatus.Draft),
                    LastDate = g.Max(x => (DateOnly?)x.EntryDate)
                })
                .ToDictionaryAsync(x => x.CompanyId, ct);

            var pnlStats = await db.JournalLines
                .Where(l =>
                    companyIds.Contains(l.CompanyId) &&
                    l.JournalEntry!.Status == JournalStatus.Posted &&
                    l.JournalEntry.Year == y &&
                    l.Account!.AccountType!.ReportPosition == ReportPosition.IncomeStatement)
                .GroupBy(l => l.CompanyId)
                .Select(g => new
                {
                    CompanyId = g.Key,
                    Revenue = g.Where(x => x.Account!.AccountType!.ReportSection == ReportSection.OperatingRevenue).Sum(x => x.Credit - x.Debit),
                    NetProfit = g.Sum(x => x.Credit - x.Debit)
                })
                .ToDictionaryAsync(x => x.CompanyId, ct);

            var rows = companies.Select(c =>
            {
                var accCnt = accCounts.GetValueOrDefault(c.Id, 0);
                jvStats.TryGetValue(c.Id, out var jv);
                pnlStats.TryGetValue(c.Id, out var pnl);

                var openP = c.FiscalPeriods.Count(p => p.Year == y && p.Status == FiscalPeriodStatus.Open);
                var lockP = c.FiscalPeriods.Count(p => p.Year == y && p.Status == FiscalPeriodStatus.Locked);
                var pending = jv?.Pending ?? 0;

                string health = accCnt == 0
                    ? "EmptyCoa"
                    : pending > 0
                    ? "NeedsReview"
                    : lockP > 0
                    ? "PeriodLocked"
                    : (jv?.Posted ?? 0) > 0
                    ? "Active"
                    : "Ready";

                return new FirmCompanyMonitorRowDto(
                    c.Id, c.Code, c.Name, c.NameZh, c.IndustryType, c.TaxRegime, c.IsPkp,
                    accCnt, jv?.Posted ?? 0, pending, jv?.Draft ?? 0, openP, lockP,
                    jv?.LastDate, pnl?.Revenue ?? 0m, pnl?.NetProfit ?? 0m, health);
            }).ToList();

            return Results.Ok(new FirmDashboardDto(
                y,
                rows.Count,
                rows.Sum(r => r.PendingReviewCount),
                rows.Count(r => r.LockedPeriodsCount > 0 || r.PostedJournalsCount > 0),
                rows.Count(r => r.AccountsCount == 0),
                rows));
        });
    }
}
