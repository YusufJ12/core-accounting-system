using System.Text.Json;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

public static class TaxWorksheetEndpoints
{
    public static void MapTaxWorksheetEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/tax-worksheets").RequireAuthorization();

        group.MapGet("/", async (
            int? year,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            var role = await JournalAccountingService.GetEffectiveCompanyRoleAsync(
                db, currentUser.UserId, currentUser.IsInternalSupervisor, companyId, ct);
            if (role == CompanyRole.ClientInput) return Results.Forbid();

            var y = year ?? DateTime.UtcNow.Year;
            return Results.Ok(await CorporateTaxCalculationService.ComputeAsync(db, tenantContext, companyId, y, ct));
        });

        group.MapPut("/", async (
            int? year,
            SaveAnnualTaxWorksheetRequest req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct))
                return Results.Forbid();
            var y = year ?? DateTime.UtcNow.Year;

            var ws = await db.AnnualTaxWorksheets.FirstOrDefaultAsync(w => w.TaxYear == y, ct);
            if (ws is { IsLocked: true })
                return Results.BadRequest(new { message = $"Kertas kerja pajak tahun {y} sudah dikunci (snapshot final)." });

            var json = JsonSerializer.Serialize(req.ManualAdjustments ?? []);
            var now = DateTimeOffset.UtcNow;

            if (ws is null)
            {
                ws = new AnnualTaxWorksheet
                {
                    Id = Guid.NewGuid(),
                    CompanyId = companyId,
                    TaxYear = y,
                    ManualAdjustmentsJson = json,
                    CreditPph22 = req.CreditPph22,
                    CreditPph23 = req.CreditPph23,
                    CreditPph24 = req.CreditPph24,
                    CreditPph25 = req.CreditPph25,
                    Notes = req.Notes?.Trim(),
                    IsLocked = false,
                    UpdatedByName = currentUser.FullName,
                    UpdatedAt = now
                };
                db.AnnualTaxWorksheets.Add(ws);
            }
            else
            {
                ws.ManualAdjustmentsJson = json;
                ws.CreditPph22 = req.CreditPph22;
                ws.CreditPph23 = req.CreditPph23;
                ws.CreditPph24 = req.CreditPph24;
                ws.CreditPph25 = req.CreditPph25;
                ws.Notes = req.Notes?.Trim();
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
                Action = "TAX_WORKSHEET_UPDATED",
                EntityName = "AnnualTaxWorksheet",
                EntityId = ws.Id.ToString(),
                Summary = $"Perbarui Rekonsiliasi Fiskal & Kredit PPh Tahun {y}",
                CreatedAt = now
            });
            await db.SaveChangesAsync(ct);

            return Results.Ok(await CorporateTaxCalculationService.ComputeAsync(db, tenantContext, companyId, y, ct));
        });

        group.MapGet("/loss-carryforwards", async (
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var role = await JournalAccountingService.GetEffectiveCompanyRoleAsync(
                db, currentUser.UserId, currentUser.IsInternalSupervisor, tenantContext.CompanyId!.Value, ct);
            if (role == CompanyRole.ClientInput) return Results.Forbid();

            var list = await db.TaxLossCarryforwards
                .Include(l => l.Utilizations)
                .OrderBy(l => l.LossYear)
                .AsNoTracking()
                .ToListAsync(ct);

            return Results.Ok(list.Select(l =>
            {
                var totalUsed = l.UsedAmountPriorYears + l.Utilizations.Sum(u => u.UsedAmount);
                return new TaxLossCarryforwardDto(
                    l.Id, l.LossYear, l.ExpiresInYear, l.InitialLossAmount, totalUsed,
                    Math.Max(0m, l.InitialLossAmount - totalUsed), l.Notes);
            }).ToList());
        });

        group.MapPost("/loss-carryforwards", async (
            SaveTaxLossCarryforwardRequest req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct))
                return Results.Forbid();
            if (req.InitialLossAmount <= 0m || req.UsedAmountPriorYears < 0m)
                return Results.BadRequest(new { message = "Nilai rugi fiskal awal harus > 0." });

            var existing = await db.TaxLossCarryforwards.FirstOrDefaultAsync(l => l.LossYear == req.LossYear, ct);
            var isUpdate = existing != null;
            if (existing != null)
            {
                existing.InitialLossAmount = req.InitialLossAmount;
                existing.UsedAmountPriorYears = req.UsedAmountPriorYears;
                existing.ExpiresInYear = req.LossYear + 5;
                existing.Notes = req.Notes?.Trim();
            }
            else
            {
                existing = new TaxLossCarryforward
                {
                    Id = Guid.NewGuid(),
                    CompanyId = companyId,
                    LossYear = req.LossYear,
                    ExpiresInYear = req.LossYear + 5,
                    InitialLossAmount = req.InitialLossAmount,
                    UsedAmountPriorYears = req.UsedAmountPriorYears,
                    Notes = req.Notes?.Trim(),
                    CreatedAt = DateTimeOffset.UtcNow
                };
                db.TaxLossCarryforwards.Add(existing);
            }

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = isUpdate ? "TAX_LOSS_CF_UPDATED" : "TAX_LOSS_CF_CREATED",
                EntityName = "TaxLossCarryforward",
                EntityId = existing.Id.ToString(),
                Summary = $"Simpan kompensasi rugi fiskal tahun {existing.LossYear} (Awal Rp {existing.InitialLossAmount:N2}, Terpakai Rp {existing.UsedAmountPriorYears:N2})",
                CreatedAt = DateTimeOffset.UtcNow
            });

            await db.SaveChangesAsync(ct);
            return Results.Ok(new TaxLossCarryforwardDto(
                existing.Id, existing.LossYear, existing.ExpiresInYear, existing.InitialLossAmount,
                existing.UsedAmountPriorYears, Math.Max(0m, existing.InitialLossAmount - existing.UsedAmountPriorYears), existing.Notes));
        });

        group.MapPut("/loss-carryforwards/{id:guid}", async (
            Guid id,
            SaveTaxLossCarryforwardRequest req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct))
                return Results.Forbid();
            if (req.InitialLossAmount <= 0m || req.UsedAmountPriorYears < 0m)
                return Results.BadRequest(new { message = "Nilai rugi fiskal awal harus > 0 dan nilai terpakai tidak boleh negatif." });

            var item = await db.TaxLossCarryforwards.Include(l => l.Utilizations).FirstOrDefaultAsync(l => l.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (item.LossYear != req.LossYear && await db.TaxLossCarryforwards.AnyAsync(l => l.LossYear == req.LossYear && l.Id != id, ct))
                return Results.Conflict(new { message = $"Kompensasi rugi fiskal tahun {req.LossYear} sudah terdaftar." });

            var utilSum = item.Utilizations.Sum(u => u.UsedAmount);
            if (req.UsedAmountPriorYears + utilSum > req.InitialLossAmount)
                return Results.BadRequest(new { message = "Total rugi terpakai melebihi nilai rugi fiskal awal." });

            var before = new { item.LossYear, item.InitialLossAmount, item.UsedAmountPriorYears, item.Notes };
            item.LossYear = req.LossYear;
            item.ExpiresInYear = req.LossYear + 5;
            item.InitialLossAmount = req.InitialLossAmount;
            item.UsedAmountPriorYears = req.UsedAmountPriorYears;
            item.Notes = req.Notes?.Trim();

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "TAX_LOSS_CF_UPDATED",
                EntityName = "TaxLossCarryforward",
                EntityId = item.Id.ToString(),
                Summary = $"Perbarui kompensasi rugi fiskal tahun {item.LossYear} (Awal Rp {item.InitialLossAmount:N2})",
                DetailJson = JsonSerializer.Serialize(new { before, after = new { item.LossYear, item.InitialLossAmount, item.UsedAmountPriorYears, item.Notes } }),
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(ct);

            var totalUsed = item.UsedAmountPriorYears + utilSum;
            return Results.Ok(new TaxLossCarryforwardDto(
                item.Id, item.LossYear, item.ExpiresInYear, item.InitialLossAmount,
                totalUsed, Math.Max(0m, item.InitialLossAmount - totalUsed), item.Notes));
        });

        group.MapDelete("/loss-carryforwards/{id:guid}", async (
            Guid id,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct))
                return Results.Forbid();
            var item = await db.TaxLossCarryforwards.FirstOrDefaultAsync(l => l.Id == id, ct);
            if (item is null) return Results.NotFound();
            db.TaxLossCarryforwards.Remove(item);
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = item.CompanyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "TAX_LOSS_CF_DELETED",
                EntityName = "TaxLossCarryforward",
                EntityId = item.Id.ToString(),
                Summary = $"Hapus kompensasi rugi fiskal tahun {item.LossYear} (Rp {item.InitialLossAmount:N2})",
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });
    }
}
