using System.Text.Json;
using System.Threading.Channels;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CoreAccounting.Infrastructure.Services;

public sealed class JournalImportQueue : IJournalImportQueue
{
    private readonly Channel<ImportWorkItem> _channel = Channel.CreateBounded<ImportWorkItem>(new BoundedChannelOptions(100) { FullMode = BoundedChannelFullMode.Wait });
    public ValueTask EnqueueAsync(ImportWorkItem item, CancellationToken ct = default) => _channel.Writer.WriteAsync(item, ct);
    public ValueTask<ImportWorkItem> DequeueAsync(CancellationToken ct = default) => _channel.Reader.ReadAsync(ct);
}

public sealed class JournalImportBackgroundWorker(
    IJournalImportQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<JournalImportBackgroundWorker> logger) : BackgroundService
{
    private readonly DateTimeOffset _bootTime = DateTimeOffset.UtcNow;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RecoverStaleJobsOnStartupAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            ImportWorkItem item;
            try
            {
                item = await queue.DequeueAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            try
            {
                await ProcessItemAsync(item, stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Bulk journal import failed unexpectedly for job {JobId}", item.JobId);
            }
        }
    }

    private async Task RecoverStaleJobsOnStartupAsync(CancellationToken ct)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
            var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
            tenantContext.SetBypassRls(true);
            await db.Database.CloseConnectionAsync();

            var cutoff = _bootTime.AddSeconds(-5);
            var stale = await db.ImportJobs
                .Where(j => (j.Status == ImportJobStatus.Queued || j.Status == ImportJobStatus.Processing) && j.CreatedAt < cutoff)
                .ToListAsync(ct);

            if (stale.Count == 0) return;

            var errJson = JsonSerializer.Serialize(new[]
            {
                new ImportRowErrorDto(0, "Proses import terhenti karena restart server. Silakan unggah ulang berkas.")
            });
            var now = DateTimeOffset.UtcNow;
            foreach (var job in stale)
            {
                job.Status = ImportJobStatus.Failed;
                job.ErrorJson = errJson;
                job.CompletedAt = now;
            }

            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to sweep stale import jobs on startup.");
        }
    }

    private async Task ProcessItemAsync(ImportWorkItem item, CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();

        tenantContext.SetCompany(item.CompanyId);
        await db.Database.CloseConnectionAsync();

        var job = await db.ImportJobs.FirstOrDefaultAsync(j => j.Id == item.JobId, ct);
        if (job is null) return;

        var errors = new List<ImportRowErrorDto>();
        try
        {
            job.Status = ImportJobStatus.Processing;
            await db.SaveChangesAsync(ct);

            var rows = JournalImportFileParser.ParseRows(item.FileName, item.Content);
            job.TotalRows = rows.Count;
            if (rows.Count == 0)
            {
                errors.Add(new ImportRowErrorDto(1, "Berkas tidak memiliki baris data transaksi."));
                job.Status = ImportJobStatus.Failed;
                job.ErrorJson = JsonSerializer.Serialize(errors);
                job.CompletedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync(ct);
                return;
            }

            var company = await db.Companies.AsNoTracking().FirstAsync(c => c.Id == item.CompanyId, ct);
            var accountList = await db.Accounts.AsNoTracking().ToListAsync(ct);
            var accountsByCode = accountList.ToDictionary(a => a.Code.ToUpperInvariant(), a => a);
            var accountsById = accountList.ToDictionary(a => a.Id, a => a);

            var projectList = await db.CompanyProjects.AsNoTracking().ToListAsync(ct);
            var projectsByCode = projectList.ToDictionary(p => p.Code.ToUpperInvariant(), p => p);
            var activeProjectIds = projectList.Where(p => p.IsActive).Select(p => p.Id).ToHashSet();

            var periodErrCache = new Dictionary<(int Year, int Month), string?>();

            foreach (var r in rows.Where(r => r.ParseError != null))
                errors.Add(new ImportRowErrorDto(r.RowNumber, r.ParseError!));

            var validRows = rows.Where(r => r.ParseError == null).ToList();
            var groups = validRows.GroupBy(r => new { Date = r.EntryDate!.Value, Ref = r.ReferenceNo }).ToList();
            var targetStatus = JournalAccountingService.ResolveSubmittedStatus(item.UserOrigin, company.RequireClientReview);
            var processed = rows.Count(r => r.ParseError != null);
            var createdCount = 0;

            foreach (var grp in groups)
            {
                var ymKey = (grp.Key.Date.Year, grp.Key.Date.Month);
                if (!periodErrCache.TryGetValue(ymKey, out var periodError))
                {
                    periodError = await JournalAccountingService.CheckPeriodOpenAsync(db, item.CompanyId, grp.Key.Date, ct);
                    periodErrCache[ymKey] = periodError;
                }

                if (periodError != null)
                {
                    foreach (var r in grp) errors.Add(new ImportRowErrorDto(r.RowNumber, periodError));
                    processed += grp.Count();
                    continue;
                }

                var lineInputs = new List<SaveJournalLineInput>();
                var groupHasError = false;
                foreach (var r in grp)
                {
                    if (!accountsByCode.TryGetValue(r.AccountCode.ToUpperInvariant(), out var acc))
                    {
                        errors.Add(new ImportRowErrorDto(r.RowNumber, $"Kode akun '{r.AccountCode}' tidak ditemukan."));
                        groupHasError = true;
                        continue;
                    }

                    Guid? projId = null;
                    if (!string.IsNullOrWhiteSpace(r.ProjectCode))
                    {
                        if (!projectsByCode.TryGetValue(r.ProjectCode.ToUpperInvariant(), out var proj) || !proj.IsActive)
                        {
                            errors.Add(new ImportRowErrorDto(r.RowNumber, $"Kode proyek '{r.ProjectCode}' tidak ditemukan atau nonaktif."));
                            groupHasError = true;
                            continue;
                        }
                        projId = proj.Id;
                    }
                    lineInputs.Add(new SaveJournalLineInput(acc.Id, projId, r.Description, r.Debit, r.Credit, null));
                }

                if (!groupHasError)
                {
                    var entryId = Guid.NewGuid();
                    var (valErr, lines, td, tc) = await JournalAccountingService.BuildValidatedLinesAsync(
                        db, item.CompanyId, entryId, lineInputs, requireBalanced: true, ct,
                        allowFiscalOverride: false,
                        preloadedAccounts: accountsById,
                        preloadedActiveProjectIds: activeProjectIds);

                    if (valErr != null)
                    {
                        errors.Add(new ImportRowErrorDto(grp.First().RowNumber, $"Ref '{grp.Key.Ref}': {valErr}"));
                    }
                    else
                    {
                        await using var tx = await db.Database.BeginTransactionAsync(ct);
                        var jnum = await JournalAccountingService.NextJournalNumberAsync(
                            db, "IMP", grp.Key.Date.Year, grp.Key.Date.Month, ct, item.CompanyId);
                        var now = DateTimeOffset.UtcNow;
                        db.JournalEntries.Add(new JournalEntry
                        {
                            Id = entryId,
                            CompanyId = item.CompanyId,
                            JournalNumber = jnum,
                            EntryDate = grp.Key.Date,
                            Year = grp.Key.Date.Year,
                            Month = grp.Key.Date.Month,
                            ReferenceNo = grp.Key.Ref,
                            SourceType = JournalSourceType.BulkImport,
                            Status = targetStatus,
                            Description = grp.First().Description,
                            TotalDebit = td,
                            TotalCredit = tc,
                            CreatedByUserId = item.UserId,
                            CreatedByName = item.UserName,
                            CreatedByOrigin = item.UserOrigin,
                            ReviewedByUserId = targetStatus == JournalStatus.Posted ? item.UserId : null,
                            ReviewedByName = targetStatus == JournalStatus.Posted ? item.UserName : null,
                            ReviewedAt = targetStatus == JournalStatus.Posted ? now : null,
                            CreatedAt = now,
                            UpdatedAt = now,
                            Lines = lines
                        });
                        createdCount++;
                        await db.SaveChangesAsync(ct);
                        await tx.CommitAsync(ct);
                    }
                }

                processed += grp.Count();
                job.ProcessedRows = processed;
                job.CreatedJournalsCount = createdCount;
                await db.SaveChangesAsync(ct);
            }

            job.ProcessedRows = rows.Count;
            job.CreatedJournalsCount = createdCount;
            job.ErrorJson = errors.Count > 0 ? JsonSerializer.Serialize(errors) : null;
            job.Status = errors.Count == 0
                ? ImportJobStatus.Completed
                : (createdCount > 0 ? ImportJobStatus.CompletedWithErrors : ImportJobStatus.Failed);
            job.CompletedAt = DateTimeOffset.UtcNow;

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = item.CompanyId,
                UserId = item.UserId,
                ActorName = item.UserName,
                ActorOrigin = item.UserOrigin,
                Action = "BULK_JOURNAL_IMPORT",
                EntityName = "ImportJob",
                EntityId = job.Id.ToString(),
                Summary = $"Import massal {item.FileName}: {createdCount} jurnal dibuat ({job.Status})",
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            db.ChangeTracker.Clear();
            var failedJob = await db.ImportJobs.FirstOrDefaultAsync(j => j.Id == item.JobId, ct);
            if (failedJob is not null)
            {
                errors.Add(new ImportRowErrorDto(0, $"Kesalahan pembacaan berkas: {ex.Message}"));
                failedJob.Status = ImportJobStatus.Failed;
                failedJob.ErrorJson = JsonSerializer.Serialize(errors);
                failedJob.CompletedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync(ct);
            }
        }
    }
}
