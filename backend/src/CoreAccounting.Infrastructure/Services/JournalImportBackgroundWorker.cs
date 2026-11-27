using System.Globalization;
using System.Text.Json;
using System.Threading.Channels;
using ClosedXML.Excel;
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
    private readonly Channel<ImportWorkItem> _channel = Channel.CreateBounded<ImportWorkItem>(new BoundedChannelOptions(100)
    {
        FullMode = BoundedChannelFullMode.Wait
    });

    public ValueTask EnqueueAsync(ImportWorkItem item, CancellationToken ct = default) =>
        _channel.Writer.WriteAsync(item, ct);

    public ValueTask<ImportWorkItem> DequeueAsync(CancellationToken ct = default) =>
        _channel.Reader.ReadAsync(ct);
}

internal sealed record ParsedImportRow(
    int RowNumber,
    DateOnly? EntryDate,
    string ReferenceNo,
    string Description,
    string AccountCode,
    string? ProjectCode,
    decimal Debit,
    decimal Credit,
    string? ParseError);

public sealed class JournalImportBackgroundWorker(
    IJournalImportQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<JournalImportBackgroundWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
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

            var rows = ParseRows(item.FileName, item.Content);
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

            tenantContext.SetBypassRls(true);
            await db.Database.CloseConnectionAsync();
            var company = await db.Companies.AsNoTracking().FirstAsync(c => c.Id == item.CompanyId, ct);
            tenantContext.SetCompany(item.CompanyId);
            await db.Database.CloseConnectionAsync();

            var accounts = await db.Accounts.AsNoTracking().ToDictionaryAsync(a => a.Code.ToUpperInvariant(), a => a, ct);
            var projects = await db.CompanyProjects.AsNoTracking().ToDictionaryAsync(p => p.Code.ToUpperInvariant(), p => p, ct);

            foreach (var r in rows.Where(r => r.ParseError != null))
                errors.Add(new ImportRowErrorDto(r.RowNumber, r.ParseError!));

            var validRows = rows.Where(r => r.ParseError == null).ToList();
            var groups = validRows.GroupBy(r => new { Date = r.EntryDate!.Value, Ref = r.ReferenceNo }).ToList();
            var targetStatus = JournalAccountingService.ResolveSubmittedStatus(item.UserOrigin, company.RequireClientReview);
            var processed = rows.Count(r => r.ParseError != null);
            var createdCount = 0;

            foreach (var grp in groups)
            {
                var periodError = await JournalAccountingService.CheckPeriodOpenAsync(db, item.CompanyId, grp.Key.Date, ct);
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
                    if (!accounts.TryGetValue(r.AccountCode.ToUpperInvariant(), out var acc))
                    {
                        errors.Add(new ImportRowErrorDto(r.RowNumber, $"Kode akun '{r.AccountCode}' tidak ditemukan."));
                        groupHasError = true;
                        continue;
                    }
                    Guid? projId = null;
                    if (!string.IsNullOrWhiteSpace(r.ProjectCode))
                    {
                        if (!projects.TryGetValue(r.ProjectCode.ToUpperInvariant(), out var proj))
                        {
                            errors.Add(new ImportRowErrorDto(r.RowNumber, $"Kode proyek '{r.ProjectCode}' tidak ditemukan."));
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
                        db, item.CompanyId, entryId, lineInputs, requireBalanced: true, ct);
                    if (valErr != null)
                    {
                        errors.Add(new ImportRowErrorDto(grp.First().RowNumber, $"Ref '{grp.Key.Ref}': {valErr}"));
                    }
                    else
                    {
                        var jnum = await JournalAccountingService.NextJournalNumberAsync(db, "IMP", grp.Key.Date.Year, grp.Key.Date.Month, ct);
                        var now = DateTimeOffset.UtcNow;
                        db.JournalEntries.Add(new JournalEntry
                        {
                            Id = entryId,
                            CompanyId = item.CompanyId,
                            JournalNumber = jnum,
                            EntryDate = grp.Key.Date,
                            Year = grp.Key.Date.Year,
                            Month = grp.Key.Date.Month,
                            ReferenceNo = string.IsNullOrWhiteSpace(grp.Key.Ref) ? jnum : grp.Key.Ref,
                            SourceType = JournalSourceType.BulkImport,
                            Status = targetStatus,
                            Description = grp.First().Description,
                            TotalDebit = td,
                            TotalCredit = tc,
                            CreatedByUserId = item.UserId,
                            CreatedByName = item.UserName,
                            CreatedByOrigin = item.UserOrigin,
                            CreatedAt = now,
                            UpdatedAt = now,
                            Lines = lines
                        });
                        createdCount++;
                        await db.SaveChangesAsync(ct);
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
            errors.Add(new ImportRowErrorDto(0, $"Kesalahan pembacaan berkas: {ex.Message}"));
            job.Status = ImportJobStatus.Failed;
            job.ErrorJson = JsonSerializer.Serialize(errors);
            job.CompletedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
        }
    }

    private static List<ParsedImportRow> ParseRows(string fileName, byte[] content)
    {
        if (fileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            return ParseXlsxRows(content);
        return ParseDelimitedRows(content);
    }

    private static List<ParsedImportRow> ParseXlsxRows(byte[] content)
    {
        var list = new List<ParsedImportRow>();
        using var ms = new MemoryStream(content);
        using var wb = new XLWorkbook(ms);
        var ws = wb.Worksheets.First();
        var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;

        for (var r = 2; r <= lastRow; r++)
        {
            var rawDate = ws.Cell(r, 1).GetValue<string>().Trim();
            var refNo = ws.Cell(r, 2).GetValue<string>().Trim();
            var desc = ws.Cell(r, 3).GetValue<string>().Trim();
            var accCode = ws.Cell(r, 4).GetValue<string>().Trim();
            var projCode = ws.Cell(r, 5).GetValue<string>().Trim();
            var rawDebit = ws.Cell(r, 6).Value;
            var rawCredit = ws.Cell(r, 7).Value;

            if (string.IsNullOrWhiteSpace(rawDate) && string.IsNullOrWhiteSpace(accCode))
                continue;

            DateOnly? parsedDate = ws.Cell(r, 1).DataType == XLDataType.DateTime
                ? DateOnly.FromDateTime(ws.Cell(r, 1).GetDateTime())
                : ParseDateString(rawDate);

            list.Add(BuildParsedRow(
                r, parsedDate, refNo, desc, accCode,
                string.IsNullOrWhiteSpace(projCode) ? null : projCode,
                rawDebit.IsNumber ? Convert.ToDecimal(rawDebit.GetNumber()) : ParseDecimalString(rawDebit.ToString()),
                rawCredit.IsNumber ? Convert.ToDecimal(rawCredit.GetNumber()) : ParseDecimalString(rawCredit.ToString())));
        }
        return list;
    }

    private static List<ParsedImportRow> ParseDelimitedRows(byte[] content)
    {
        var list = new List<ParsedImportRow>();
        using var ms = new MemoryStream(content);
        using var reader = new StreamReader(ms);
        var rowNum = 0;
        char? sep = null;
        while (!reader.EndOfStream)
        {
            var line = reader.ReadLine();
            rowNum++;
            if (string.IsNullOrWhiteSpace(line)) continue;
            if (rowNum == 1)
            {
                sep = line.Contains(';') ? ';' : (line.Contains('\t') ? '\t' : ',');
                continue;
            }
            var cols = line.Split(sep ?? ',');
            if (cols.Length < 4)
            {
                list.Add(new ParsedImportRow(rowNum, null, string.Empty, string.Empty, string.Empty, null, 0m, 0m, "Jumlah kolom minimal 7 (Tanggal, NoRef, Keterangan, KodeAkun, KodeProyek, Debit, Kredit)."));
                continue;
            }
            var dateStr = cols[0].Trim().Trim('"');
            var refNo = cols.Length > 1 ? cols[1].Trim().Trim('"') : string.Empty;
            var desc = cols.Length > 2 ? cols[2].Trim().Trim('"') : string.Empty;
            var accCode = cols.Length > 3 ? cols[3].Trim().Trim('"') : string.Empty;
            var projCode = cols.Length > 4 ? cols[4].Trim().Trim('"') : string.Empty;
            var debit = cols.Length > 5 ? ParseDecimalString(cols[5]) : 0m;
            var credit = cols.Length > 6 ? ParseDecimalString(cols[6]) : 0m;
            list.Add(BuildParsedRow(rowNum, ParseDateString(dateStr), refNo, desc, accCode, string.IsNullOrWhiteSpace(projCode) ? null : projCode, debit, credit));
        }
        return list;
    }

    private static ParsedImportRow BuildParsedRow(
        int rowNumber, DateOnly? date, string refNo, string desc, string accCode, string? projCode, decimal debit, decimal credit)
    {
        string? err = null;
        if (!date.HasValue) err = "Format tanggal tidak valid (gunakan YYYY-MM-DD).";
        else if (string.IsNullOrWhiteSpace(accCode)) err = "Kode akun wajib diisi.";
        return new ParsedImportRow(rowNumber, date, refNo, desc, accCode, projCode, debit, credit, err);
    }

    private static DateOnly? ParseDateString(string s)
    {
        if (DateOnly.TryParseExact(s, ["yyyy-MM-dd", "dd/MM/yyyy", "dd-MM-yyyy", "M/d/yyyy"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
            return d;
        return DateOnly.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d : null;
    }

    private static decimal ParseDecimalString(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return 0m;
        var clean = s.Trim().Trim('"').Replace(" ", string.Empty);
        if (clean.Contains(',') && clean.Contains('.'))
        {
            clean = clean.LastIndexOf(',') > clean.LastIndexOf('.')
                ? clean.Replace(".", string.Empty).Replace(',', '.')
                : clean.Replace(",", string.Empty);
        }
        else if (clean.Contains(','))
        {
            var parts = clean.Split(',');
            clean = parts[^1].Length <= 2 ? clean.Replace(',', '.') : clean.Replace(",", string.Empty);
        }
        return decimal.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : 0m;
    }
}
