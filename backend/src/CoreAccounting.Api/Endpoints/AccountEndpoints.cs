using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

public static class AccountEndpoints
{
    public static void MapAccountEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/accounts").RequireAuthorization();

        group.MapGet("/", async (CoreAccountingDbContext db, CancellationToken ct) =>
        {
            var accounts = await db.Accounts
                .Include(a => a.AccountType)
                .Include(a => a.Parent)
                .Include(a => a.SptMapping)
                .OrderBy(a => a.Code)
                .Select(a => new AccountDto(
                    a.Id, a.CompanyId, a.Code, a.ParentId, a.Parent != null ? a.Parent.Code : null,
                    a.NameId, a.NameZh, a.AccountTypeId, a.AccountType!.Code,
                    a.AccountType.NameId, a.AccountType.NameZh,
                    a.NormalBalance, a.AccountType.ReportPosition, a.AccountType.ReportSection,
                    a.IsHeader, a.FiscalCategory, a.SptMappingId,
                    a.SptMapping != null ? a.SptMapping.Code : null, a.IsActive))
                .ToListAsync(ct);

            return Results.Ok(accounts);
        });

        group.MapPost("/", async (
            CreateAccountRequest req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();

            var companyId = tenantContext.CompanyId!.Value;
            var code = req.Code.Trim();
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(req.NameId))
                return Results.BadRequest(new { message = "Kode dan Nama Akun wajib diisi." });

            if (await db.Accounts.AnyAsync(a => a.Code == code, ct))
                return Results.Conflict(new { message = $"Kode akun {code} sudah terdaftar pada perusahaan ini." });

            if (req.ParentId.HasValue && !await db.Accounts.AnyAsync(a => a.Id == req.ParentId.Value, ct))
                return Results.BadRequest(new { message = "Akun induk tidak ditemukan pada perusahaan ini." });

            var accountType = await db.AccountTypes.FirstOrDefaultAsync(t => t.Id == req.AccountTypeId, ct);
            if (accountType is null)
                return Results.BadRequest(new { message = "Tipe akun tidak valid." });

            var account = new Account
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                Code = code,
                ParentId = req.ParentId,
                NameId = req.NameId.Trim(),
                NameZh = string.IsNullOrWhiteSpace(req.NameZh) ? req.NameId.Trim() : req.NameZh.Trim(),
                AccountTypeId = accountType.Id,
                NormalBalance = req.NormalBalance,
                IsHeader = req.IsHeader,
                FiscalCategory = req.FiscalCategory,
                SptMappingId = req.SptMappingId,
                IsActive = true,
                CreatedAt = DateTimeOffset.UtcNow
            };

            db.Accounts.Add(account);
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "ACCOUNT_CREATED",
                EntityName = "Account",
                EntityId = account.Id.ToString(),
                Summary = $"Open Akun baru: {account.Code} - {account.NameId}",
                CreatedAt = DateTimeOffset.UtcNow
            });

            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/accounts/{account.Id}", await MapSingleAsync(db, account.Id, ct));
        });

        group.MapPut("/{id:guid}", async (
            Guid id,
            UpdateAccountRequest req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();

            var account = await db.Accounts.FirstOrDefaultAsync(a => a.Id == id, ct);
            if (account is null) return Results.NotFound();

            if (req.ParentId == id)
                return Results.BadRequest(new { message = "Akun tidak dapat menjadi induk dirinya sendiri." });

            if (req.ParentId.HasValue && !await db.Accounts.AnyAsync(a => a.Id == req.ParentId.Value, ct))
                return Results.BadRequest(new { message = "Akun induk tidak ditemukan." });

            account.ParentId = req.ParentId;
            account.NameId = req.NameId.Trim();
            account.NameZh = string.IsNullOrWhiteSpace(req.NameZh) ? req.NameId.Trim() : req.NameZh.Trim();
            account.AccountTypeId = req.AccountTypeId;
            account.NormalBalance = req.NormalBalance;
            account.IsHeader = req.IsHeader;
            account.FiscalCategory = req.FiscalCategory;
            account.SptMappingId = req.SptMappingId;
            account.IsActive = req.IsActive;

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = tenantContext.CompanyId!.Value,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "ACCOUNT_UPDATED",
                EntityName = "Account",
                EntityId = account.Id.ToString(),
                Summary = $"Perbarui akun {account.Code} - {account.NameId}",
                CreatedAt = DateTimeOffset.UtcNow
            });

            await db.SaveChangesAsync(ct);
            return Results.Ok(await MapSingleAsync(db, account.Id, ct));
        });

        group.MapPost("/apply-template", async (
            ApplyCoaTemplateRequest req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();

            var targetCompanyId = tenantContext.CompanyId!.Value;
            var template = await db.CoaTemplates
                .Include(t => t.Items)
                .FirstOrDefaultAsync(t => t.Id == req.TemplateId, ct);
            if (template is null) return Results.NotFound(new { message = "Template CoA tidak ditemukan." });

            var typeMap = await db.AccountTypes.ToDictionaryAsync(t => t.Code, t => t, ct);
            var sptMap = await db.SptAccountMappings.ToDictionaryAsync(s => s.Code, s => s.Id, ct);
            var existingByCode = await db.Accounts.ToDictionaryAsync(a => a.Code, a => a, ct);

            var now = DateTimeOffset.UtcNow;
            var added = 0;
            var skipped = 0;

            var ordered = template.Items.OrderBy(i => i.ParentCode != null).ThenBy(i => i.SortOrder).ToList();
            foreach (var item in ordered)
            {
                if (existingByCode.ContainsKey(item.Code))
                {
                    skipped++;
                    continue;
                }

                if (!typeMap.TryGetValue(item.AccountTypeCode, out var accType)) continue;
                Guid? parentId = item.ParentCode != null && existingByCode.TryGetValue(item.ParentCode, out var p) ? p.Id : null;

                var account = new Account
                {
                    Id = Guid.NewGuid(),
                    CompanyId = targetCompanyId,
                    Code = item.Code,
                    ParentId = parentId,
                    NameId = item.NameId,
                    NameZh = item.NameZh,
                    AccountTypeId = accType.Id,
                    NormalBalance = accType.NormalBalance,
                    IsHeader = item.IsHeader,
                    FiscalCategory = item.FiscalCategory,
                    SptMappingId = item.SptMappingCode != null && sptMap.TryGetValue(item.SptMappingCode, out var sId) ? sId : null,
                    IsActive = true,
                    CreatedAt = now
                };

                existingByCode[account.Code] = account;
                db.Accounts.Add(account);
                added++;
            }

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = targetCompanyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "COA_TEMPLATE_APPLIED",
                EntityName = "Account",
                EntityId = template.Id.ToString(),
                Summary = $"Terapkan template {template.Code}: {added} akun ditambahkan, {skipped} dilewati",
                CreatedAt = now
            });

            await db.SaveChangesAsync(ct);
            return Results.Ok(new CoaBulkResultDto(added, skipped));
        });

        group.MapPost("/copy-from-company", async (
            CopyCoaFromCompanyRequest req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();

            var targetCompanyId = tenantContext.CompanyId!.Value;
            if (req.SourceCompanyId == targetCompanyId)
                return Results.BadRequest(new { message = "Perusahaan sumber dan tujuan tidak boleh sama." });

            if (!currentUser.IsInternalSupervisor)
            {
                var canReadSource = await db.UserCompanyAccesses
                    .AnyAsync(a => a.UserId == currentUser.UserId && a.CompanyId == req.SourceCompanyId, ct);
                if (!canReadSource) return Results.Forbid();
            }

            // Temporarily switch RLS session to read source company accounts
            tenantContext.SetCompany(req.SourceCompanyId);
            await db.Database.CloseConnectionAsync();
            var sourceAccounts = await db.Accounts
                .Include(a => a.Parent)
                .AsNoTracking()
                .OrderBy(a => a.Code)
                .ToListAsync(ct);

            // Restore RLS session back to target company
            tenantContext.SetCompany(targetCompanyId);
            await db.Database.CloseConnectionAsync();

            if (sourceAccounts.Count == 0)
                return Results.BadRequest(new { message = "Perusahaan sumber belum memiliki daftar akun." });

            var existingByCode = await db.Accounts.ToDictionaryAsync(a => a.Code, a => a, ct);
            var now = DateTimeOffset.UtcNow;
            var added = 0;
            var skipped = 0;

            foreach (var src in sourceAccounts.OrderBy(a => a.ParentId != null).ThenBy(a => a.Code))
            {
                if (existingByCode.ContainsKey(src.Code))
                {
                    skipped++;
                    continue;
                }

                Guid? parentId = src.Parent != null && existingByCode.TryGetValue(src.Parent.Code, out var p) ? p.Id : null;
                var clone = new Account
                {
                    Id = Guid.NewGuid(),
                    CompanyId = targetCompanyId,
                    Code = src.Code,
                    ParentId = parentId,
                    NameId = src.NameId,
                    NameZh = src.NameZh,
                    AccountTypeId = src.AccountTypeId,
                    NormalBalance = src.NormalBalance,
                    IsHeader = src.IsHeader,
                    FiscalCategory = src.FiscalCategory,
                    SptMappingId = src.SptMappingId,
                    IsActive = src.IsActive,
                    CreatedAt = now
                };

                existingByCode[clone.Code] = clone;
                db.Accounts.Add(clone);
                added++;
            }

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = targetCompanyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "COA_COPIED",
                EntityName = "Account",
                EntityId = req.SourceCompanyId.ToString(),
                Summary = $"Salin CoA dari entitas lain: {added} akun ditambahkan, {skipped} dilewati",
                CreatedAt = now
            });

            await db.SaveChangesAsync(ct);
            return Results.Ok(new CoaBulkResultDto(added, skipped));
        });
    }

    private static async Task<AccountDto?> MapSingleAsync(CoreAccountingDbContext db, Guid id, CancellationToken ct) =>
        await db.Accounts
            .Where(a => a.Id == id)
            .Include(a => a.AccountType)
            .Include(a => a.Parent)
            .Include(a => a.SptMapping)
            .Select(a => new AccountDto(
                a.Id, a.CompanyId, a.Code, a.ParentId, a.Parent != null ? a.Parent.Code : null,
                a.NameId, a.NameZh, a.AccountTypeId, a.AccountType!.Code,
                a.AccountType.NameId, a.AccountType.NameZh,
                a.NormalBalance, a.AccountType.ReportPosition, a.AccountType.ReportSection,
                a.IsHeader, a.FiscalCategory, a.SptMappingId,
                a.SptMapping != null ? a.SptMapping.Code : null, a.IsActive))
            .FirstOrDefaultAsync(ct);
}
