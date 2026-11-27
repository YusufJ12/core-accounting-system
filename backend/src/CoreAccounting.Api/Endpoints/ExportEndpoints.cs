using System.Text.Json;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

public static class ExportEndpoints
{
    public static void MapExportEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/exports").RequireAuthorization();

        group.MapGet("/{reportType}/{format}", async (
            string reportType,
            string format,
            int? year,
            int? fromMonth,
            int? toMonth,
            int? asOfMonth,
            int? month,
            Guid? accountId,
            Guid? projectId,
            Guid? journalId,
            JournalStatus? status,
            string? search,
            string? lang,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            var role = await JournalAccountingService.GetEffectiveCompanyRoleAsync(
                db, currentUser.UserId, currentUser.IsInternalSupervisor, companyId, ct);

            if (reportType is "tax-reconciliation" or "fixed-assets" && role == CompanyRole.ClientInput)
                return Results.Forbid();

            var y = year ?? DateTime.UtcNow.Year;
            var fm = Math.Clamp(fromMonth ?? 1, 1, 12);
            var tm = Math.Clamp(toMonth ?? 12, fm, 12);
            var aom = Math.Clamp(asOfMonth ?? 12, 1, 12);
            var langMode = (lang ?? "id").ToLowerInvariant();
            var isPdf = format.Equals("pdf", StringComparison.OrdinalIgnoreCase);
            var isXlsx = format.Equals("xlsx", StringComparison.OrdinalIgnoreCase);
            if (!isPdf && !isXlsx) return Results.BadRequest(new { message = "Format export harus pdf atau xlsx." });

            tenantContext.SetBypassRls(true);
            await db.Database.CloseConnectionAsync();
            var company = await db.Companies.AsNoTracking().FirstAsync(c => c.Id == companyId, ct);
            var sysSetting = await SystemSettingsEndpoints.GetOrCreateSingletonAsync(db, ct);
            tenantContext.SetCompany(companyId);
            await db.Database.CloseConnectionAsync();

            var lockedWs = await db.AnnualTaxWorksheets.AsNoTracking().FirstOrDefaultAsync(w => w.TaxYear == y && w.IsLocked, ct);
            AnnualClosingSnapshotDto? snap = null;
            if (lockedWs != null && !string.IsNullOrWhiteSpace(lockedWs.SnapshotJson))
                snap = JsonSerializer.Deserialize<AnnualClosingSnapshotDto>(lockedWs.SnapshotJson);

            byte[] bytes;
            switch (reportType.ToLowerInvariant())
            {
                case "income-statement":
                    var pl = (snap != null && fm == 1 && tm == 12 && !projectId.HasValue)
                        ? snap.IncomeStatement
                        : await FinancialStatementCalculator.BuildIncomeStatementAsync(db, y, fm, tm, projectId, ct);
                    bytes = isPdf ? PdfExportService.GenerateIncomeStatementPdf(company, pl, langMode, sysSetting)
                                  : ExcelExportService.GenerateIncomeStatementXlsx(company, pl, langMode, sysSetting);
                    break;

                case "income-statement-12m":
                    var pl12 = await FinancialStatementCalculator.BuildIncomeStatement12MonthAsync(db, y, ct);
                    bytes = isPdf ? VoucherAndMatrixExportService.GenerateIncomeStatement12mPdf(company, pl12, langMode, sysSetting)
                                  : VoucherAndMatrixExportService.GenerateIncomeStatement12mXlsx(company, pl12, langMode, sysSetting);
                    break;

                case "balance-sheet":
                    var bs = (snap != null && aom == 12)
                        ? snap.BalanceSheet
                        : await FinancialStatementCalculator.BuildBalanceSheetAsync(db, y, aom, ct);
                    bytes = isPdf ? PdfExportService.GenerateBalanceSheetPdf(company, bs, langMode, sysSetting)
                                  : ExcelExportService.GenerateBalanceSheetXlsx(company, bs, langMode, sysSetting);
                    break;

                case "worksheet-10col":
                    var ws10 = (snap != null && fm == 1 && tm == 12)
                        ? snap.Worksheet10
                        : await FinancialReportEngine.BuildWorksheet10Async(db, y, fm, tm, ct);
                    bytes = isPdf ? PdfExportService.GenerateWorksheet10Pdf(company, ws10, langMode, sysSetting)
                                  : ExcelExportService.GenerateWorksheet10Xlsx(company, ws10, langMode, sysSetting);
                    break;

                case "tax-reconciliation":
                    var tax = snap != null
                        ? snap.TaxComputation
                        : await CorporateTaxCalculationService.ComputeAsync(db, tenantContext, companyId, y, ct);
                    bytes = isPdf ? PdfExportService.GenerateTaxReconciliationPdf(company, tax, langMode, sysSetting)
                                  : ExcelExportService.GenerateTaxReconciliationXlsx(company, tax, langMode, sysSetting);
                    break;

                case "general-ledger":
                    var gl = await FinancialReportEngine.BuildGeneralLedgerAsync(db, y, fm, tm, accountId, projectId, ct);
                    bytes = isPdf ? LedgerExportService.GenerateGeneralLedgerPdf(company, gl, langMode, sysSetting)
                                  : LedgerExportService.GenerateGeneralLedgerXlsx(company, gl, langMode, sysSetting);
                    break;

                case "journals":
                    var jq = db.JournalEntries
                        .Include(j => j.Lines).ThenInclude(l => l.Account)
                        .Include(j => j.Lines).ThenInclude(l => l.Project)
                        .Where(j => j.Year == y);
                    if (month.HasValue) jq = jq.Where(j => j.Month == month.Value);
                    if (status.HasValue) jq = jq.Where(j => j.Status == status.Value);
                    if (!string.IsNullOrWhiteSpace(search))
                    {
                        var sq = search.Trim().ToLowerInvariant();
                        jq = jq.Where(j => j.JournalNumber.ToLower().Contains(sq) || j.ReferenceNo.ToLower().Contains(sq) || j.Description.ToLower().Contains(sq));
                    }
                    var jEntities = await jq.OrderBy(j => j.EntryDate).ThenBy(j => j.JournalNumber).ToListAsync(ct);
                    var jItems = jEntities.Select(JournalAccountingService.ToDto).ToList();
                    bytes = isPdf ? VoucherAndMatrixExportService.GenerateJournalListPdf(company, jItems, y, month, langMode, sysSetting)
                                  : LedgerExportService.GenerateJournalListXlsx(company, jItems, y, month, langMode, sysSetting);
                    break;

                case "journal-voucher":
                    if (!journalId.HasValue) return Results.BadRequest(new { message = "journalId wajib diisi." });
                    if (isXlsx) return Results.BadRequest(new { message = "Bukti jurnal satuan tersedia dalam format PDF." });
                    var jv = await db.JournalEntries
                        .Include(j => j.Lines).ThenInclude(l => l.Account)
                        .Include(j => j.Lines).ThenInclude(l => l.Project)
                        .FirstOrDefaultAsync(j => j.Id == journalId.Value, ct);
                    if (jv is null) return Results.NotFound();
                    bytes = VoucherAndMatrixExportService.GenerateJournalVoucherPdf(company, JournalAccountingService.ToDto(jv), langMode, sysSetting);
                    break;

                case "coa":
                    var coa = await db.Accounts
                        .Include(a => a.AccountType).Include(a => a.Parent).Include(a => a.SptMapping)
                        .OrderBy(a => a.Code)
                        .Select(a => new AccountDto(
                            a.Id, a.CompanyId, a.Code, a.ParentId, a.Parent != null ? a.Parent.Code : null,
                            a.NameId, a.NameZh, a.AccountTypeId, a.AccountType!.Code,
                            a.AccountType.NameId, a.AccountType.NameZh,
                            a.NormalBalance, a.AccountType.ReportPosition, a.AccountType.ReportSection,
                            a.IsHeader, a.FiscalCategory, a.SptMappingId,
                            a.SptMapping != null ? a.SptMapping.Code : null, a.IsActive))
                        .ToListAsync(ct);
                    bytes = isPdf ? MasterAndAssetExportService.GenerateCoaPdf(company, coa, langMode, sysSetting)
                                  : MasterAndAssetExportService.GenerateCoaXlsx(company, coa, langMode, sysSetting);
                    break;

                case "opening-balances":
                    var obSheet = await BuildOpeningBalanceSheetAsync(db, company, ct);
                    bytes = isPdf ? MasterAndAssetExportService.GenerateOpeningBalancePdf(company, obSheet, langMode, sysSetting)
                                  : MasterAndAssetExportService.GenerateOpeningBalanceXlsx(company, obSheet, langMode, sysSetting);
                    break;

                case "fixed-assets":
                    var assets = await db.FixedAssets
                        .Include(a => a.DepreciationGroup).Include(a => a.AssetAccount)
                        .Include(a => a.AccumDepAccount).Include(a => a.DepExpenseAccount)
                        .Include(a => a.Project).Include(a => a.DepreciationEntries).ThenInclude(e => e.JournalEntry)
                        .OrderBy(a => a.AssetCode).AsNoTracking().ToListAsync(ct);
                    var assetDtos = assets.Select(FixedAssetDepreciationService.ToDto).ToList();
                    bytes = isPdf ? MasterAndAssetExportService.GenerateFixedAssetsPdf(company, assetDtos, langMode, sysSetting)
                                  : MasterAndAssetExportService.GenerateFixedAssetsXlsx(company, assetDtos, langMode, sysSetting);
                    break;

                case "letterhead-preview":
                    if (isXlsx) return Results.BadRequest(new { message = "Pratinjau kop tersedia dalam format PDF." });
                    bytes = PdfDocumentLayout.GenerateSampleLetterheadPdf(company, sysSetting, langMode);
                    break;

                default:
                    return Results.NotFound();
            }

            var contentType = isPdf ? "application/pdf" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            var fileName = $"{company.Code}-{reportType}-{y}-{langMode}.{(isPdf ? "pdf" : "xlsx")}";
            return Results.File(bytes, contentType, fileName);
        });
    }

    internal static async Task<OpeningBalanceSheetDto> BuildOpeningBalanceSheetAsync(
        CoreAccountingDbContext db, Company company, CancellationToken ct)
    {
        var bsAccounts = await db.Accounts
            .Include(a => a.AccountType)
            .Where(a => !a.IsHeader && a.IsActive && a.AccountType!.ReportPosition == ReportPosition.BalanceSheet)
            .OrderBy(a => a.Code)
            .ToListAsync(ct);

        var obEntry = await db.JournalEntries
            .Include(j => j.Lines)
            .FirstOrDefaultAsync(j => j.SourceType == JournalSourceType.OpeningBalance && j.Status != JournalStatus.Rejected, ct);

        var lineByAcc = obEntry?.Lines.ToDictionary(l => l.AccountId) ?? new Dictionary<Guid, JournalLine>();
        var rows = bsAccounts.Select(a =>
        {
            lineByAcc.TryGetValue(a.Id, out var l);
            return new OpeningBalanceRowDto(a.Id, a.Code, a.NameId, a.NameZh, a.NormalBalance, l?.Debit ?? 0m, l?.Credit ?? 0m);
        }).ToList();

        return new OpeningBalanceSheetDto(
            company.Id, company.OpeningBalanceDate, obEntry?.Id, obEntry?.JournalNumber, obEntry?.Status,
            rows.Sum(r => r.Debit), rows.Sum(r => r.Credit), rows);
    }
}
