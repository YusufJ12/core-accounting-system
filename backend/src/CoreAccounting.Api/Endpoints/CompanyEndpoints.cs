using System.Text.Json;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

public static class CompanyEndpoints
{
    public static void MapCompanyEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/companies").RequireAuthorization();

        group.MapGet("/", async (
            bool? includeInactive,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            tenantContext.SetBypassRls(true);
            try
            {
                var showInactive = includeInactive == true && currentUser.IsInternalSupervisor;
                IQueryable<Company> query = showInactive ? db.Companies : db.Companies.Where(c => c.IsActive);
                Dictionary<Guid, CompanyRole> roleMap = new();

                var hasAllCompanies = false;
                if (!currentUser.IsInternalSupervisor)
                {
                    var accesses = await db.UserCompanyAccesses.Where(a => a.UserId == currentUser.UserId).ToListAsync(ct);
                    roleMap = accesses.ToDictionary(a => a.CompanyId, a => a.CompanyRole);
                    hasAllCompanies = currentUser.OriginType == UserOriginType.InternalFirm
                        && await JournalAccountingService.HasAllCompaniesAccessAsync(db, currentUser.UserId, ct);
                    if (!hasAllCompanies)
                    {
                        var allowedIds = roleMap.Keys.ToList();
                        query = query.Where(c => allowedIds.Contains(c.Id));
                    }
                }

                var companies = await query.OrderBy(c => c.Code).Include(c => c.FiscalPeriods).ToListAsync(ct);
                var companyIds = companies.Select(c => c.Id).ToList();

                var accountCounts = await db.Accounts
                    .AsNoTracking()
                    .Where(a => companyIds.Contains(a.CompanyId) && a.IsActive)
                    .GroupBy(a => a.CompanyId)
                    .Select(g => new { CompanyId = g.Key, Count = g.Count() })
                    .ToDictionaryAsync(x => x.CompanyId, x => x.Count, ct);

                var journalStats = await db.JournalEntries
                    .AsNoTracking()
                    .Where(j => companyIds.Contains(j.CompanyId))
                    .GroupBy(j => j.CompanyId)
                    .Select(g => new
                    {
                        CompanyId = g.Key,
                        HasOpening = g.Any(j => j.SourceType == JournalSourceType.OpeningBalance && j.Status != JournalStatus.Rejected && j.TotalDebit > 0m),
                        PostedCount = g.Count(j => j.Status == JournalStatus.Posted),
                        PendingCount = g.Count(j => j.Status == JournalStatus.PendingReview)
                    })
                    .ToDictionaryAsync(x => x.CompanyId, ct);

                var result = companies.Select(c =>
                {
                    var effectiveRole = currentUser.IsInternalSupervisor
                        ? CompanyRole.FirmSupervisor
                        : (roleMap.TryGetValue(c.Id, out var r) ? r : CompanyRole.FirmAccountant);
                    var openCount = c.FiscalPeriods.Count(p => p.Status == FiscalPeriodStatus.Open);
                    var lockedCount = c.FiscalPeriods.Count(p => p.Status == FiscalPeriodStatus.Locked);
                    accountCounts.TryGetValue(c.Id, out var accCount);
                    journalStats.TryGetValue(c.Id, out var jStat);
                    return ToDto(
                        c, effectiveRole, openCount, lockedCount,
                        accCount, jStat?.HasOpening ?? false, jStat?.PostedCount ?? 0, jStat?.PendingCount ?? 0);
                }).ToList();

                return Results.Ok(result);
            }
            finally
            {
                tenantContext.SetBypassRls(false);
            }
        });

        group.MapPost("/", async (
            CreateCompanyRequest req,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();

            tenantContext.SetBypassRls(true);
            var code = req.Code.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(req.Name))
                return Results.BadRequest(new { message = "Kode dan Nama Perusahaan wajib diisi." });

            if (await db.Companies.AnyAsync(c => c.Code == code, ct))
                return Results.Conflict(new { message = $"Kode perusahaan {code} sudah terdaftar." });

            var now = DateTimeOffset.UtcNow;
            var company = new Company
            {
                Id = Guid.NewGuid(),
                Code = code,
                Name = req.Name.Trim(),
                NameZh = string.IsNullOrWhiteSpace(req.NameZh) ? null : req.NameZh.Trim(),
                Npwp = req.Npwp.Trim(),
                IndustryType = req.IndustryType,
                IsPkp = req.IsPkp,
                TaxRegime = req.TaxRegime,
                UmkmStartYear = req.UmkmStartYear,
                RequireClientReview = req.RequireClientReview,
                FiscalYearStartMonth = 1,
                OpeningBalanceDate = req.OpeningBalanceDate,
                Address = req.Address.Trim(),
                City = (req.City ?? string.Empty).Trim(),
                SignatoryName = (req.SignatoryName ?? string.Empty).Trim(),
                SignatoryTitleId = string.IsNullOrWhiteSpace(req.SignatoryTitleId) ? "Direktur Utama" : req.SignatoryTitleId.Trim(),
                SignatoryTitleZh = string.IsNullOrWhiteSpace(req.SignatoryTitleZh) ? "总经理" : req.SignatoryTitleZh.Trim(),
                IsActive = true,
                CreatedAt = now
            };

            var year = req.OpeningBalanceDate.Year;
            for (var month = 1; month <= 12; month++)
            {
                company.FiscalPeriods.Add(new FiscalPeriod
                {
                    Id = Guid.NewGuid(),
                    CompanyId = company.Id,
                    Year = year,
                    Month = month,
                    Status = FiscalPeriodStatus.Open
                });
            }

            db.Companies.Add(company);
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "COMPANY_CREATED",
                EntityName = "Company",
                EntityId = company.Id.ToString(),
                Summary = $"Menambahkan entitas baru {company.Code} - {company.Name}",
                CreatedAt = now
            });

            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/companies/{company.Id}", ToDto(company, CompanyRole.FirmSupervisor, 12, 0));
        });

        group.MapPut("/{id:guid}", async (
            Guid id,
            UpdateCompanyRequest req,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();

            tenantContext.SetBypassRls(true);
            var company = await db.Companies.Include(c => c.FiscalPeriods).FirstOrDefaultAsync(c => c.Id == id, ct);
            if (company is null) return Results.NotFound();

            company.Name = req.Name.Trim();
            company.NameZh = string.IsNullOrWhiteSpace(req.NameZh) ? null : req.NameZh.Trim();
            company.Npwp = req.Npwp.Trim();
            company.IndustryType = req.IndustryType;
            company.IsPkp = req.IsPkp;
            company.TaxRegime = req.TaxRegime;
            company.UmkmStartYear = req.UmkmStartYear;
            company.RequireClientReview = req.RequireClientReview;
            company.OpeningBalanceDate = req.OpeningBalanceDate;
            company.Address = req.Address.Trim();
            company.City = (req.City ?? string.Empty).Trim();
            company.SignatoryName = (req.SignatoryName ?? string.Empty).Trim();
            company.SignatoryTitleId = string.IsNullOrWhiteSpace(req.SignatoryTitleId) ? "Direktur Utama" : req.SignatoryTitleId.Trim();
            company.SignatoryTitleZh = string.IsNullOrWhiteSpace(req.SignatoryTitleZh) ? "总经理" : req.SignatoryTitleZh.Trim();
            var prevActive = company.IsActive;
            company.IsActive = req.IsActive;

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = prevActive != company.IsActive
                    ? (company.IsActive ? "COMPANY_REACTIVATED" : "COMPANY_ARCHIVED")
                    : "COMPANY_UPDATED",
                EntityName = "Company",
                EntityId = company.Id.ToString(),
                Summary = $"Memperbarui profil {company.Code} - {company.Name}",
                DetailJson = JsonSerializer.Serialize(new
                {
                    beforeActive = prevActive,
                    afterActive = company.IsActive,
                    taxRegime = company.TaxRegime.ToString(),
                    isPkp = company.IsPkp
                }),
                CreatedAt = DateTimeOffset.UtcNow
            });

            await db.SaveChangesAsync(ct);

            var openCount = company.FiscalPeriods.Count(p => p.Status == FiscalPeriodStatus.Open);
            var lockedCount = company.FiscalPeriods.Count(p => p.Status == FiscalPeriodStatus.Locked);
            var accCount = await db.Accounts.AsNoTracking().CountAsync(a => a.CompanyId == company.Id && a.IsActive, ct);
            var hasOb = await db.JournalEntries.AsNoTracking().AnyAsync(
                j => j.CompanyId == company.Id && j.SourceType == JournalSourceType.OpeningBalance && j.Status != JournalStatus.Rejected && j.TotalDebit > 0m, ct);
            var postedCount = await db.JournalEntries.AsNoTracking().CountAsync(
                j => j.CompanyId == company.Id && j.Status == JournalStatus.Posted, ct);
            var pendingCount = await db.JournalEntries.AsNoTracking().CountAsync(
                j => j.CompanyId == company.Id && j.Status == JournalStatus.PendingReview, ct);
            return Results.Ok(ToDto(company, CompanyRole.FirmSupervisor, openCount, lockedCount, accCount, hasOb, postedCount, pendingCount));
        });
    }

    private static CompanyDto ToDto(
        Company c, CompanyRole role, int openCount, int lockedCount,
        int accountsCount = 0, bool hasOpeningBalance = false, int postedJournalsCount = 0, int pendingReviewCount = 0) => new(
        c.Id, c.Code, c.Name, c.NameZh, c.Npwp, c.IndustryType, c.IsPkp, c.TaxRegime,
        c.UmkmStartYear, c.RequireClientReview, c.FiscalYearStartMonth, c.OpeningBalanceDate,
        c.Address, c.IsActive, role, openCount, lockedCount,
        c.City, c.SignatoryName, c.SignatoryTitleId, c.SignatoryTitleZh,
        accountsCount, hasOpeningBalance, postedJournalsCount, pendingReviewCount);
}
