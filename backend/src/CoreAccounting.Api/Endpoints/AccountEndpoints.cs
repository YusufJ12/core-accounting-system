using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;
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
            var companyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct))
                return Results.Forbid();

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

            if (req.SptMappingId.HasValue && !await db.SptAccountMappings.AnyAsync(s => s.Id == req.SptMappingId.Value, ct))
                return Results.BadRequest(new { message = "Mapping SPT tidak valid." });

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
            var companyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct))
                return Results.Forbid();

            var account = await db.Accounts.FirstOrDefaultAsync(a => a.Id == id, ct);
            if (account is null) return Results.NotFound();

            if (req.ParentId == id)
                return Results.BadRequest(new { message = "Akun tidak dapat menjadi induk dirinya sendiri." });

            if (req.ParentId.HasValue && !await db.Accounts.AnyAsync(a => a.Id == req.ParentId.Value, ct))
                return Results.BadRequest(new { message = "Akun induk tidak ditemukan." });

            if (!await db.AccountTypes.AnyAsync(t => t.Id == req.AccountTypeId, ct))
                return Results.BadRequest(new { message = "Tipe akun tidak valid." });

            if (req.SptMappingId.HasValue && !await db.SptAccountMappings.AnyAsync(s => s.Id == req.SptMappingId.Value, ct))
                return Results.BadRequest(new { message = "Mapping SPT tidak valid." });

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
                CompanyId = companyId,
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

        group.MapDelete("/{id:guid}", async (
            Guid id,
            ICurrentUserService currentUser,
            ITenantContext tenantContext,
            CoreAccountingDbContext db,
            CancellationToken ct) =>
        {
            var companyId = tenantContext.CompanyId!.Value;
            if (!await JournalAccountingService.CanInternalFirmMutateAsync(db, currentUser, companyId, ct))
                return Results.Forbid();

            var account = await db.Accounts.FirstOrDefaultAsync(a => a.Id == id, ct);
            if (account is null) return Results.NotFound();

            if (await db.Accounts.AnyAsync(a => a.ParentId == id, ct))
                return Results.BadRequest(new { message = "Akun tidak dapat dihapus karena masih memiliki sub-akun." });
            if (await db.JournalLines.AnyAsync(l => l.AccountId == id, ct))
                return Results.BadRequest(new { message = "Akun tidak dapat dihapus karena sudah dipakai pada jurnal. Nonaktifkan akun saja jika tidak digunakan." });
            if (await db.FixedAssets.AnyAsync(f => f.AssetAccountId == id || f.AccumDepAccountId == id || f.DepExpenseAccountId == id, ct))
                return Results.BadRequest(new { message = "Akun tidak dapat dihapus karena terhubung ke data Aset Tetap." });
            if (await db.WorksheetTemplates.AnyAsync(t => t.PrimaryAccountId == id, ct)
                || await db.WorksheetColumns.AnyAsync(c => c.ContraAccountId == id, ct))
                return Results.BadRequest(new { message = "Akun tidak dapat dihapus karena dipakai pada Template Kertas Kerja." });
            if (await db.InventoryClosings.AnyAsync(i => i.InventoryAccountId == id || i.CogsAccountId == id, ct))
                return Results.BadRequest(new { message = "Akun tidak dapat dihapus karena terhubung ke Penyesuaian Persediaan." });

            db.Accounts.Remove(account);
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "ACCOUNT_DELETED",
                EntityName = "Account",
                EntityId = account.Id.ToString(),
                Summary = $"Hapus akun {account.Code} - {account.NameId}",
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        group.MapPost("/suggest-zh", async (
            SuggestAccountNameZhRequest req,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            IAccountTranslationService translator,
            CancellationToken ct) =>
        {
            if (currentUser.OriginType != UserOriginType.InternalFirm)
                return Results.Forbid();

            var nameId = (req.NameId ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(nameId))
                return Results.Ok(new SuggestAccountNameZhResponse(string.Empty, "fallback"));

            AccountType? accType = null;
            if (req.AccountTypeId.HasValue)
                accType = await db.AccountTypes.AsNoTracking().FirstOrDefaultAsync(t => t.Id == req.AccountTypeId.Value, ct);

            var res = await translator.TranslateSingleAsync(nameId, accType?.NameId, accType?.NameZh, ct);
            if (!res.Success)
                return Results.Json(new { message = res.ErrorMessage ?? "Gagal menerjemahkan dengan AI." }, statusCode: StatusCodes.Status503ServiceUnavailable);

            return Results.Ok(new SuggestAccountNameZhResponse(res.NameZh, "ai"));
        }).RequireRateLimiting("public-read");

        group.MapAccountBulkEndpoints();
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
