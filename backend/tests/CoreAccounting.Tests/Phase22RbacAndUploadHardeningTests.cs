using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CoreAccounting.Tests;

public class Phase22RbacAndUploadHardeningTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly Guid CkpId = Guid.Parse("11111111-1111-1111-1111-111111111101");
    private static readonly Guid SbmId = Guid.Parse("11111111-1111-1111-1111-111111111102");

    private async Task<HttpClient> LoginAsync(string email, string password)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        res.EnsureSuccessStatusCode();
        var auth = await res.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return c;
    }

    private static Task<HttpResponseMessage> SendCoAsync(
        HttpClient client, HttpMethod method, string path, Guid companyId, HttpContent? content = null)
    {
        var req = new HttpRequestMessage(method, path) { Content = content };
        req.Headers.Add("X-Company-Id", companyId.ToString());
        return client.SendAsync(req);
    }

    [Fact]
    public async Task ClientInput_ShouldBeBlockedFromRestrictedEndpoints_Exports_AndPostedOpeningBalance()
    {
        var clientInput = await LoginAsync("admin@citrakurnia.co.id", "Klien#2026!");

        // Case-sensitivity bypass on restricted exports & consultant-only modules MUST return 403
        foreach (var path in new[]
        {
            "/api/exports/Tax-Reconciliation/pdf?year=2026",
            "/api/exports/FIXED-ASSETS/xlsx?year=2026",
            "/api/exports/letterhead-preview/pdf?year=2026",
            "/api/inventory-closings?year=2026"
        })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await SendCoAsync(clientInput, HttpMethod.Get, path, CkpId)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.Forbidden, (await clientInput.GetAsync("/api/system-settings")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendCoAsync(clientInput, HttpMethod.Get, "/api/journals?year=2026", Guid.NewGuid())).StatusCode);

        // Overwriting Posted Opening Balance (JSON & Excel import) by ClientInput MUST return 403
        var sup = await LoginAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var code = $"P22OB{Guid.NewGuid():N}"[..10].ToUpperInvariant();
        var createCoRes = await sup.PostAsJsonAsync("/api/companies", new CreateCompanyRequest(
            code, $"PT Phase22 OB {code}", "测试期初公司", "01.111.222.3-000.000",
            IndustryType.Trading, true, TaxRegime.GeneralArt17, null, true, new DateOnly(2026, 1, 1), "Jakarta"));
        createCoRes.EnsureSuccessStatusCode();
        var tempCo = await createCoRes.Content.ReadFromJsonAsync<CompanyDto>(JsonOptions);

        Guid tempUserId = Guid.Empty;
        try
        {
            var templates = await sup.GetFromJsonAsync<List<CoaTemplateSummaryDto>>("/api/masters/coa-templates", JsonOptions);
            (await SendCoAsync(sup, HttpMethod.Post, "/api/accounts/apply-template", tempCo!.Id,
                JsonContent.Create(new ApplyCoaTemplateRequest(templates!.First().Id)))).EnsureSuccessStatusCode();

            var obSheet = await (await SendCoAsync(sup, HttpMethod.Get, "/api/opening-balances", tempCo.Id))
                .Content.ReadFromJsonAsync<OpeningBalanceSheetDto>(JsonOptions);
            var debitAcc = obSheet!.Rows.First(r => r.NormalBalance == NormalBalance.Debit);
            var creditAcc = obSheet.Rows.First(r => r.NormalBalance == NormalBalance.Credit);

            (await SendCoAsync(sup, HttpMethod.Put, "/api/opening-balances", tempCo.Id,
                JsonContent.Create(new SaveOpeningBalanceRequest(
                    [new(debitAcc.AccountId, 10_000_000m, 0m), new(creditAcc.AccountId, 0m, 10_000_000m)], true))))
                .EnsureSuccessStatusCode();

            var tempEmail = $"p22_ob_{Guid.NewGuid():N}"[..16] + "@test.local";
            var tempUserRes = await sup.PostAsJsonAsync("/api/users", new CreateUserRequest(
                tempEmail, "Client OB Tester", "ClientOB#2026!",
                UserOriginType.ExternalClient, SystemRole.ClientUser, "id",
                [new UserCompanyAssignmentRequest(tempCo.Id, CompanyRole.ClientInput)]));
            tempUserRes.EnsureSuccessStatusCode();
            tempUserId = (await tempUserRes.Content.ReadFromJsonAsync<UserSummaryDto>(JsonOptions))!.Id;

            // Fase 29: Excel bulk import on an already-Posted Opening Balance remains restricted to InternalFirm,
            // whereas ClientInput MAY flexibly update Opening Balance via UI/JSON while period is open.
            var obClient = await LoginAsync(tempEmail, "ClientOB#2026!");
            using var obFileForm = new MultipartFormDataContent();
            obFileForm.Add(new ByteArrayContent(Encoding.UTF8.GetBytes("PK\x03\x04")), "file", "ob.xlsx");
            Assert.Equal(HttpStatusCode.Forbidden, (await SendCoAsync(obClient, HttpMethod.Post, "/api/imports/opening-balances", tempCo.Id, obFileForm)).StatusCode);

            var putRes = await SendCoAsync(obClient, HttpMethod.Put, "/api/opening-balances", tempCo.Id,
                JsonContent.Create(new SaveOpeningBalanceRequest(
                    [new(debitAcc.AccountId, 99_000_000m, 0m), new(creditAcc.AccountId, 0m, 99_000_000m)], false)));
            Assert.Equal(HttpStatusCode.OK, putRes.StatusCode);
        }
        finally
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
            var tc = scope.ServiceProvider.GetRequiredService<CoreAccounting.Application.Common.Interfaces.ITenantContext>();
            tc.SetBypassRls(true);
            await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM journal_entries WHERE company_id = {tempCo!.Id}");
            await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM companies WHERE id = {tempCo.Id}");
            if (tempUserId != Guid.Empty)
                await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM users WHERE id = {tempUserId}");
        }
    }

    [Fact]
    public async Task ClientInput_CannotInjectFiscalOverride_AndCrossTenantAccountFkIsRejected()
    {
        var sup = await LoginAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var clientInput = await LoginAsync("admin@citrakurnia.co.id", "Klien#2026!");

        var ckpAccounts = await (await SendCoAsync(sup, HttpMethod.Get, "/api/accounts", CkpId))
            .Content.ReadFromJsonAsync<List<AccountDto>>(JsonOptions);
        var sbmAccounts = await (await SendCoAsync(sup, HttpMethod.Get, "/api/accounts", SbmId))
            .Content.ReadFromJsonAsync<List<AccountDto>>(JsonOptions);

        var ckpCash = ckpAccounts!.First(a => !a.IsHeader && a.IsActive && a.Code == "111");
        var ckpExp = ckpAccounts!.First(a => !a.IsHeader && a.IsActive && a.ReportPosition == ReportPosition.IncomeStatement && a.NormalBalance == NormalBalance.Debit);
        var sbmLeaf = sbmAccounts!.First(a => !a.IsHeader && a.IsActive);

        // ClientInput fiscal override injection MUST be stripped to null
        var jvRes = await SendCoAsync(clientInput, HttpMethod.Post, "/api/journals", CkpId, JsonContent.Create(new SaveJournalEntryRequest(
            new DateOnly(2026, 3, 15), $"P22-FISC-{Guid.NewGuid():N}"[..16], "Test strip fiscal override", false,
            [
                new SaveJournalLineInput(ckpExp.Id, null, "Biaya", 500_000m, 0m, FiscalCategory.NonDeductible100),
                new SaveJournalLineInput(ckpCash.Id, null, "Kas", 0m, 500_000m, FiscalCategory.FinalTax)
            ])));
        Assert.Equal(HttpStatusCode.Created, jvRes.StatusCode);
        var createdJv = await jvRes.Content.ReadFromJsonAsync<JournalEntryDto>(JsonOptions);
        Assert.All(createdJv!.Lines, l => Assert.Null(l.FiscalOverrideCategory));
        await SendCoAsync(sup, HttpMethod.Delete, $"/api/journals/{createdJv.Id}", CkpId);

        // Cross-tenant AccountId in FixedAsset & WorksheetTemplate MUST return 400
        var depGroups = await sup.GetFromJsonAsync<List<FiscalDepreciationGroupDto>>("/api/masters/depreciation-groups", JsonOptions);
        var faRes = await SendCoAsync(sup, HttpMethod.Post, "/api/fixed-assets", CkpId, JsonContent.Create(new CreateFixedAssetRequest(
            $"FA-X-{Guid.NewGuid():N}"[..12], "Cross Tenant Test Asset", "跨主体测试资产",
            depGroups!.First().Id, DepreciationMethod.StraightLine, AssetCostAllocation.GeneralAdmin,
            new DateOnly(2026, 1, 10), 10_000_000m, 0m, sbmLeaf.Id, ckpCash.Id, ckpExp.Id, null)));
        Assert.Equal(HttpStatusCode.BadRequest, faRes.StatusCode);

        var wsRes = await SendCoAsync(sup, HttpMethod.Post, "/api/worksheets/templates", CkpId, JsonContent.Create(new SaveWorksheetTemplateRequest(
            $"WSX-{Guid.NewGuid():N}"[..10], "Cross Tenant WS", "跨主体底稿", ckpCash.Id, null,
            [new SaveWorksheetColumnInput("Cross", "跨主体", sbmLeaf.Id, WorksheetDirection.Outflow)])));
        Assert.Equal(HttpStatusCode.BadRequest, wsRes.StatusCode);
    }

    [Fact]
    public async Task FirmSupervisor_CannotCreateOrMutateFirmOwner_AndAvatarMagicBytesAndUploadChecksEnforced()
    {
        var sup = await LoginAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");

        var createOwnerRes = await sup.PostAsJsonAsync("/api/users", new CreateUserRequest(
            $"rogue_owner_{Guid.NewGuid():N}@test.local", "Rogue Owner", "StrongPass#2026!",
            UserOriginType.InternalFirm, SystemRole.FirmOwner, "id", []));
        Assert.Equal(HttpStatusCode.Forbidden, createOwnerRes.StatusCode);

        Guid ownerId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
            var tc = scope.ServiceProvider.GetRequiredService<CoreAccounting.Application.Common.Interfaces.ITenantContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<CoreAccounting.Application.Common.Interfaces.IPasswordHasher>();
            tc.SetBypassRls(true);
            ownerId = Guid.NewGuid();
            var suffix = ownerId.ToString("N")[..6];
            db.Users.Add(new User
            {
                Id = ownerId, Username = $"owner_{suffix}", Email = $"owner_{suffix}@test.local",
                FullName = "Protected Firm Owner", PasswordHash = hasher.Hash("OwnerPass#2026!"),
                OriginType = UserOriginType.InternalFirm, SystemRole = SystemRole.FirmOwner,
                PreferredLanguage = "id", IsActive = true, TokenVersion = 1, CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync();
        }

        var mutateOwner = await sup.PutAsJsonAsync($"/api/users/{ownerId}", new UpdateUserMasterRequest(
            "Hijacked", $"hijack_{Guid.NewGuid():N}@test.local", "id", false, "NewHack#2026!", []));
        Assert.Equal(HttpStatusCode.Forbidden, mutateOwner.StatusCode);

        var spoofProfile = await sup.PutAsJsonAsync("/api/auth/profile", new UpdateMyProfileRequest(
            "Budi Santoso, S.E., BKP", "supervisor@kkp-nusantara.id", "id",
            "data:image/png;base64,SGVsbG8gV29ybGQhISEh", UpdateAvatar: true));
        Assert.Equal(HttpStatusCode.BadRequest, spoofProfile.StatusCode);

        var favRes = await factory.CreateClient().GetAsync("/api/system-settings/favicon");
        Assert.Equal(HttpStatusCode.OK, favRes.StatusCode);
        Assert.Equal("nosniff", favRes.Headers.GetValues("X-Content-Type-Options").First());
        Assert.Contains("sandbox", favRes.Headers.GetValues("Content-Security-Policy").First());

        using var fakeForm = new MultipartFormDataContent();
        fakeForm.Add(new ByteArrayContent(Encoding.UTF8.GetBytes("NOT A ZIP ARCHIVE")), "file", "fake.xlsx");
        Assert.Equal(HttpStatusCode.BadRequest, (await SendCoAsync(sup, HttpMethod.Post, "/api/imports/coa", CkpId, fakeForm)).StatusCode);
    }
}
