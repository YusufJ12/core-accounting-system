using System.Text.Json;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

internal static class InventoryClosingMutationEndpoints
{
    public static void MapInventoryClosingMutationEndpoints(this RouteGroupBuilder group)
    {
        group.MapPut("/{id:guid}", async (
            Guid id,
            UpdateInventoryClosingRequest req,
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

            var closing = await db.InventoryClosings
                .Include(x => x.InventoryAccount)
                .Include(x => x.CogsAccount)
                .FirstOrDefaultAsync(x => x.Id == id, ct);
            if (closing is null) return Results.NotFound();

            var pErr = await JournalAccountingService.CheckPeriodOpenAsync(db, companyId, closing.ClosingDate, ct);
            if (pErr != null) return Results.BadRequest(new { message = pErr });

            var targetEnding = Math.Round(req.EndingStockValue, 4, MidpointRounding.AwayFromZero);
            var valueChanged = targetEnding != closing.EndingStockValue;
            if (valueChanged)
            {
                var hasLater = await db.InventoryClosings.AnyAsync(
                    x => x.InventoryAccountId == closing.InventoryAccountId
                         && (x.Year > closing.Year || (x.Year == closing.Year && x.Month > closing.Month)), ct);
                if (hasLater)
                    return Results.BadRequest(new { message = $"Tidak dapat mengubah nominal penyesuaian {closing.Month:D2}/{closing.Year} karena sudah ada penyesuaian pada bulan lebih baru." });
            }

            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var now = DateTimeOffset.UtcNow;
            var prevEnding = closing.EndingStockValue;
            var prevNotes = closing.Notes;
            string? jvNumber = null;

            if (valueChanged)
            {
                if (closing.JournalEntryId.HasValue)
                {
                    var oldJv = await db.JournalEntries.FirstOrDefaultAsync(j => j.Id == closing.JournalEntryId.Value, ct);
                    if (oldJv != null) db.JournalEntries.Remove(oldJv);
                    closing.JournalEntryId = null;
                    await db.SaveChangesAsync(ct);
                }

                var invAcc = closing.InventoryAccount!;
                var cogsAcc = closing.CogsAccount!;
                var bookValue = await db.JournalLines
                    .Where(l => l.AccountId == invAcc.Id && l.JournalEntry!.Status == JournalStatus.Posted && l.JournalEntry.EntryDate <= closing.ClosingDate)
                    .SumAsync(l => (decimal?)(l.Debit - l.Credit), ct) ?? 0m;

                var delta = targetEnding - bookValue;
                closing.OpeningBookValue = bookValue;
                closing.EndingStockValue = targetEnding;
                closing.AdjustmentAmount = delta;

                if (delta != 0m)
                {
                    var eId = Guid.NewGuid();
                    var num = await JournalAccountingService.NextJournalNumberAsync(db, "INV", closing.Year, closing.Month, ct, companyId);
                    var absDelta = Math.Abs(delta);
                    var isIncrease = delta > 0m;
                    db.JournalEntries.Add(new JournalEntry
                    {
                        Id = eId,
                        CompanyId = companyId,
                        JournalNumber = num,
                        EntryDate = closing.ClosingDate,
                        Year = closing.Year,
                        Month = closing.Month,
                        ReferenceNo = $"OPNAME-{closing.Year}-{closing.Month:D2}",
                        SourceType = JournalSourceType.InventoryClosing,
                        Status = JournalStatus.Posted,
                        Description = $"Penyesuaian Persediaan Akhir {invAcc.Code} - {invAcc.NameId} ({closing.ClosingDate:yyyy-MM-dd})",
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
                    closing.JournalEntryId = eId;
                    jvNumber = num;
                }
            }
            else if (closing.JournalEntryId.HasValue)
            {
                jvNumber = await db.JournalEntries.AsNoTracking()
                    .Where(j => j.Id == closing.JournalEntryId.Value)
                    .Select(j => j.JournalNumber)
                    .FirstOrDefaultAsync(ct);
            }

            closing.Notes = string.IsNullOrWhiteSpace(req.Notes) ? null : req.Notes.Trim();

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "INVENTORY_CLOSING_UPDATED",
                EntityName = "InventoryClosing",
                EntityId = closing.Id.ToString(),
                Summary = $"Perbarui Stock Opname {closing.InventoryAccount!.Code} {closing.Month:D2}/{closing.Year}: Fisik Rp {closing.EndingStockValue:N2}",
                DetailJson = JsonSerializer.Serialize(new
                {
                    beforeEnding = prevEnding,
                    afterEnding = closing.EndingStockValue,
                    adjustmentAmount = closing.AdjustmentAmount,
                    beforeNotes = prevNotes,
                    afterNotes = closing.Notes
                }),
                CreatedAt = now
            });
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return Results.Ok(new InventoryClosingDto(
                closing.Id, closing.Year, closing.Month, closing.ClosingDate,
                closing.InventoryAccountId, closing.InventoryAccount!.Code, closing.InventoryAccount.NameId, closing.InventoryAccount.NameZh,
                closing.CogsAccountId, closing.CogsAccount!.Code, closing.CogsAccount.NameId,
                closing.OpeningBookValue, closing.EndingStockValue, closing.AdjustmentAmount,
                closing.JournalEntryId, jvNumber, closing.Notes, closing.CreatedByName, closing.CreatedAt, closing.CogsAccount.NameZh));
        });
    }
}
