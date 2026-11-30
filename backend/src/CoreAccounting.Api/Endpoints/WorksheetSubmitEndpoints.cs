using System.Text.Json;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

internal static class WorksheetSubmitEndpoints
{
    private static string NormalizeText(string? raw, int maxLength, string fallback = "")
    {
        var value = string.IsNullOrWhiteSpace(raw) ? fallback : raw;
        var flattened = string.Join(" | ", value
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        if (string.IsNullOrWhiteSpace(flattened)) flattened = fallback;
        return flattened.Length <= maxLength ? flattened : flattened[..(maxLength - 3)].TrimEnd() + "...";
    }

    public static void MapWorksheetSubmitEndpoints(this RouteGroupBuilder group)
    {
        group.MapPost("/templates/{id:guid}/submit", async (
            Guid id,
            SubmitWorksheetRequest req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            var role = await JournalAccountingService.GetEffectiveCompanyRoleAsync(
                db, currentUser.UserId, currentUser.IsInternalSupervisor, companyId, ct);
            if (!JournalAccountingService.CanMutateTransactions(role)) return Results.Forbid();

            var tpl = await db.WorksheetTemplates
                .Include(t => t.PrimaryAccount)
                .Include(t => t.Columns).ThenInclude(c => c.ContraAccount)
                .FirstOrDefaultAsync(t => t.Id == id, ct);
            if (tpl is null) return Results.NotFound();
            if (!tpl.IsActive)
                return Results.BadRequest(new { message = "Template kertas kerja sedang nonaktif." });

            var company = await db.Companies.AsNoTracking().FirstAsync(c => c.Id == companyId, ct);

            var colMap = tpl.Columns.ToDictionary(c => c.Id);
            var targetStatus = JournalAccountingService.ResolveSubmittedStatus(currentUser.OriginType, company.RequireClientReview);
            var createdIds = new List<Guid>();
            var now = DateTimeOffset.UtcNow;

            await using var tx = await db.Database.BeginTransactionAsync(ct);

            if (string.Equals(req.GroupMode, "Summary", StringComparison.OrdinalIgnoreCase))
            {
                var summaryDate = req.SummaryDate ?? req.Rows.Select(r => r.EntryDate).DefaultIfEmpty(DateOnly.FromDateTime(DateTime.Today)).Max();
                var pErr = await JournalAccountingService.CheckPeriodOpenAsync(db, companyId, summaryDate, ct);
                if (pErr != null) return Results.BadRequest(new { message = pErr });

                var contraTotals = new Dictionary<Guid, decimal>();
                foreach (var row in req.Rows)
                {
                    foreach (var cell in row.Cells.Where(c => c.Amount > 0m))
                    {
                        if (!colMap.TryGetValue(cell.ColumnId, out var col)) continue;
                        contraTotals[col.Id] = contraTotals.GetValueOrDefault(col.Id) + Math.Round(cell.Amount, 4, MidpointRounding.AwayFromZero);
                    }
                }
                if (contraTotals.Count == 0)
                    return Results.BadRequest(new { message = "Minimal satu sel nominal harus lebih besar dari 0." });

                var lineInputs = new List<SaveJournalLineInput>();
                decimal primaryDebit = 0m;
                decimal primaryCredit = 0m;
                foreach (var col in tpl.Columns.OrderBy(c => c.ColumnOrder))
                {
                    if (!contraTotals.TryGetValue(col.Id, out var amt) || amt <= 0m) continue;
                    if (col.Direction == WorksheetDirection.Outflow)
                    {
                        lineInputs.Add(new SaveJournalLineInput(col.ContraAccountId, null, col.HeaderId, amt, 0m, null));
                        primaryCredit += amt;
                    }
                    else
                    {
                        lineInputs.Add(new SaveJournalLineInput(col.ContraAccountId, null, col.HeaderId, 0m, amt, null));
                        primaryDebit += amt;
                    }
                }
                if (primaryDebit > 0m)
                    lineInputs.Insert(0, new SaveJournalLineInput(tpl.PrimaryAccountId, null, $"{tpl.PrimaryAccount?.NameId} (Masuk)", primaryDebit, 0m, null));
                if (primaryCredit > 0m)
                    lineInputs.Add(new SaveJournalLineInput(tpl.PrimaryAccountId, null, $"{tpl.PrimaryAccount?.NameId} (Keluar)", 0m, primaryCredit, null));

                var eId = Guid.NewGuid();
                var (err, lines, td, tc) = await JournalAccountingService.BuildValidatedLinesAsync(db, companyId, eId, lineInputs, true, ct);
                if (err != null) return Results.BadRequest(new { message = err });

                var num = await JournalAccountingService.NextJournalNumberAsync(db, "WS", summaryDate.Year, summaryDate.Month, ct, companyId);
                db.JournalEntries.Add(new JournalEntry
                {
                    Id = eId,
                    CompanyId = companyId,
                    JournalNumber = num,
                    EntryDate = summaryDate,
                    Year = summaryDate.Year,
                    Month = summaryDate.Month,
                    ReferenceNo = NormalizeText(req.ReferenceNo, 80, tpl.Code),
                    SourceType = JournalSourceType.CashBankWorksheet,
                    Status = targetStatus,
                    Description = NormalizeText(req.SummaryDescription, 500, tpl.NameId),
                    TotalDebit = td,
                    TotalCredit = tc,
                    CreatedByUserId = currentUser.UserId,
                    CreatedByName = currentUser.FullName,
                    CreatedByOrigin = currentUser.OriginType,
                    ReviewedByUserId = targetStatus == JournalStatus.Posted ? currentUser.UserId : null,
                    ReviewedByName = targetStatus == JournalStatus.Posted ? currentUser.FullName : null,
                    ReviewedAt = targetStatus == JournalStatus.Posted ? now : null,
                    CreatedAt = now,
                    UpdatedAt = now,
                    Lines = lines
                });
                createdIds.Add(eId);
            }
            else
            {
                foreach (var row in req.Rows)
                {
                    var nonZero = row.Cells.Where(c => c.Amount > 0m && colMap.ContainsKey(c.ColumnId)).ToList();
                    if (nonZero.Count == 0) continue;
                    var pErr = await JournalAccountingService.CheckPeriodOpenAsync(db, companyId, row.EntryDate, ct);
                    if (pErr != null)
                    {
                        await tx.RollbackAsync(ct);
                        return Results.BadRequest(new { message = pErr });
                    }

                    var lineInputs = new List<SaveJournalLineInput>();
                    decimal primaryDebit = 0m;
                    decimal primaryCredit = 0m;
                    var rowLineDesc = NormalizeText(row.Description, 300, tpl.NameId);
                    foreach (var cell in nonZero)
                    {
                        var col = colMap[cell.ColumnId];
                        var amt = Math.Round(cell.Amount, 4, MidpointRounding.AwayFromZero);
                        var note = NormalizeText(row.Description, 300, col.HeaderId);
                        if (col.Direction == WorksheetDirection.Outflow)
                        {
                            lineInputs.Add(new SaveJournalLineInput(col.ContraAccountId, row.ProjectId, note, amt, 0m, null));
                            primaryCredit += amt;
                        }
                        else
                        {
                            lineInputs.Add(new SaveJournalLineInput(col.ContraAccountId, row.ProjectId, note, 0m, amt, null));
                            primaryDebit += amt;
                        }
                    }
                    if (primaryDebit > 0m)
                        lineInputs.Insert(0, new SaveJournalLineInput(tpl.PrimaryAccountId, row.ProjectId, rowLineDesc, primaryDebit, 0m, null));
                    if (primaryCredit > 0m)
                        lineInputs.Add(new SaveJournalLineInput(tpl.PrimaryAccountId, row.ProjectId, rowLineDesc, 0m, primaryCredit, null));

                    var eId = Guid.NewGuid();
                    var (err, lines, td, tc) = await JournalAccountingService.BuildValidatedLinesAsync(db, companyId, eId, lineInputs, true, ct);
                    if (err != null)
                    {
                        await tx.RollbackAsync(ct);
                        return Results.BadRequest(new { message = err });
                    }

                    var num = await JournalAccountingService.NextJournalNumberAsync(db, "WS", row.EntryDate.Year, row.EntryDate.Month, ct, companyId);
                    db.JournalEntries.Add(new JournalEntry
                    {
                        Id = eId,
                        CompanyId = companyId,
                        JournalNumber = num,
                        EntryDate = row.EntryDate,
                        Year = row.EntryDate.Year,
                        Month = row.EntryDate.Month,
                        ReferenceNo = NormalizeText(row.ReferenceNo, 80, num),
                        SourceType = JournalSourceType.CashBankWorksheet,
                        Status = targetStatus,
                        Description = NormalizeText(row.Description, 500, tpl.NameId),
                        TotalDebit = td,
                        TotalCredit = tc,
                        CreatedByUserId = currentUser.UserId,
                        CreatedByName = currentUser.FullName,
                        CreatedByOrigin = currentUser.OriginType,
                        ReviewedByUserId = targetStatus == JournalStatus.Posted ? currentUser.UserId : null,
                        ReviewedByName = targetStatus == JournalStatus.Posted ? currentUser.FullName : null,
                        ReviewedAt = targetStatus == JournalStatus.Posted ? now : null,
                        CreatedAt = now,
                        UpdatedAt = now,
                        Lines = lines
                    });
                    createdIds.Add(eId);
                    await db.SaveChangesAsync(ct);
                }
            }

            if (createdIds.Count == 0)
            {
                await tx.RollbackAsync(ct);
                return Results.BadRequest(new { message = "Tidak ada baris transaksi valid pada kertas kerja." });
            }

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "WORKSHEET_SUBMITTED",
                EntityName = "WorksheetTemplate",
                EntityId = tpl.Id.ToString(),
                Summary = $"Submit kertas kerja {tpl.Code} ({req.GroupMode}): {createdIds.Count} jurnal dibuat",
                DetailJson = JsonSerializer.Serialize(new { templateCode = tpl.Code, groupMode = req.GroupMode, createdJournalsCount = createdIds.Count }),
                CreatedAt = now
            });
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            var created = await db.JournalEntries
                .Include(j => j.Lines).ThenInclude(l => l.Account)
                .Include(j => j.Lines).ThenInclude(l => l.Project)
                .Where(j => createdIds.Contains(j.Id))
                .ToListAsync(ct);

            return Results.Ok(new WorksheetSubmitResultDto(
                created.Count,
                created.Sum(x => x.TotalDebit),
                created.Select(JournalAccountingService.ToDto).ToList()));
        });
    }
}
