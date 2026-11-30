using System.Text.Json;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

public static class ImportEndpoints
{
    public static void MapImportEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/imports").RequireAuthorization();

        group.MapGet("/", async (CoreAccountingDbContext db, CancellationToken ct) =>
        {
            var jobs = await db.ImportJobs
                .OrderByDescending(j => j.CreatedAt)
                .Take(40)
                .ToListAsync(ct);

            return Results.Ok(jobs.Select(ToDto).ToList());
        });

        group.MapGet("/{id:guid}", async (Guid id, CoreAccountingDbContext db, CancellationToken ct) =>
        {
            var job = await db.ImportJobs.FirstOrDefaultAsync(j => j.Id == id, ct);
            return job is null ? Results.NotFound() : Results.Ok(ToDto(job));
        });

        group.MapDelete("/{id:guid}", async (
            Guid id,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            var isInternal = await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct);
            var role = isInternal
                ? CompanyRole.FirmAccountant
                : await JournalAccountingService.GetEffectiveCompanyRoleAsync(db, currentUser.UserId, currentUser.IsInternalSupervisor, companyId, ct);
            if (!isInternal && role != CompanyRole.ClientInput) return Results.Forbid();

            var job = await db.ImportJobs.FirstOrDefaultAsync(j => j.Id == id, ct);
            if (job is null) return Results.NotFound();
            if (!isInternal && job.UploadedByUserId != currentUser.UserId) return Results.Forbid();
            if (job.Status is ImportJobStatus.Queued or ImportJobStatus.Processing)
                return Results.BadRequest(new { message = "Riwayat import yang sedang diproses tidak dapat dihapus." });

            db.ImportJobs.Remove(job);
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "IMPORT_JOB_DELETED",
                EntityName = "ImportJob",
                EntityId = job.Id.ToString(),
                Summary = $"Hapus riwayat import {job.FileName} (Status: {job.Status})",
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        group.MapPost("/journals", async (
            HttpRequest httpReq,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            IJournalImportQueue queue,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            var role = await JournalAccountingService.GetEffectiveCompanyRoleAsync(
                db, currentUser.UserId, currentUser.IsInternalSupervisor, companyId, ct);
            if (!JournalAccountingService.CanMutateTransactions(role)) return Results.Forbid();

            if (!httpReq.HasFormContentType)
                return Results.BadRequest(new { message = "Unggahan wajib menggunakan multipart/form-data." });

            var form = await httpReq.ReadFormAsync(ct);
            var file = form.Files.FirstOrDefault();
            if (file is null || file.Length == 0)
                return Results.BadRequest(new { message = "Berkas Excel (.xlsx) atau CSV wajib dilampirkan." });

            if (file.Length > UploadSecurityValidator.MaxUploadBytes)
                return Results.BadRequest(new { message = "Ukuran berkas melebihi batas maksimum 5 MB." });

            await using var stream = file.OpenReadStream();
            var (bytes, readErr) = await UploadSecurityValidator.ReadBoundedAsync(stream, UploadSecurityValidator.MaxUploadBytes, ct);
            if (readErr != null || bytes is null)
                return Results.BadRequest(new { message = readErr ?? "Berkas tidak valid." });

            if (!UploadSecurityValidator.TryValidateUpload(file.FileName, bytes, allowCsv: true, out var valErr))
                return Results.BadRequest(new { message = valErr });

            var job = new ImportJob
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UploadedByUserId = currentUser.UserId,
                UploadedByName = currentUser.FullName,
                UploadedByOrigin = currentUser.OriginType,
                FileName = Path.GetFileName(file.FileName),
                Status = ImportJobStatus.Queued,
                TotalRows = 0,
                ProcessedRows = 0,
                CreatedJournalsCount = 0,
                CreatedAt = DateTimeOffset.UtcNow
            };

            db.ImportJobs.Add(job);
            await db.SaveChangesAsync(ct);

            await queue.EnqueueAsync(new ImportWorkItem(
                job.Id, companyId, currentUser.UserId, currentUser.FullName, currentUser.OriginType, job.FileName, bytes), ct);

            return Results.Accepted($"/api/imports/{job.Id}", ToDto(job));
        }).DisableAntiforgery();

        group.MapGet("/template-csv", async (string? lang, int? year, CoreAccountingDbContext db, CancellationToken ct) =>
        {
            var safeLang = UploadSecurityValidator.NormalizeTemplateLang(lang);
            var bytes = await MasterExcelImportService.BuildJournalTemplateCsvAsync(db, year ?? DateTime.UtcNow.Year, safeLang, ct);
            return Results.File(bytes, "text/csv; charset=utf-8", $"template-import-jurnal-{safeLang}.csv");
        });

        group.MapGet("/template-xlsx", async (string? lang, int? year, CoreAccountingDbContext db, CancellationToken ct) =>
        {
            var safeLang = UploadSecurityValidator.NormalizeTemplateLang(lang);
            var bytes = await MasterExcelImportService.BuildJournalTemplateXlsxAsync(db, year ?? DateTime.UtcNow.Year, safeLang, ct);
            return Results.File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"template-import-jurnal-{safeLang}.xlsx");
        });

        group.MapGet("/coa-template-xlsx", async (string? lang, CoreAccountingDbContext db, CancellationToken ct) =>
        {
            var safeLang = UploadSecurityValidator.NormalizeTemplateLang(lang);
            var bytes = await MasterExcelImportService.BuildCoaTemplateXlsxAsync(db, safeLang, ct);
            return Results.File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"template-import-coa-{safeLang}.xlsx");
        });

        group.MapPost("/coa", async (
            HttpRequest httpReq,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct))
                return Results.Forbid();

            if (!httpReq.HasFormContentType)
                return Results.BadRequest(new { message = "multipart/form-data wajib digunakan." });

            var file = (await httpReq.ReadFormAsync(ct)).Files.FirstOrDefault();
            if (file is null || file.Length == 0)
                return Results.BadRequest(new { message = "Unggah berkas Excel (.xlsx) yang valid." });

            if (file.Length > UploadSecurityValidator.MaxUploadBytes)
                return Results.BadRequest(new { message = "Ukuran berkas melebihi batas maksimum 5 MB." });

            await using var rawStream = file.OpenReadStream();
            var (bytes, readErr) = await UploadSecurityValidator.ReadBoundedAsync(rawStream, UploadSecurityValidator.MaxUploadBytes, ct);
            if (readErr != null || bytes is null)
                return Results.BadRequest(new { message = readErr ?? "Berkas tidak valid." });

            if (!UploadSecurityValidator.TryValidateUpload(file.FileName, bytes, allowCsv: false, out var valErr))
                return Results.BadRequest(new { message = valErr });

            try
            {
                using var ms = new MemoryStream(bytes, writable: false);
                var (err, res) = await MasterExcelImportService.ImportCoaXlsxAsync(db, companyId, ms, currentUser, ct);
                return err != null ? Results.BadRequest(new { message = err }) : Results.Ok(res);
            }
            catch (Exception ex) when (ex is InvalidDataException or FormatException or ArgumentException)
            {
                return Results.BadRequest(new { message = "Berkas Excel CoA rusak atau tidak sesuai format standar (.xlsx)." });
            }
        }).DisableAntiforgery();

        group.MapGet("/opening-balance-template-xlsx", async (
            string? lang, ITenantContext tenantContext, CoreAccountingDbContext db, CancellationToken ct) =>
        {
            var safeLang = UploadSecurityValidator.NormalizeTemplateLang(lang);
            var companyId = tenantContext.CompanyId!.Value;
            var company = await db.Companies.AsNoTracking().FirstAsync(c => c.Id == companyId, ct);

            var bytes = await MasterExcelImportService.BuildOpeningBalanceTemplateXlsxAsync(db, company, safeLang, ct);
            return Results.File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{company.Code}-saldo-awal-{safeLang}.xlsx");
        });

        group.MapPost("/opening-balances", async (
            HttpRequest httpReq,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            var role = await JournalAccountingService.GetEffectiveCompanyRoleAsync(
                db, currentUser.UserId, currentUser.IsInternalSupervisor, companyId, ct);
            if (!JournalAccountingService.CanMutateTransactions(role)) return Results.Forbid();

            if (currentUser.OriginType == UserOriginType.ExternalClient)
            {
                var hasPostedOpening = await db.JournalEntries
                    .AsNoTracking()
                    .AnyAsync(j => j.SourceType == JournalSourceType.OpeningBalance && j.Status == JournalStatus.Posted, ct);
                if (hasPostedOpening) return Results.Forbid();
            }

            if (!httpReq.HasFormContentType)
                return Results.BadRequest(new { message = "multipart/form-data wajib digunakan." });

            var file = (await httpReq.ReadFormAsync(ct)).Files.FirstOrDefault();
            if (file is null || file.Length == 0)
                return Results.BadRequest(new { message = "Unggah berkas Excel (.xlsx) yang valid." });

            if (file.Length > UploadSecurityValidator.MaxUploadBytes)
                return Results.BadRequest(new { message = "Ukuran berkas melebihi batas maksimum 5 MB." });

            await using var rawStream = file.OpenReadStream();
            var (bytes, readErr) = await UploadSecurityValidator.ReadBoundedAsync(rawStream, UploadSecurityValidator.MaxUploadBytes, ct);
            if (readErr != null || bytes is null)
                return Results.BadRequest(new { message = readErr ?? "Berkas tidak valid." });

            if (!UploadSecurityValidator.TryValidateUpload(file.FileName, bytes, allowCsv: false, out var valErr))
                return Results.BadRequest(new { message = valErr });

            var company = await db.Companies.AsNoTracking().FirstAsync(c => c.Id == companyId, ct);

            try
            {
                using var ms = new MemoryStream(bytes, writable: false);
                var (err, res) = await MasterExcelImportService.ImportOpeningBalanceXlsxAsync(db, company, ms, currentUser, ct);
                return err != null ? Results.BadRequest(new { message = err }) : Results.Ok(res);
            }
            catch (Exception ex) when (ex is InvalidDataException or FormatException or ArgumentException)
            {
                return Results.BadRequest(new { message = "Berkas Excel Saldo Awal rusak atau tidak sesuai format standar (.xlsx)." });
            }
        }).DisableAntiforgery();
    }

    private static ImportJobDto ToDto(ImportJob j)
    {
        IReadOnlyList<ImportRowErrorDto> errs = [];
        if (!string.IsNullOrWhiteSpace(j.ErrorJson))
        {
            try
            {
                errs = JsonSerializer.Deserialize<List<ImportRowErrorDto>>(j.ErrorJson) ?? [];
            }
            catch
            {
                errs = [];
            }
        }
        return new ImportJobDto(
            j.Id, j.CompanyId, j.UploadedByName, j.UploadedByOrigin, j.FileName,
            j.Status, j.TotalRows, j.ProcessedRows, j.CreatedJournalsCount, errs, j.CreatedAt, j.CompletedAt);
    }
}
