using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

internal static class AccountBulkEndpoints
{
    public static void MapAccountBulkEndpoints(this RouteGroupBuilder group)
    {
        group.MapPost("/apply-template", async (
            ApplyCoaTemplateRequest req,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var targetCompanyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, targetCompanyId, ct))
                return Results.Forbid();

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
            var targetCompanyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, targetCompanyId, ct))
                return Results.Forbid();

            if (req.SourceCompanyId == targetCompanyId)
                return Results.BadRequest(new { message = "Perusahaan sumber dan tujuan tidak boleh sama." });

            if (!currentUser.IsInternalSupervisor)
            {
                var canReadSource = await JournalAccountingService.HasAllCompaniesAccessAsync(db, currentUser.UserId, ct)
                    ? await db.Companies.AsNoTracking().AnyAsync(c => c.Id == req.SourceCompanyId && c.IsActive, ct)
                    : await db.UserCompanyAccesses
                        .AsNoTracking()
                        .AnyAsync(
                            a => a.UserId == currentUser.UserId
                                && a.CompanyId == req.SourceCompanyId
                                && a.Company != null
                                && a.Company.IsActive,
                            ct);
                if (!canReadSource) return Results.Forbid();
            }
            else if (!await db.Companies.AsNoTracking().AnyAsync(c => c.Id == req.SourceCompanyId && c.IsActive, ct))
            {
                return Results.NotFound(new { message = "Perusahaan sumber tidak ditemukan." });
            }

            List<Account> sourceAccounts;
            tenantContext.SetCompany(req.SourceCompanyId);
            await db.Database.CloseConnectionAsync();
            try
            {
                sourceAccounts = await db.Accounts
                    .Include(a => a.Parent)
                    .AsNoTracking()
                    .OrderBy(a => a.Code)
                    .ToListAsync(ct);
            }
            finally
            {
                tenantContext.SetCompany(targetCompanyId);
                await db.Database.CloseConnectionAsync();
            }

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
}
