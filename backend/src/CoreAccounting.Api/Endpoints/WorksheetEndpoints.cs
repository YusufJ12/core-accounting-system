using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

public static class WorksheetEndpoints
{
    public static void MapWorksheetEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/worksheets").RequireAuthorization();

        group.MapGet("/templates", async (CoreAccountingDbContext db, CancellationToken ct) =>
        {
            var templates = await db.WorksheetTemplates
                .Include(t => t.PrimaryAccount)
                .Include(t => t.Columns).ThenInclude(c => c.ContraAccount)
                .OrderBy(t => t.Code)
                .ToListAsync(ct);

            return Results.Ok(templates.Select(ToDto).ToList());
        });

        group.MapPost("/templates", async (
            SaveWorksheetTemplateRequest req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();
            var companyId = tenantContext.CompanyId!.Value;
            var code = req.Code.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(req.NameId))
                return Results.BadRequest(new { message = "Kode dan Nama Kertas Kerja wajib diisi." });

            if (await db.WorksheetTemplates.AnyAsync(t => t.Code == code, ct))
                return Results.Conflict(new { message = $"Kode kertas kerja {code} sudah terdaftar." });

            if (!await db.Accounts.AnyAsync(a => a.Id == req.PrimaryAccountId && !a.IsHeader && a.IsActive, ct))
                return Results.BadRequest(new { message = "Akun utama Kas/Bank tidak valid." });

            var tplId = Guid.NewGuid();
            var tpl = new WorksheetTemplate
            {
                Id = tplId,
                CompanyId = companyId,
                Code = code,
                NameId = req.NameId.Trim(),
                NameZh = string.IsNullOrWhiteSpace(req.NameZh) ? req.NameId.Trim() : req.NameZh.Trim(),
                PrimaryAccountId = req.PrimaryAccountId,
                Description = req.Description?.Trim(),
                IsActive = true,
                CreatedAt = DateTimeOffset.UtcNow,
                Columns = req.Columns.Select((c, i) => new WorksheetColumn
                {
                    Id = Guid.NewGuid(),
                    CompanyId = companyId,
                    TemplateId = tplId,
                    ColumnOrder = i + 1,
                    HeaderId = c.HeaderId.Trim(),
                    HeaderZh = string.IsNullOrWhiteSpace(c.HeaderZh) ? c.HeaderId.Trim() : c.HeaderZh.Trim(),
                    ContraAccountId = c.ContraAccountId,
                    Direction = c.Direction
                }).ToList()
            };

            db.WorksheetTemplates.Add(tpl);
            await db.SaveChangesAsync(ct);

            var loaded = await db.WorksheetTemplates
                .Include(t => t.PrimaryAccount)
                .Include(t => t.Columns).ThenInclude(c => c.ContraAccount)
                .FirstAsync(t => t.Id == tplId, ct);
            return Results.Created($"/api/worksheets/templates/{tplId}", ToDto(loaded));
        });

        group.MapPut("/templates/{id:guid}", async (
            Guid id,
            SaveWorksheetTemplateRequest req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();
            var tpl = await db.WorksheetTemplates.Include(t => t.Columns).FirstOrDefaultAsync(t => t.Id == id, ct);
            if (tpl is null) return Results.NotFound();

            db.WorksheetColumns.RemoveRange(tpl.Columns);
            tpl.NameId = req.NameId.Trim();
            tpl.NameZh = string.IsNullOrWhiteSpace(req.NameZh) ? req.NameId.Trim() : req.NameZh.Trim();
            tpl.PrimaryAccountId = req.PrimaryAccountId;
            tpl.Description = req.Description?.Trim();

            var companyId = tenantContext.CompanyId!.Value;
            var ord = 1;
            foreach (var c in req.Columns)
            {
                db.WorksheetColumns.Add(new WorksheetColumn
                {
                    Id = Guid.NewGuid(),
                    CompanyId = companyId,
                    TemplateId = tpl.Id,
                    ColumnOrder = ord++,
                    HeaderId = c.HeaderId.Trim(),
                    HeaderZh = string.IsNullOrWhiteSpace(c.HeaderZh) ? c.HeaderId.Trim() : c.HeaderZh.Trim(),
                    ContraAccountId = c.ContraAccountId,
                    Direction = c.Direction
                });
            }

            await db.SaveChangesAsync(ct);
            var loaded = await db.WorksheetTemplates
                .Include(t => t.PrimaryAccount)
                .Include(t => t.Columns).ThenInclude(c => c.ContraAccount)
                .FirstAsync(t => t.Id == tpl.Id, ct);
            return Results.Ok(ToDto(loaded));
        });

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

            tenantContext.SetBypassRls(true);
            await db.Database.CloseConnectionAsync();
            var company = await db.Companies.AsNoTracking().FirstAsync(c => c.Id == companyId, ct);
            tenantContext.SetCompany(companyId);
            await db.Database.CloseConnectionAsync();

            var colMap = tpl.Columns.ToDictionary(c => c.Id);
            var targetStatus = JournalAccountingService.ResolveSubmittedStatus(currentUser.OriginType, company.RequireClientReview);
            var createdIds = new List<Guid>();
            var now = DateTimeOffset.UtcNow;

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

                var num = await JournalAccountingService.NextJournalNumberAsync(db, "WS", summaryDate.Year, summaryDate.Month, ct);
                db.JournalEntries.Add(new JournalEntry
                {
                    Id = eId,
                    CompanyId = companyId,
                    JournalNumber = num,
                    EntryDate = summaryDate,
                    Year = summaryDate.Year,
                    Month = summaryDate.Month,
                    ReferenceNo = string.IsNullOrWhiteSpace(req.ReferenceNo) ? tpl.Code : req.ReferenceNo.Trim(),
                    SourceType = JournalSourceType.CashBankWorksheet,
                    Status = targetStatus,
                    Description = string.IsNullOrWhiteSpace(req.SummaryDescription) ? tpl.NameId : req.SummaryDescription.Trim(),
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
                    if (pErr != null) return Results.BadRequest(new { message = pErr });

                    var lineInputs = new List<SaveJournalLineInput>();
                    decimal primaryDebit = 0m;
                    decimal primaryCredit = 0m;
                    foreach (var cell in nonZero)
                    {
                        var col = colMap[cell.ColumnId];
                        var amt = Math.Round(cell.Amount, 4, MidpointRounding.AwayFromZero);
                        var note = string.IsNullOrWhiteSpace(row.Description) ? col.HeaderId : row.Description.Trim();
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
                        lineInputs.Insert(0, new SaveJournalLineInput(tpl.PrimaryAccountId, row.ProjectId, row.Description, primaryDebit, 0m, null));
                    if (primaryCredit > 0m)
                        lineInputs.Add(new SaveJournalLineInput(tpl.PrimaryAccountId, row.ProjectId, row.Description, 0m, primaryCredit, null));

                    var eId = Guid.NewGuid();
                    var (err, lines, td, tc) = await JournalAccountingService.BuildValidatedLinesAsync(db, companyId, eId, lineInputs, true, ct);
                    if (err != null) return Results.BadRequest(new { message = err });

                    var num = await JournalAccountingService.NextJournalNumberAsync(db, "WS", row.EntryDate.Year, row.EntryDate.Month, ct);
                    db.JournalEntries.Add(new JournalEntry
                    {
                        Id = eId,
                        CompanyId = companyId,
                        JournalNumber = num,
                        EntryDate = row.EntryDate,
                        Year = row.EntryDate.Year,
                        Month = row.EntryDate.Month,
                        ReferenceNo = string.IsNullOrWhiteSpace(row.ReferenceNo) ? num : row.ReferenceNo.Trim(),
                        SourceType = JournalSourceType.CashBankWorksheet,
                        Status = targetStatus,
                        Description = string.IsNullOrWhiteSpace(row.Description) ? tpl.NameId : row.Description.Trim(),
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
                return Results.BadRequest(new { message = "Tidak ada baris transaksi valid pada kertas kerja." });

            await db.SaveChangesAsync(ct);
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

    private static WorksheetTemplateDto ToDto(WorksheetTemplate t) =>
        new(
            t.Id,
            t.CompanyId,
            t.Code,
            t.NameId,
            t.NameZh,
            t.PrimaryAccountId,
            t.PrimaryAccount?.Code ?? string.Empty,
            t.PrimaryAccount?.NameId ?? string.Empty,
            t.PrimaryAccount?.NameZh ?? string.Empty,
            t.Description,
            t.IsActive,
            t.Columns.OrderBy(c => c.ColumnOrder).Select(c => new WorksheetColumnDto(
                c.Id,
                c.ColumnOrder,
                c.HeaderId,
                c.HeaderZh,
                c.ContraAccountId,
                c.ContraAccount?.Code ?? string.Empty,
                c.ContraAccount?.NameId ?? string.Empty,
                c.ContraAccount?.NameZh ?? string.Empty,
                c.Direction)).ToList());
}
