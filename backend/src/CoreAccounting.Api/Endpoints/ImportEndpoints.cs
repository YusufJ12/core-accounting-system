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

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (ext is not (".xlsx" or ".csv" or ".tsv"))
                return Results.BadRequest(new { message = "Format berkas harus .xlsx, .csv, atau .tsv." });

            using var ms = new MemoryStream();
            await file.CopyToAsync(ms, ct);
            var bytes = ms.ToArray();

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
            var bytes = await MasterExcelImportService.BuildJournalTemplateCsvAsync(db, year ?? DateTime.UtcNow.Year, lang ?? "id", ct);
            return Results.File(bytes, "text/csv; charset=utf-8", $"template-import-jurnal-{lang ?? "id"}.csv");
        });

        group.MapGet("/template-xlsx", async (string? lang, int? year, CoreAccountingDbContext db, CancellationToken ct) =>
        {
            var bytes = await MasterExcelImportService.BuildJournalTemplateXlsxAsync(db, year ?? DateTime.UtcNow.Year, lang ?? "id", ct);
            return Results.File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"template-import-jurnal-{lang ?? "id"}.xlsx");
        });

        group.MapGet("/coa-template-xlsx", async (string? lang, CoreAccountingDbContext db, CancellationToken ct) =>
        {
            var bytes = await MasterExcelImportService.BuildCoaTemplateXlsxAsync(db, lang ?? "id", ct);
            return Results.File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"template-import-coa-{lang ?? "id"}.xlsx");
        });

        group.MapPost("/coa", async (
            HttpRequest httpReq,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();
            if (!httpReq.HasFormContentType) return Results.BadRequest(new { message = "multipart/form-data wajib digunakan." });
            var file = (await httpReq.ReadFormAsync(ct)).Files.FirstOrDefault();
            if (file is null || file.Length == 0 || !file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
                return Results.BadRequest(new { message = "Unggah berkas Excel (.xlsx) yang valid." });

            using var stream = file.OpenReadStream();
            var (err, res) = await MasterExcelImportService.ImportCoaXlsxAsync(db, tenantContext.CompanyId!.Value, stream, currentUser, ct);
            return err != null ? Results.BadRequest(new { message = err }) : Results.Ok(res);
        }).DisableAntiforgery();

        group.MapGet("/opening-balance-template-xlsx", async (
            string? lang, ITenantContext tenantContext, CoreAccountingDbContext db, CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            tenantContext.SetBypassRls(true);
            await db.Database.CloseConnectionAsync();
            var company = await db.Companies.AsNoTracking().FirstAsync(c => c.Id == companyId, ct);
            tenantContext.SetCompany(companyId);
            await db.Database.CloseConnectionAsync();

            var bytes = await MasterExcelImportService.BuildOpeningBalanceTemplateXlsxAsync(db, company, lang ?? "id", ct);
            return Results.File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{company.Code}-saldo-awal-{lang ?? "id"}.xlsx");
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

            if (!httpReq.HasFormContentType) return Results.BadRequest(new { message = "multipart/form-data wajib digunakan." });
            var file = (await httpReq.ReadFormAsync(ct)).Files.FirstOrDefault();
            if (file is null || file.Length == 0 || !file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
                return Results.BadRequest(new { message = "Unggah berkas Excel (.xlsx) yang valid." });

            tenantContext.SetBypassRls(true);
            await db.Database.CloseConnectionAsync();
            var company = await db.Companies.AsNoTracking().FirstAsync(c => c.Id == companyId, ct);
            tenantContext.SetCompany(companyId);
            await db.Database.CloseConnectionAsync();

            using var stream = file.OpenReadStream();
            var (err, res) = await MasterExcelImportService.ImportOpeningBalanceXlsxAsync(db, company, stream, currentUser, ct);
            return err != null ? Results.BadRequest(new { message = err }) : Results.Ok(res);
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
