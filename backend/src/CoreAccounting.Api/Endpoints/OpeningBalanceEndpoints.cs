using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

public static class OpeningBalanceEndpoints
{
    public static void MapOpeningBalanceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/opening-balances").RequireAuthorization();

        group.MapGet("/", async (ITenantContext tenantContext, CoreAccountingDbContext db, CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            var company = await db.Companies.AsNoTracking().FirstAsync(c => c.Id == companyId, ct);

            var bsAccounts = await db.Accounts
                .Include(a => a.AccountType)
                .Where(a => !a.IsHeader && a.IsActive && a.AccountType!.ReportPosition == ReportPosition.BalanceSheet)
                .OrderBy(a => a.Code)
                .ToListAsync(ct);

            var obEntry = await db.JournalEntries
                .Include(j => j.Lines)
                .FirstOrDefaultAsync(j => j.SourceType == JournalSourceType.OpeningBalance && j.Status != JournalStatus.Rejected, ct);

            var lineByAcc = obEntry?.Lines
                .GroupBy(l => l.AccountId)
                .ToDictionary(g => g.Key, g => g.First()) ?? new Dictionary<Guid, JournalLine>();
            var rows = bsAccounts.Select(a =>
            {
                lineByAcc.TryGetValue(a.Id, out var l);
                return new OpeningBalanceRowDto(a.Id, a.Code, a.NameId, a.NameZh, a.NormalBalance, l?.Debit ?? 0m, l?.Credit ?? 0m);
            }).ToList();

            return Results.Ok(new OpeningBalanceSheetDto(
                companyId,
                company.OpeningBalanceDate,
                obEntry?.Id,
                obEntry?.JournalNumber,
                obEntry?.Status,
                rows.Sum(r => r.Debit),
                rows.Sum(r => r.Credit),
                rows));
        });

        group.MapPut("/", async (
            SaveOpeningBalanceRequest req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            var role = await JournalAccountingService.GetEffectiveCompanyRoleAsync(
                db, currentUser.UserId, currentUser.IsInternalSupervisor, companyId, ct);
            if (!JournalAccountingService.CanMutateTransactions(role)) return Results.Forbid();

            var company = await db.Companies.AsNoTracking().FirstAsync(c => c.Id == companyId, ct);

            var periodErr = await JournalAccountingService.CheckPeriodOpenAsync(db, companyId, company.OpeningBalanceDate, ct);
            if (periodErr != null) return Results.BadRequest(new { message = periodErr });

            var bsAccountIds = await db.Accounts
                .Where(a => !a.IsHeader && a.IsActive && a.AccountType!.ReportPosition == ReportPosition.BalanceSheet)
                .Select(a => a.Id)
                .ToHashSetAsync(ct);

            var nonZeroInputs = req.Lines
                .GroupBy(x => x.AccountId)
                .Select(g => new SaveJournalLineInput(
                    g.Key,
                    null,
                    "Saldo Awal / 期初余额",
                    g.Sum(x => x.Debit),
                    g.Sum(x => x.Credit),
                    null))
                .Where(x => x.Debit > 0m || x.Credit > 0m)
                .ToList();

            if (nonZeroInputs.Any(x => !bsAccountIds.Contains(x.AccountId)))
                return Results.BadRequest(new { message = "Saldo Awal hanya berlaku untuk akun Neraca yang aktif dan bukan header." });

            var entry = await db.JournalEntries
                .Include(j => j.Lines)
                .FirstOrDefaultAsync(j => j.SourceType == JournalSourceType.OpeningBalance && j.Status != JournalStatus.Rejected, ct);

            if (entry is { Status: JournalStatus.Posted } && currentUser.OriginType == UserOriginType.ExternalClient)
                return Results.Forbid();

            var isNew = entry is null;
            var entryId = entry?.Id ?? Guid.NewGuid();
            var (err, lines, totalDebit, totalCredit) = await JournalAccountingService.BuildValidatedLinesAsync(
                db, companyId, entryId, nonZeroInputs, requireBalanced: req.SubmitForPosting, ct);
            if (err != null) return Results.BadRequest(new { message = err });

            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var now = DateTimeOffset.UtcNow;
            var targetStatus = req.SubmitForPosting
                ? JournalAccountingService.ResolveSubmittedStatus(currentUser.OriginType, company.RequireClientReview)
                : JournalStatus.Draft;

            if (isNew)
            {
                var num = await JournalAccountingService.NextJournalNumberAsync(
                    db, "OB", company.OpeningBalanceDate.Year, company.OpeningBalanceDate.Month, ct, companyId);
                entry = new JournalEntry
                {
                    Id = entryId,
                    CompanyId = companyId,
                    JournalNumber = num,
                    EntryDate = company.OpeningBalanceDate,
                    Year = company.OpeningBalanceDate.Year,
                    Month = company.OpeningBalanceDate.Month,
                    ReferenceNo = "SALDO-AWAL",
                    SourceType = JournalSourceType.OpeningBalance,
                    Status = targetStatus,
                    Description = $"Saldo Awal per {company.OpeningBalanceDate:yyyy-MM-dd}",
                    TotalDebit = totalDebit,
                    TotalCredit = totalCredit,
                    CreatedByUserId = currentUser.UserId,
                    CreatedByName = currentUser.FullName,
                    CreatedByOrigin = currentUser.OriginType,
                    ReviewedByUserId = targetStatus == JournalStatus.Posted ? currentUser.UserId : null,
                    ReviewedByName = targetStatus == JournalStatus.Posted ? currentUser.FullName : null,
                    ReviewedAt = targetStatus == JournalStatus.Posted ? now : null,
                    CreatedAt = now,
                    UpdatedAt = now,
                    Lines = lines
                };
                db.JournalEntries.Add(entry);
            }
            else
            {
                db.JournalLines.RemoveRange(entry!.Lines);
                entry.EntryDate = company.OpeningBalanceDate;
                entry.Year = company.OpeningBalanceDate.Year;
                entry.Month = company.OpeningBalanceDate.Month;
                entry.Status = targetStatus;
                entry.TotalDebit = totalDebit;
                entry.TotalCredit = totalCredit;
                entry.UpdatedAt = now;
                entry.ReviewedByUserId = targetStatus == JournalStatus.Posted ? currentUser.UserId : null;
                entry.ReviewedByName = targetStatus == JournalStatus.Posted ? currentUser.FullName : null;
                entry.ReviewedAt = targetStatus == JournalStatus.Posted ? now : null;
                foreach (var l in lines) db.JournalLines.Add(l);
            }

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "OPENING_BALANCE_SAVED",
                EntityName = "JournalEntry",
                EntityId = entryId.ToString(),
                Summary = $"Simpan Saldo Awal ({entry.JournalNumber}): Rp {totalDebit:N2} [{targetStatus}]",
                CreatedAt = now
            });

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return Results.Ok(new { entry.Id, entry.JournalNumber, entry.Status, entry.TotalDebit, entry.TotalCredit });
        });

        group.MapGet("/rollover-preview", async (int targetYear, ITenantContext tenantContext, CoreAccountingDbContext db, CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            var cutoff = new DateOnly(targetYear, 1, 1);

            var accounts = await db.Accounts
                .Include(a => a.AccountType)
                .Where(a => !a.IsHeader)
                .OrderBy(a => a.Code)
                .ToListAsync(ct);

            var sums = await db.JournalLines
                .Where(l => l.JournalEntry!.Status == JournalStatus.Posted && l.JournalEntry.EntryDate < cutoff)
                .GroupBy(l => l.AccountId)
                .Select(g => new { AccountId = g.Key, Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) })
                .ToDictionaryAsync(x => x.AccountId, ct);

            // Prior-years net profit = sum of (Credit - Debit) on all IncomeStatement accounts before cutoff
            decimal priorNetProfit = 0m;
            foreach (var acc in accounts.Where(a => a.AccountType!.ReportPosition == ReportPosition.IncomeStatement))
            {
                if (sums.TryGetValue(acc.Id, out var s))
                    priorNetProfit += (s.Credit - s.Debit);
            }

            var retainedAcc = FinancialReportEngine.FindRetainedEarningsAccount(accounts);

            var rows = new List<RolloverPreviewRowDto>();
            foreach (var acc in accounts.Where(a => a.AccountType!.ReportPosition == ReportPosition.BalanceSheet))
            {
                sums.TryGetValue(acc.Id, out var s);
                decimal net = (s?.Debit ?? 0m) - (s?.Credit ?? 0m);
                var isRetained = retainedAcc != null && acc.Id == retainedAcc.Id;
                if (isRetained)
                {
                    // Retained earnings carries prior profit (positive profit = credit)
                    net -= priorNetProfit;
                }

                if (net == 0m) continue;
                rows.Add(new RolloverPreviewRowDto(
                    acc.Id, acc.Code, acc.NameId, acc.NameZh, acc.NormalBalance,
                    net > 0m ? net : 0m,
                    net < 0m ? Math.Abs(net) : 0m,
                    isRetained));
            }

            if (retainedAcc is null && priorNetProfit != 0m)
            {
                rows.Add(new RolloverPreviewRowDto(
                    Guid.Empty,
                    "312*",
                    "Laba Ditahan Akumulasi (Buat Akun 312)",
                    "累计留存收益（请先建立312科目）",
                    NormalBalance.Credit,
                    priorNetProfit < 0m ? Math.Abs(priorNetProfit) : 0m,
                    priorNetProfit > 0m ? priorNetProfit : 0m,
                    true));
            }

            return Results.Ok(new RolloverPreviewDto(
                companyId,
                targetYear,
                cutoff,
                priorNetProfit,
                retainedAcc?.Code,
                rows.Sum(r => r.EndingDebit),
                rows.Sum(r => r.EndingCredit),
                rows));
        });
    }
}
