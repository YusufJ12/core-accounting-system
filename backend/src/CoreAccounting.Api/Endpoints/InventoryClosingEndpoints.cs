using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

public static class InventoryClosingEndpoints
{
    private static readonly ReportSection[] InventorySections = [ReportSection.CurrentAsset];
    private static readonly string[] InventoryTypeCodes = ["INV", "INV_RM", "INV_WIP", "INV_FG"];

    public static void MapInventoryClosingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/inventory-closings").RequireAuthorization();

        group.MapGet("/", async (
            int? year,
            int? asOfMonth,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();
            var y = year ?? DateTime.UtcNow.Year;
            var m = Math.Clamp(asOfMonth ?? 12, 1, 12);
            var cutoff = new DateOnly(y, m, DateTime.DaysInMonth(y, m));

            var invAccounts = await db.Accounts
                .Include(a => a.AccountType)
                .Where(a => !a.IsHeader && a.IsActive && InventoryTypeCodes.Contains(a.AccountType!.Code))
                .OrderBy(a => a.Code)
                .ToListAsync(ct);

            var invIds = invAccounts.Select(a => a.Id).ToHashSet();
            var bookMap = await db.JournalLines
                .Where(l => invIds.Contains(l.AccountId) && l.JournalEntry!.Status == JournalStatus.Posted && l.JournalEntry.EntryDate <= cutoff)
                .GroupBy(l => l.AccountId)
                .Select(g => new { AccountId = g.Key, Net = g.Sum(x => x.Debit - x.Credit) })
                .ToDictionaryAsync(x => x.AccountId, x => x.Net, ct);

            var invDtos = invAccounts.Select(a => new InventoryAccountBalanceDto(
                a.Id, a.Code, a.NameId, a.NameZh, a.AccountType!.Code, bookMap.GetValueOrDefault(a.Id, 0m))).ToList();

            var history = await db.InventoryClosings
                .Include(x => x.InventoryAccount)
                .Include(x => x.CogsAccount)
                .Include(x => x.JournalEntry)
                .Where(x => x.Year == y)
                .OrderByDescending(x => x.Month)
                .ThenBy(x => x.InventoryAccount!.Code)
                .Select(x => new InventoryClosingDto(
                    x.Id, x.Year, x.Month, x.ClosingDate,
                    x.InventoryAccountId, x.InventoryAccount!.Code, x.InventoryAccount.NameId, x.InventoryAccount.NameZh,
                    x.CogsAccountId, x.CogsAccount!.Code, x.CogsAccount.NameId,
                    x.OpeningBookValue, x.EndingStockValue, x.AdjustmentAmount,
                    x.JournalEntryId, x.JournalEntry != null ? x.JournalEntry.JournalNumber : null,
                    x.Notes, x.CreatedByName, x.CreatedAt, x.CogsAccount.NameZh))
                .ToListAsync(ct);

            return Results.Ok(new InventoryClosingOverviewDto(invDtos, history));
        });

        group.MapPost("/", async (
            SaveInventoryClosingRequest req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct))
                return Results.Forbid();
            if (req.EndingStockValue < 0m)
                return Results.BadRequest(new { message = "Nilai stok akhir tidak boleh negatif." });

            var closingDate = new DateOnly(req.Year, req.Month, DateTime.DaysInMonth(req.Year, req.Month));
            var pErr = await JournalAccountingService.CheckPeriodOpenAsync(db, companyId, closingDate, ct);
            if (pErr != null) return Results.BadRequest(new { message = pErr });

            var invAcc = await db.Accounts.Include(a => a.AccountType).FirstOrDefaultAsync(a => a.Id == req.InventoryAccountId && !a.IsHeader && a.IsActive, ct);
            var cogsAcc = await db.Accounts.Include(a => a.AccountType).FirstOrDefaultAsync(a => a.Id == req.CogsAccountId && !a.IsHeader && a.IsActive, ct);
            if (invAcc is null || cogsAcc is null)
                return Results.BadRequest(new { message = "Akun Persediaan atau Akun HPP tidak valid." });
            if (invAcc.Id == cogsAcc.Id)
                return Results.BadRequest(new { message = "Akun Persediaan dan Akun HPP tidak boleh sama." });

            var isValidInv = InventoryTypeCodes.Contains(invAcc.AccountType!.Code)
                || InventorySections.Contains(invAcc.AccountType.ReportSection);
            if (!isValidInv)
                return Results.BadRequest(new { message = $"Akun {invAcc.Code} bukan akun Persediaan / Aset Lancar." });

            var isValidCogs = cogsAcc.AccountType!.ReportSection is
                ReportSection.CogsPurchase or ReportSection.CogsDirect or ReportSection.CogsRawMaterial
                or ReportSection.CogsDirectLabor or ReportSection.CogsOverhead;
            if (!isValidCogs)
                return Results.BadRequest(new { message = $"Akun {cogsAcc.Code} bukan akun Harga Pokok Penjualan (HPP/COGS)." });

            var hasLaterClosing = await db.InventoryClosings.AnyAsync(
                x => x.InventoryAccountId == invAcc.Id && (x.Year > req.Year || (x.Year == req.Year && x.Month > req.Month)), ct);
            if (hasLaterClosing)
                return Results.BadRequest(new { message = $"Sudah terdapat penyesuaian persediaan setelah {req.Month:D2}/{req.Year} untuk akun {invAcc.Code}. Hapus penyesuaian bulan terbaru terlebih dahulu agar saldo HPP konsisten." });

            await using var tx = await db.Database.BeginTransactionAsync(ct);

            // Remove previous closing & its journal if re-running for the same period & inventory account
            var existing = await db.InventoryClosings
                .FirstOrDefaultAsync(x => x.Year == req.Year && x.Month == req.Month && x.InventoryAccountId == req.InventoryAccountId, ct);
            if (existing != null)
            {
                if (existing.JournalEntryId.HasValue)
                {
                    var oldJv = await db.JournalEntries.FirstOrDefaultAsync(j => j.Id == existing.JournalEntryId.Value, ct);
                    if (oldJv != null) db.JournalEntries.Remove(oldJv);
                }
                db.InventoryClosings.Remove(existing);
                await db.SaveChangesAsync(ct);
            }

            var bookValue = await db.JournalLines
                .Where(l => l.AccountId == invAcc.Id && l.JournalEntry!.Status == JournalStatus.Posted && l.JournalEntry.EntryDate <= closingDate)
                .SumAsync(l => (decimal?)(l.Debit - l.Credit), ct) ?? 0m;

            var targetEnding = Math.Round(req.EndingStockValue, 4, MidpointRounding.AwayFromZero);
            var delta = targetEnding - bookValue;
            var now = DateTimeOffset.UtcNow;
            Guid? jvId = null;

            if (delta != 0m)
            {
                var eId = Guid.NewGuid();
                var num = await JournalAccountingService.NextJournalNumberAsync(db, "INV", req.Year, req.Month, ct, companyId);
                var absDelta = Math.Abs(delta);
                var isIncrease = delta > 0m;

                db.JournalEntries.Add(new JournalEntry
                {
                    Id = eId,
                    CompanyId = companyId,
                    JournalNumber = num,
                    EntryDate = closingDate,
                    Year = req.Year,
                    Month = req.Month,
                    ReferenceNo = $"OPNAME-{req.Year}-{req.Month:D2}",
                    SourceType = JournalSourceType.InventoryClosing,
                    Status = JournalStatus.Posted,
                    Description = $"Penyesuaian Persediaan Akhir {invAcc.Code} - {invAcc.NameId} ({closingDate:yyyy-MM-dd})",
                    TotalDebit = absDelta,
                    TotalCredit = absDelta,
                    CreatedByUserId = currentUser.UserId,
                    CreatedByName = currentUser.FullName,
                    CreatedByOrigin = currentUser.OriginType,
                    ReviewedByUserId = currentUser.UserId,
                    ReviewedByName = currentUser.FullName,
                    ReviewedAt = now,
                    CreatedAt = now,
                    UpdatedAt = now,
                    Lines =
                    [
                        new JournalLine
                        {
                            Id = Guid.NewGuid(), CompanyId = companyId, JournalEntryId = eId, LineNo = 1,
                            AccountId = isIncrease ? invAcc.Id : cogsAcc.Id,
                            Description = isIncrease ? $"Kenaikan Persediaan {invAcc.Code}" : $"Penyesuaian {cogsAcc.NameId}",
                            Debit = absDelta, Credit = 0m
                        },
                        new JournalLine
                        {
                            Id = Guid.NewGuid(), CompanyId = companyId, JournalEntryId = eId, LineNo = 2,
                            AccountId = isIncrease ? cogsAcc.Id : invAcc.Id,
                            Description = isIncrease ? $"Kredit {cogsAcc.NameId}" : $"Penyesuaian Persediaan Akhir {invAcc.Code}",
                            Debit = 0m, Credit = absDelta
                        }
                    ]
                });
                jvId = eId;
            }

            var closing = new InventoryClosing
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                Year = req.Year,
                Month = req.Month,
                ClosingDate = closingDate,
                InventoryAccountId = invAcc.Id,
                CogsAccountId = cogsAcc.Id,
                OpeningBookValue = bookValue,
                EndingStockValue = targetEnding,
                AdjustmentAmount = delta,
                Notes = req.Notes?.Trim(),
                JournalEntryId = jvId,
                CreatedByUserId = currentUser.UserId,
                CreatedByName = currentUser.FullName,
                CreatedAt = now
            };
            db.InventoryClosings.Add(closing);
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "INVENTORY_CLOSING_POSTED",
                EntityName = "InventoryClosing",
                EntityId = closing.Id.ToString(),
                Summary = $"Stock Opname {invAcc.Code} {req.Month:D2}/{req.Year}: Buku Rp {bookValue:N2} -> Fisik Rp {targetEnding:N2} (Selisih Rp {delta:N2})",
                CreatedAt = now
            });
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return Results.Created($"/api/inventory-closings/{closing.Id}", new { closing.Id, closing.OpeningBookValue, closing.EndingStockValue, closing.AdjustmentAmount, closing.JournalEntryId });
        });

        group.MapDelete("/{id:guid}", async (
            Guid id,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct))
                return Results.Forbid();
            var closing = await db.InventoryClosings.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (closing is null) return Results.NotFound();

            var pErr = await JournalAccountingService.CheckPeriodOpenAsync(db, closing.CompanyId, closing.ClosingDate, ct);
            if (pErr != null) return Results.BadRequest(new { message = pErr });

            var hasLater = await db.InventoryClosings.AnyAsync(
                x => x.InventoryAccountId == closing.InventoryAccountId
                     && (x.Year > closing.Year || (x.Year == closing.Year && x.Month > closing.Month)), ct);
            if (hasLater)
                return Results.BadRequest(new { message = $"Tidak dapat menghapus penyesuaian {closing.Month:D2}/{closing.Year} karena sudah ada penyesuaian pada bulan lebih baru." });

            await using var tx = await db.Database.BeginTransactionAsync(ct);
            if (closing.JournalEntryId.HasValue)
            {
                var jv = await db.JournalEntries.FirstOrDefaultAsync(j => j.Id == closing.JournalEntryId.Value, ct);
                if (jv != null) db.JournalEntries.Remove(jv);
            }
            db.InventoryClosings.Remove(closing);
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = closing.CompanyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "INVENTORY_CLOSING_DELETED",
                EntityName = "InventoryClosing",
                EntityId = closing.Id.ToString(),
                Summary = $"Hapus penyesuaian persediaan akhir periode {closing.Month:D2}/{closing.Year} ({closing.ClosingDate:yyyy-MM-dd})",
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return Results.NoContent();
        });

        group.MapInventoryClosingMutationEndpoints();
    }
}
