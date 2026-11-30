using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Api.Endpoints;

internal static class CoaTemplateCrudEndpoints
{
    private static readonly HashSet<string> SystemTemplateCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "TPL_MANUFACTURING", "TPL_TRADING", "TPL_SERVICE", "TPL_PROPERTY"
    };

    public static void MapCoaTemplateCrudEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/coa-templates/{id:guid}", async (
            Guid id,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            if (currentUser.OriginType == UserOriginType.ExternalClient) return Results.Forbid();
            tenantContext.SetBypassRls(true);
            try
            {
                var tpl = await db.CoaTemplates.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id, ct);
                return tpl is null ? Results.NotFound() : Results.Ok(ToDetailDto(tpl));
            }
            finally
            {
                tenantContext.SetBypassRls(false);
            }
        });

        group.MapPost("/coa-templates", async (
            SaveCoaTemplateRequest req,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();
            tenantContext.SetBypassRls(true);
            try
            {
                var code = req.Code.Trim().ToUpperInvariant();
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(req.NameId))
                    return Results.BadRequest(new { message = "Kode dan Nama Template CoA wajib diisi." });
                if (await db.CoaTemplates.AnyAsync(x => x.Code == code, ct))
                    return Results.Conflict(new { message = $"Kode template CoA {code} sudah terdaftar." });

                var err = await ValidateItemsAsync(db, req.Items, ct);
                if (err != null) return Results.BadRequest(new { message = err });

                var tplId = Guid.NewGuid();
                var tpl = new CoaTemplate
                {
                    Id = tplId,
                    Code = code,
                    NameId = req.NameId.Trim(),
                    NameZh = string.IsNullOrWhiteSpace(req.NameZh) ? req.NameId.Trim() : req.NameZh.Trim(),
                    IndustryType = req.IndustryType,
                    DescriptionId = (req.DescriptionId ?? string.Empty).Trim(),
                    DescriptionZh = string.IsNullOrWhiteSpace(req.DescriptionZh) ? (req.DescriptionId ?? string.Empty).Trim() : req.DescriptionZh.Trim(),
                    Items = BuildItems(tplId, req.Items)
                };
                db.CoaTemplates.Add(tpl);
                AddAudit(db, currentUser, "COA_TEMPLATE_CREATED", tpl.Id, $"Buat template CoA {tpl.Code} ({tpl.Items.Count} akun)");
                await db.SaveChangesAsync(ct);
                return Results.Created($"/api/masters/coa-templates/{tpl.Id}", ToDetailDto(tpl));
            }
            finally
            {
                tenantContext.SetBypassRls(false);
            }
        });

        group.MapPut("/coa-templates/{id:guid}", async (
            Guid id,
            SaveCoaTemplateRequest req,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();
            tenantContext.SetBypassRls(true);
            try
            {
                var tpl = await db.CoaTemplates.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id, ct);
                if (tpl is null) return Results.NotFound();
                if (string.IsNullOrWhiteSpace(req.NameId))
                    return Results.BadRequest(new { message = "Nama Template CoA wajib diisi." });

                var err = await ValidateItemsAsync(db, req.Items, ct);
                if (err != null) return Results.BadRequest(new { message = err });

                db.CoaTemplateItems.RemoveRange(tpl.Items);
                tpl.NameId = req.NameId.Trim();
                tpl.NameZh = string.IsNullOrWhiteSpace(req.NameZh) ? req.NameId.Trim() : req.NameZh.Trim();
                tpl.IndustryType = req.IndustryType;
                tpl.DescriptionId = (req.DescriptionId ?? string.Empty).Trim();
                tpl.DescriptionZh = string.IsNullOrWhiteSpace(req.DescriptionZh) ? (req.DescriptionId ?? string.Empty).Trim() : req.DescriptionZh.Trim();
                var newItems = BuildItems(tpl.Id, req.Items);
                foreach (var it in newItems) db.CoaTemplateItems.Add(it);

                AddAudit(db, currentUser, "COA_TEMPLATE_UPDATED", tpl.Id, $"Perbarui template CoA {tpl.Code} ({newItems.Count} akun)");
                await db.SaveChangesAsync(ct);
                tpl.Items = newItems;
                return Results.Ok(ToDetailDto(tpl));
            }
            finally
            {
                tenantContext.SetBypassRls(false);
            }
        });

        group.MapDelete("/coa-templates/{id:guid}", async (
            Guid id,
            ICurrentUserService currentUser,
            CoreAccountingDbContext db,
            ITenantContext tenantContext,
            CancellationToken ct) =>
        {
            if (!currentUser.IsInternalSupervisor) return Results.Forbid();
            tenantContext.SetBypassRls(true);
            try
            {
                var tpl = await db.CoaTemplates.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id, ct);
                if (tpl is null) return Results.NotFound();
                if (SystemTemplateCodes.Contains(tpl.Code))
                    return Results.BadRequest(new { message = $"Template CoA standar sistem ({tpl.Code}) tidak dapat dihapus." });

                db.CoaTemplates.Remove(tpl);
                AddAudit(db, currentUser, "COA_TEMPLATE_DELETED", tpl.Id, $"Hapus template CoA {tpl.Code} - {tpl.NameId}");
                await db.SaveChangesAsync(ct);
                return Results.NoContent();
            }
            finally
            {
                tenantContext.SetBypassRls(false);
            }
        });
    }

    private static async Task<string?> ValidateItemsAsync(CoreAccountingDbContext db, IReadOnlyList<SaveCoaTemplateItemInput> items, CancellationToken ct)
    {
        if (items is null || items.Count == 0) return "Minimal satu akun harus terdaftar pada template CoA.";
        var validTypes = await db.AccountTypes.AsNoTracking().Select(t => t.Code).ToHashSetAsync(StringComparer.OrdinalIgnoreCase, ct);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var it in items)
        {
            var code = it.Code.Trim();
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(it.NameId))
                return "Setiap baris template CoA wajib memiliki kode dan nama akun.";
            if (!seen.Add(code)) return $"Kode akun duplikat pada template: {code}.";
            if (!validTypes.Contains(it.AccountTypeCode.Trim()))
                return $"Kode tipe akun tidak valid pada baris {code}: {it.AccountTypeCode}.";
        }
        return null;
    }

    private static List<CoaTemplateItem> BuildItems(Guid tplId, IReadOnlyList<SaveCoaTemplateItemInput> items) =>
        items.Select((it, idx) => new CoaTemplateItem
        {
            Id = Guid.NewGuid(),
            TemplateId = tplId,
            Code = it.Code.Trim(),
            ParentCode = string.IsNullOrWhiteSpace(it.ParentCode) ? null : it.ParentCode.Trim(),
            NameId = it.NameId.Trim(),
            NameZh = string.IsNullOrWhiteSpace(it.NameZh) ? it.NameId.Trim() : it.NameZh.Trim(),
            AccountTypeCode = it.AccountTypeCode.Trim().ToUpperInvariant(),
            IsHeader = it.IsHeader,
            FiscalCategory = it.FiscalCategory,
            SptMappingCode = string.IsNullOrWhiteSpace(it.SptMappingCode) ? null : it.SptMappingCode.Trim().ToUpperInvariant(),
            SortOrder = it.SortOrder > 0 ? it.SortOrder : (idx + 1) * 10
        }).ToList();

    private static CoaTemplateDetailDto ToDetailDto(CoaTemplate t) => new(
        t.Id, t.Code, t.NameId, t.NameZh, t.IndustryType, t.DescriptionId, t.DescriptionZh,
        SystemTemplateCodes.Contains(t.Code),
        t.Items.OrderBy(i => i.SortOrder).ThenBy(i => i.Code)
            .Select(i => new CoaTemplateItemDto(i.Id, i.Code, i.ParentCode, i.NameId, i.NameZh, i.AccountTypeCode, i.IsHeader, i.FiscalCategory, i.SptMappingCode, i.SortOrder))
            .ToList());

    private static void AddAudit(CoreAccountingDbContext db, ICurrentUserService user, string action, Guid id, string summary) =>
        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(), CompanyId = null, UserId = user.UserId,
            ActorName = user.FullName, ActorOrigin = user.OriginType,
            Action = action, EntityName = "CoaTemplate", EntityId = id.ToString(),
            Summary = summary, CreatedAt = DateTimeOffset.UtcNow
        });
}
