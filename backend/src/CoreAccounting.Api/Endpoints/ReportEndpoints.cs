using System.Text.Json;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

public static class ReportEndpoints
{
    public static void MapReportEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/reports").RequireAuthorization();

        group.MapGet("/general-ledger", async (
            int? year,
            int? fromMonth,
            int? toMonth,
            Guid? accountId,
            Guid? projectId,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var y = year ?? DateTime.UtcNow.Year;
            var fm = Math.Clamp(fromMonth ?? 1, 1, 12);
            var tm = Math.Clamp(toMonth ?? 12, fm, 12);
            var includeLineNotes = currentUser.OriginType != UserOriginType.ExternalClient;
            return Results.Ok(await FinancialReportEngine.BuildGeneralLedgerAsync(db, y, fm, tm, accountId, projectId, ct, includeLineNotes));
        });

        group.MapGet("/worksheet-10col", async (
            int? year,
            int? fromMonth,
            int? toMonth,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var y = year ?? DateTime.UtcNow.Year;
            var fm = Math.Clamp(fromMonth ?? 1, 1, 12);
            var tm = Math.Clamp(toMonth ?? 12, fm, 12);
            if (fm == 1 && tm == 12)
            {
                var snap = await TryLoadFrozenSnapshotAsync(db, y, ct);
                if (snap?.Worksheet10 is not null)
                    return Results.Ok(snap.Worksheet10 with { IsFrozenSnapshot = true });
            }
            return Results.Ok(await FinancialReportEngine.BuildWorksheet10Async(db, y, fm, tm, ct));
        });

        group.MapGet("/income-statement", async (
            int? year,
            int? fromMonth,
            int? toMonth,
            Guid? projectId,
            bool? excludeOpeningBalance,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var y = year ?? DateTime.UtcNow.Year;
            var fm = Math.Clamp(fromMonth ?? 1, 1, 12);
            var tm = Math.Clamp(toMonth ?? 12, fm, 12);
            var excludeOb = excludeOpeningBalance ?? true;
            if (excludeOb && fm == 1 && tm == 12 && !projectId.HasValue)
            {
                var snap = await TryLoadFrozenSnapshotAsync(db, y, ct);
                if (snap?.IncomeStatement is not null)
                    return Results.Ok(snap.IncomeStatement with { IsFrozenSnapshot = true });
            }
            return Results.Ok(await FinancialStatementCalculator.BuildIncomeStatementAsync(db, y, fm, tm, projectId, ct, excludeOb));
        });

        group.MapGet("/income-statement-12m", async (
            int? year,
            bool? excludeOpeningBalance,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var y = year ?? DateTime.UtcNow.Year;
            var excludeOb = excludeOpeningBalance ?? true;
            return Results.Ok(await FinancialStatementCalculator.BuildIncomeStatement12MonthAsync(db, y, ct, excludeOb));
        });

        group.MapGet("/balance-sheet", async (
            int? year,
            int? asOfMonth,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var y = year ?? DateTime.UtcNow.Year;
            var m = Math.Clamp(asOfMonth ?? 12, 1, 12);
            if (m == 12)
            {
                var snap = await TryLoadFrozenSnapshotAsync(db, y, ct);
                if (snap?.BalanceSheet is not null)
                    return Results.Ok(snap.BalanceSheet with { IsFrozenSnapshot = true });
            }
            return Results.Ok(await FinancialStatementCalculator.BuildBalanceSheetAsync(db, y, m, ct));
        });
    }

    internal static async Task<AnnualClosingSnapshotDto?> TryLoadFrozenSnapshotAsync(
        CoreAccountingDbContext db,
        int year,
        CancellationToken ct)
    {
        var lockedWs = await db.AnnualTaxWorksheets
            .AsNoTracking()
            .FirstOrDefaultAsync(w => w.TaxYear == year && w.IsLocked, ct);
        if (lockedWs is null || string.IsNullOrWhiteSpace(lockedWs.SnapshotJson))
            return null;

        try
        {
            return JsonSerializer.Deserialize<AnnualClosingSnapshotDto>(lockedWs.SnapshotJson);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
