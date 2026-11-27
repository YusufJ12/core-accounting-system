using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;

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
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var y = year ?? DateTime.UtcNow.Year;
            var fm = Math.Clamp(fromMonth ?? 1, 1, 12);
            var tm = Math.Clamp(toMonth ?? 12, fm, 12);
            return Results.Ok(await FinancialReportEngine.BuildGeneralLedgerAsync(db, y, fm, tm, accountId, projectId, ct));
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
            return Results.Ok(await FinancialReportEngine.BuildWorksheet10Async(db, y, fm, tm, ct));
        });

        group.MapGet("/income-statement", async (
            int? year,
            int? fromMonth,
            int? toMonth,
            Guid? projectId,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var y = year ?? DateTime.UtcNow.Year;
            var fm = Math.Clamp(fromMonth ?? 1, 1, 12);
            var tm = Math.Clamp(toMonth ?? 12, fm, 12);
            return Results.Ok(await FinancialStatementCalculator.BuildIncomeStatementAsync(db, y, fm, tm, projectId, ct));
        });

        group.MapGet("/income-statement-12m", async (
            int? year,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var y = year ?? DateTime.UtcNow.Year;
            return Results.Ok(await FinancialStatementCalculator.BuildIncomeStatement12MonthAsync(db, y, ct));
        });

        group.MapGet("/balance-sheet", async (
            int? year,
            int? asOfMonth,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var y = year ?? DateTime.UtcNow.Year;
            var m = Math.Clamp(asOfMonth ?? 12, 1, 12);
            return Results.Ok(await FinancialStatementCalculator.BuildBalanceSheetAsync(db, y, m, ct));
        });
    }
}
