using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

public static class SystemSettingsEndpoints
{
    private static readonly Dictionary<string, string> DevSeededDemoHints = new(StringComparer.OrdinalIgnoreCase)
    {
        ["supervisor@kkp-nusantara.id"] = "Pajak#2026!",
        ["akuntan@kkp-nusantara.id"] = "Pajak#2026!",
        ["admin@citrakurnia.co.id"] = "Klien#2026!",
        ["viewer@citrakurnia.co.id"] = "Klien#2026!",
        ["admin@sinarbaja.co.id"] = "Klien#2026!"
    };

    private static readonly HashSet<string> AllowedFaviconMimes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/png",
        "image/jpeg",
        "image/webp"
    };

    public static void MapSystemSettingsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/system-settings");

        group.MapGet("/public", async (
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            IHostEnvironment env,
            IConfiguration config,
            CancellationToken ct) =>
        {
            tenantContext.SetBypassRls(true);
            var s = await GetOrCreateSingletonAsync(db, ct);

            var allowDemoPanel = env.IsDevelopment()
                && s.ShowLoginDemoPanel
                && string.Equals(config["Seed:SampleData"], "true", StringComparison.OrdinalIgnoreCase);

            IReadOnlyList<DemoAccountHintDto> demoAccounts = [];
            if (allowDemoPanel)
            {
                var seededEmails = DevSeededDemoHints.Keys.ToList();
                var activeUsers = await db.Users
                    .AsNoTracking()
                    .Include(u => u.CompanyAccesses)
                    .ThenInclude(a => a.Company)
                    .Where(u => u.IsActive && seededEmails.Contains(u.Email.ToLower()))
                    .OrderBy(u => u.OriginType)
                    .ThenBy(u => u.CreatedAt)
                    .Take(6)
                    .ToListAsync(ct);

                demoAccounts = activeUsers.Select(u =>
                {
                    var hintPass = DevSeededDemoHints.GetValueOrDefault(u.Email, string.Empty);
                    var (labelId, labelZh) = BuildRoleSummary(u);
                    return new DemoAccountHintDto(u.FullName, u.Email, labelId, labelZh, hintPass, u.Username);
                }).ToList();
            }

            return Results.Ok(new PublicSystemSettingsDto(
                s.AppNameId,
                s.AppNameZh,
                s.AppSubtitleId,
                s.AppSubtitleZh,
                s.BrandShortCode,
                s.FirmNameId,
                s.FirmNameZh,
                s.FirmLicenseNo,
                s.FooterTextId,
                s.FooterTextZh,
                s.SupportContact,
                s.DefaultCurrencyCode,
                s.DefaultFiscalYear,
                s.FiscalYearMin,
                s.FiscalYearMax,
                allowDemoPanel,
                s.SystemAnnouncementId,
                s.SystemAnnouncementZh,
                demoAccounts,
                s.DefaultExportLangMode,
                s.IdleTimeoutMinutes,
                s.AppLogoDataUrl,
                s.FaviconDataUrl));
        }).RequireRateLimiting("public-read");

        group.MapGet("/favicon", async (
            HttpContext http,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            tenantContext.SetBypassRls(true);
            var s = await GetOrCreateSingletonAsync(db, ct);
            http.Response.Headers.CacheControl = "no-cache, must-revalidate";
            http.Response.Headers["X-Content-Type-Options"] = "nosniff";
            http.Response.Headers["Content-Security-Policy"] = "default-src 'none'; sandbox";
            return BuildFaviconResult(s);
        }).RequireRateLimiting("public-read");

        group.MapGet("/", async (
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated) return Results.Unauthorized();
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();

            tenantContext.SetBypassRls(true);
            var s = await GetOrCreateSingletonAsync(db, ct);
            return Results.Ok(ToDto(s));
        }).RequireAuthorization();

        group.MapPut("/", async (
            UpdateSystemSettingsRequest req,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();
            if (string.IsNullOrWhiteSpace(req.AppNameId) || string.IsNullOrWhiteSpace(req.FirmNameId))
            {
                return Results.BadRequest(new { message = "Nama aplikasi dan nama kantor konsultan wajib diisi." });
            }

            tenantContext.SetBypassRls(true);
            var s = await GetOrCreateSingletonAsync(db, ct);

            var shortCode = string.IsNullOrWhiteSpace(req.BrandShortCode)
                ? "CA"
                : req.BrandShortCode.Trim().ToUpperInvariant();
            if (shortCode.Length > 4) shortCode = shortCode[..4];

            var fyMin = Math.Clamp(req.FiscalYearMin, 2000, 2100);
            var fyMax = Math.Clamp(Math.Max(fyMin, req.FiscalYearMax), fyMin, 2100);
            var fyDefault = Math.Clamp(req.DefaultFiscalYear, fyMin, fyMax);

            s.AppNameId = req.AppNameId.Trim();
            s.AppNameZh = string.IsNullOrWhiteSpace(req.AppNameZh) ? s.AppNameId : req.AppNameZh.Trim();
            s.AppSubtitleId = req.AppSubtitleId.Trim();
            s.AppSubtitleZh = string.IsNullOrWhiteSpace(req.AppSubtitleZh) ? s.AppSubtitleId : req.AppSubtitleZh.Trim();
            s.BrandShortCode = shortCode;
            s.FirmNameId = req.FirmNameId.Trim();
            s.FirmNameZh = string.IsNullOrWhiteSpace(req.FirmNameZh) ? s.FirmNameId : req.FirmNameZh.Trim();
            s.FirmLicenseNo = req.FirmLicenseNo.Trim();
            s.FirmNpwp = req.FirmNpwp.Trim();
            s.FirmAddress = req.FirmAddress.Trim();
            s.FirmEmail = req.FirmEmail.Trim();
            s.FirmPhone = req.FirmPhone.Trim();
            s.FooterTextId = req.FooterTextId.Trim();
            s.FooterTextZh = string.IsNullOrWhiteSpace(req.FooterTextZh) ? s.FooterTextId : req.FooterTextZh.Trim();
            s.SupportContact = req.SupportContact.Trim();
            s.PdfFooterNoteId = req.PdfFooterNoteId.Trim();
            s.PdfFooterNoteZh = string.IsNullOrWhiteSpace(req.PdfFooterNoteZh) ? s.PdfFooterNoteId : req.PdfFooterNoteZh.Trim();
            s.DefaultSignatoryName = req.DefaultSignatoryName.Trim();
            s.DefaultSignatoryTitleId = req.DefaultSignatoryTitleId.Trim();
            s.DefaultSignatoryTitleZh = string.IsNullOrWhiteSpace(req.DefaultSignatoryTitleZh) ? s.DefaultSignatoryTitleId : req.DefaultSignatoryTitleZh.Trim();
            s.DefaultCurrencyCode = string.IsNullOrWhiteSpace(req.DefaultCurrencyCode) ? "IDR" : req.DefaultCurrencyCode.Trim().ToUpperInvariant();
            s.DefaultFiscalYear = fyDefault;
            s.FiscalYearMin = fyMin;
            s.FiscalYearMax = fyMax;
            s.ShowLoginDemoPanel = req.ShowLoginDemoPanel;
            s.SystemAnnouncementId = string.IsNullOrWhiteSpace(req.SystemAnnouncementId) ? null : req.SystemAnnouncementId.Trim();
            s.SystemAnnouncementZh = string.IsNullOrWhiteSpace(req.SystemAnnouncementZh) ? null : req.SystemAnnouncementZh.Trim();
            s.DefaultExportLangMode = string.Equals(req.DefaultExportLangMode, "bilingual", StringComparison.OrdinalIgnoreCase)
                ? "bilingual"
                : "auto";
            s.ShowPdfAddresses = req.ShowPdfAddresses;
            s.ShowPdfSignatureBlock = req.ShowPdfSignatureBlock;
            s.IdleTimeoutMinutes = req.IdleTimeoutMinutes <= 0 ? 0 : Math.Clamp(req.IdleTimeoutMinutes, 5, 480);

            if (req.UpdateLogos)
            {
                if (!AvatarValidation.TryNormalize(req.AppLogoDataUrl, out var normalizedLogo, out var logoErr))
                    return Results.BadRequest(new { message = logoErr });
                if (!AvatarValidation.TryNormalize(req.FaviconDataUrl, out var normalizedFavicon, out var favErr))
                    return Results.BadRequest(new { message = favErr });
                s.AppLogoDataUrl = normalizedLogo;
                s.FaviconDataUrl = normalizedFavicon;
            }

            s.UpdatedAt = DateTimeOffset.UtcNow;
            s.UpdatedByUserId = currentUser.UserId;

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = null,
                UserId = currentUser.UserId,
                ActorName = currentUser.FullName,
                ActorOrigin = currentUser.OriginType,
                Action = "SYSTEM_SETTINGS_UPDATED",
                EntityName = "SystemSetting",
                EntityId = s.Id.ToString(),
                Summary = $"Memperbarui identitas aplikasi ({s.AppNameId}) & profil kantor ({s.FirmNameId})",
                CreatedAt = s.UpdatedAt
            });

            await db.SaveChangesAsync(ct);
            return Results.Ok(ToDto(s));
        }).RequireAuthorization();
    }

    public static async Task<SystemSetting> GetOrCreateSingletonAsync(CoreAccountingDbContext db, CancellationToken ct)
    {
        var existing = await db.SystemSettings.FirstOrDefaultAsync(x => x.Id == SystemSetting.SingletonId, ct)
            ?? await db.SystemSettings.FirstOrDefaultAsync(ct);

        if (existing is not null) return existing;

        var created = new SystemSetting { Id = SystemSetting.SingletonId, UpdatedAt = DateTimeOffset.UtcNow };
        db.SystemSettings.Add(created);
        await db.SaveChangesAsync(ct);
        return created;
    }

    private static (string LabelId, string LabelZh) BuildRoleSummary(User u)
    {
        if (u.OriginType == UserOriginType.InternalFirm && u.SystemRole is SystemRole.FirmOwner or SystemRole.FirmSupervisor)
            return ($"{u.FullName} (Supervisor - Akses Semua PT)", $"{u.FullName} (主管 - 全部企业账套)");

        var codes = string.Join(", ", u.CompanyAccesses.Where(a => a.Company != null).Select(a => a.Company!.Code));
        if (u.OriginType == UserOriginType.InternalFirm)
            return ($"{u.FullName} (Staf Akuntan: {codes})", $"{u.FullName} (事务所会计: {codes})");

        var firstRole = u.CompanyAccesses.FirstOrDefault()?.CompanyRole;
        return firstRole == CompanyRole.ClientViewer
            ? ($"{u.FullName} (Viewer Klien: {codes})", $"{u.FullName} (客户只读: {codes})")
            : ($"{u.FullName} (Input Klien: {codes})", $"{u.FullName} (客户录入: {codes})");
    }

    private static IResult BuildFaviconResult(SystemSetting s)
    {
        var dataUrl = !string.IsNullOrWhiteSpace(s.FaviconDataUrl) ? s.FaviconDataUrl : s.AppLogoDataUrl;
        if (!string.IsNullOrWhiteSpace(dataUrl) && AvatarValidation.TryNormalize(dataUrl, out var safeUrl, out _) && safeUrl is not null)
        {
            var commaIdx = safeUrl.IndexOf(',');
            var header = safeUrl[5..commaIdx];
            var semiIdx = header.IndexOf(';');
            var mime = semiIdx > 0 ? header[..semiIdx] : header;
            if (AllowedFaviconMimes.Contains(mime))
            {
                var bytes = Convert.FromBase64String(safeUrl[(commaIdx + 1)..]);
                return Results.File(bytes, mime);
            }
        }

        var code = string.IsNullOrWhiteSpace(s.BrandShortCode) ? "CA" : s.BrandShortCode.Trim().ToUpperInvariant();
        if (code.Length > 4) code = code[..4];
        var safe = System.Security.SecurityElement.Escape(code) ?? "CA";
        var fontSize = safe.Length >= 4 ? 19 : safe.Length == 3 ? 22 : 27;
        var svg = $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 64 64\"><rect width=\"64\" height=\"64\" rx=\"12\" fill=\"#1e3a8a\"/><text x=\"32\" y=\"34\" dominant-baseline=\"central\" text-anchor=\"middle\" font-family=\"system-ui, sans-serif\" font-weight=\"700\" font-size=\"{fontSize}\" fill=\"#ffffff\">{safe}</text></svg>";
        return Results.Content(svg, "image/svg+xml");
    }

    private static SystemSettingsDto ToDto(SystemSetting s) => new(
        s.Id, s.AppNameId, s.AppNameZh, s.AppSubtitleId, s.AppSubtitleZh, s.BrandShortCode,
        s.FirmNameId, s.FirmNameZh, s.FirmLicenseNo, s.FirmNpwp, s.FirmAddress, s.FirmEmail, s.FirmPhone,
        s.FooterTextId, s.FooterTextZh, s.SupportContact, s.PdfFooterNoteId, s.PdfFooterNoteZh,
        s.DefaultSignatoryName, s.DefaultSignatoryTitleId, s.DefaultSignatoryTitleZh, s.DefaultCurrencyCode,
        s.DefaultFiscalYear, s.FiscalYearMin, s.FiscalYearMax, s.ShowLoginDemoPanel,
        s.SystemAnnouncementId, s.SystemAnnouncementZh, s.UpdatedAt, s.DefaultExportLangMode,
        s.ShowPdfAddresses, s.ShowPdfSignatureBlock, s.IdleTimeoutMinutes, s.AppLogoDataUrl, s.FaviconDataUrl);
}
