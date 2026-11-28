using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CoreAccounting.Tests;

public class Phase21ProfileAndSystemAuditTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly Guid SbmId = Guid.Parse("11111111-1111-1111-1111-111111111102");

    private async Task<HttpClient> CreateAuthorizedClientAsync(string identifier, string password)
    {
        var client = factory.CreateClient();
        var res = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(identifier, password));
        res.EnsureSuccessStatusCode();
        var auth = await res.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return client;
    }

    [Fact]
    public async Task ProfileUpdateAndUserRoleMutation_ShouldPersistUsernamePromoteRoleAndExposeGlobalAuditLogs()
    {
        var sup = await CreateAuthorizedClientAsync("supervisor", "Pajak#2026!");
        var meRes = await sup.GetAsync("/api/auth/me");
        meRes.EnsureSuccessStatusCode();
        var me = await meRes.Content.ReadFromJsonAsync<UserProfileDto>(JsonOptions);
        Assert.Equal("supervisor", me!.Username);

        var suffix = Random.Shared.Next(1000, 9999);
        var uname1 = $"staf_p21_{suffix}";
        var uname2 = $"spv_p21_{suffix}";
        var email = $"p21.{suffix}@kkp-nusantara.id";
        Guid createdUserId = Guid.Empty;

        try
        {
            var createRes = await sup.PostAsJsonAsync("/api/users", new CreateUserRequest(
                email, "Staf Phase 21", "Sandi#2026!", UserOriginType.InternalFirm, SystemRole.FirmStaff,
                "id", [new UserCompanyAssignmentRequest(SbmId, CompanyRole.FirmAccountant)], null, uname1));
            Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
            var created = await createRes.Content.ReadFromJsonAsync<UserSummaryDto>(JsonOptions);
            createdUserId = created!.Id;
            Assert.Equal(uname1, created.Username);
            Assert.Equal(SystemRole.FirmStaff, created.SystemRole);

            var promoRes = await sup.PutAsJsonAsync($"/api/users/{createdUserId}", new UpdateUserMasterRequest(
                "Supervisor Phase 21", email, "zh", true, null, [], null, false, uname2, SystemRole.FirmSupervisor));
            Assert.Equal(HttpStatusCode.NoContent, promoRes.StatusCode);

            var promotedClient = await CreateAuthorizedClientAsync(uname2, "Sandi#2026!");
            var promotedMe = await (await promotedClient.GetAsync("/api/auth/me")).Content.ReadFromJsonAsync<UserProfileDto>(JsonOptions);
            Assert.Equal(uname2, promotedMe!.Username);
            Assert.Equal(SystemRole.FirmSupervisor, promotedMe.SystemRole);

            var selfDemote = await promotedClient.PutAsJsonAsync($"/api/users/{createdUserId}", new UpdateUserMasterRequest(
                "Supervisor Phase 21", email, "zh", true, null, [], null, false, uname2, SystemRole.FirmStaff));
            Assert.Equal(HttpStatusCode.BadRequest, selfDemote.StatusCode);

            var uname3 = $"spv_edit_{suffix}";
            var profRes = await promotedClient.PutAsJsonAsync("/api/auth/profile", new UpdateMyProfileRequest(
                "Supervisor Edit Profil", email, "id", null, false, uname3));
            profRes.EnsureSuccessStatusCode();
            var profDto = await profRes.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
            Assert.Equal(uname3, profDto!.User.Username);

            var auditReq = new HttpRequestMessage(HttpMethod.Get, "/api/audit-logs?limit=25");
            auditReq.Headers.Add("X-Company-Id", SbmId.ToString());
            var auditRes = await sup.SendAsync(auditReq);
            auditRes.EnsureSuccessStatusCode();
            var logs = await auditRes.Content.ReadFromJsonAsync<List<AuditLogDto>>(JsonOptions);
            Assert.Contains(logs!, l => l.Action == "USER_PROFILE_UPDATED" && l.EntityId == createdUserId.ToString() && l.Summary.Contains($"@{uname3}"));
        }
        finally
        {
            if (createdUserId != Guid.Empty)
            {
                using var scope = factory.Services.CreateScope();
                var tc = scope.ServiceProvider.GetRequiredService<ITenantContext>();
                var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
                tc.SetBypassRls(true);
                await db.Database.ExecuteSqlRawAsync("DELETE FROM audit_logs WHERE user_id = {0} OR entity_id = {1}", createdUserId, createdUserId.ToString());
                await db.Database.ExecuteSqlRawAsync("DELETE FROM users WHERE id = {0}", createdUserId);
            }
        }
    }

    [Fact]
    public async Task FixedAssetEditAndDelete_ShouldGuardDepreciatedAssetsAndAllowPreDepMutations()
    {
        var sup = await CreateAuthorizedClientAsync("supervisor", "Pajak#2026!");
        var codeCo = $"FA{Random.Shared.Next(1000, 9999)}";
        Guid companyId = Guid.Empty;

        try
        {
            var coRes = await sup.PostAsJsonAsync("/api/companies", new CreateCompanyRequest(
                codeCo, "PT. Uji Aset Phase 21", "测试固定资产公司", "01.222.333.4-555.000",
                IndustryType.Manufacturing, true, TaxRegime.GeneralArt17, null, true,
                new DateOnly(2026, 1, 1), "Jakarta", "Jakarta", "Budi"));
            Assert.Equal(HttpStatusCode.Created, coRes.StatusCode);
            companyId = (await coRes.Content.ReadFromJsonAsync<CompanyDto>(JsonOptions))!.Id;

            var templates = await sup.GetFromJsonAsync<List<CoaTemplateSummaryDto>>("/api/masters/coa-templates", JsonOptions);
            var mfgTpl = templates!.Single(t => t.Code == "TPL_MANUFACTURING");
            var applyReq = new HttpRequestMessage(HttpMethod.Post, "/api/accounts/apply-template")
            {
                Content = JsonContent.Create(new ApplyCoaTemplateRequest(mfgTpl.Id))
            };
            applyReq.Headers.Add("X-Company-Id", companyId.ToString());
            (await sup.SendAsync(applyReq)).EnsureSuccessStatusCode();

            var accReq = new HttpRequestMessage(HttpMethod.Get, "/api/accounts");
            accReq.Headers.Add("X-Company-Id", companyId.ToString());
            var accs = (await (await sup.SendAsync(accReq)).Content.ReadFromJsonAsync<List<AccountDto>>(JsonOptions))!
                .ToDictionary(a => a.Code, a => a.Id);

            var groups = await sup.GetFromJsonAsync<List<FiscalDepreciationGroupDto>>("/api/masters/depreciation-groups", JsonOptions);
            var kel1 = groups!.Single(g => g.Code == "KEL_1");

            var createReq = new HttpRequestMessage(HttpMethod.Post, "/api/fixed-assets")
            {
                Content = JsonContent.Create(new CreateFixedAssetRequest(
                    "FA21-01", "Printer Uji 21", "测试打印机", kel1.Id, DepreciationMethod.StraightLine,
                    AssetCostAllocation.GeneralAdmin, new DateOnly(2026, 4, 1), 12_000_000m, 0m,
                    accs["121"], accs["121-1"], accs["630"], null))
            };
            createReq.Headers.Add("X-Company-Id", companyId.ToString());
            var createRes = await sup.SendAsync(createReq);
            Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
            var assetId = (await createRes.Content.ReadFromJsonAsync<FixedAssetDto>(JsonOptions))!.Id;

            var editPreReq = new HttpRequestMessage(HttpMethod.Put, $"/api/fixed-assets/{assetId}")
            {
                Content = JsonContent.Create(new UpdateFixedAssetRequest(
                    "Printer Uji 21 Revisi", "测试打印机修改版", kel1.Id, DepreciationMethod.StraightLine,
                    AssetCostAllocation.GeneralAdmin, new DateOnly(2026, 4, 1), 24_000_000m, 0m,
                    accs["121"], accs["121-1"], accs["630"], null))
            };
            editPreReq.Headers.Add("X-Company-Id", companyId.ToString());
            var editPreRes = await sup.SendAsync(editPreReq);
            editPreRes.EnsureSuccessStatusCode();
            var updated = await editPreRes.Content.ReadFromJsonAsync<FixedAssetDto>(JsonOptions);
            Assert.Equal(24_000_000m, updated!.AcquisitionCost);
            Assert.Equal("Printer Uji 21 Revisi", updated.NameId);

            var runReq = new HttpRequestMessage(HttpMethod.Post, "/api/fixed-assets/run-depreciation")
            {
                Content = JsonContent.Create(new RunMonthlyDepreciationRequest(2026, 4))
            };
            runReq.Headers.Add("X-Company-Id", companyId.ToString());
            (await sup.SendAsync(runReq)).EnsureSuccessStatusCode();

            var costChangeReq = new HttpRequestMessage(HttpMethod.Put, $"/api/fixed-assets/{assetId}")
            {
                Content = JsonContent.Create(new UpdateFixedAssetRequest(
                    "Printer Uji 21 Revisi", "测试打印机修改版", kel1.Id, DepreciationMethod.StraightLine,
                    AssetCostAllocation.GeneralAdmin, new DateOnly(2026, 4, 1), 30_000_000m, 0m,
                    accs["121"], accs["121-1"], accs["630"], null))
            };
            costChangeReq.Headers.Add("X-Company-Id", companyId.ToString());
            Assert.Equal(HttpStatusCode.BadRequest, (await sup.SendAsync(costChangeReq)).StatusCode);

            var nameChangeReq = new HttpRequestMessage(HttpMethod.Put, $"/api/fixed-assets/{assetId}")
            {
                Content = JsonContent.Create(new UpdateFixedAssetRequest(
                    "Printer Uji 21 Final", "测试打印机最终版", kel1.Id, DepreciationMethod.StraightLine,
                    AssetCostAllocation.GeneralAdmin, new DateOnly(2026, 4, 1), 24_000_000m, 0m,
                    accs["121"], accs["121-1"], accs["630"], null))
            };
            nameChangeReq.Headers.Add("X-Company-Id", companyId.ToString());
            var nameChangeRes = await sup.SendAsync(nameChangeReq);
            nameChangeRes.EnsureSuccessStatusCode();

            var delLockedReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/fixed-assets/{assetId}");
            delLockedReq.Headers.Add("X-Company-Id", companyId.ToString());
            Assert.Equal(HttpStatusCode.BadRequest, (await sup.SendAsync(delLockedReq)).StatusCode);

            var revReq = new HttpRequestMessage(HttpMethod.Delete, "/api/fixed-assets/depreciation?year=2026&month=4");
            revReq.Headers.Add("X-Company-Id", companyId.ToString());
            (await sup.SendAsync(revReq)).EnsureSuccessStatusCode();

            var delOkReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/fixed-assets/{assetId}");
            delOkReq.Headers.Add("X-Company-Id", companyId.ToString());
            Assert.Equal(HttpStatusCode.NoContent, (await sup.SendAsync(delOkReq)).StatusCode);
        }
        finally
        {
            if (companyId != Guid.Empty)
            {
                using var scope = factory.Services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
                var tenant = scope.ServiceProvider.GetRequiredService<ITenantContext>();
                tenant.SetBypassRls(true);
                await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM companies WHERE id = {companyId}");
            }
        }
    }
}
